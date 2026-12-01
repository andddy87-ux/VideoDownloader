using System.Collections.ObjectModel;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VideoDownloader.Core;
using VideoDownloader.Models;
using VideoDownloader.Services;

namespace VideoDownloader.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IYtDlpService         _ytDlp;
    private readonly IDownloadQueueService _queue;
    private readonly ISettingsService      _settings;

    public MainViewModel(
        IYtDlpService ytDlp,
        IDownloadQueueService queue,
        ISettingsService settings)
    {
        _ytDlp    = ytDlp;
        _queue    = queue;
        _settings = settings;

        // Mirror domain tasks → VM wrappers
        _queue.Tasks.CollectionChanged += (_, e) =>
        {
            if (e.NewItems is not null)
                foreach (DownloadTask t in e.NewItems)
                    DownloadItems.Add(new DownloadTaskViewModel(t, _queue));

            if (e.OldItems is not null)
                foreach (DownloadTask t in e.OldItems)
                {
                    var vm = DownloadItems.FirstOrDefault(x => x.Task == t);
                    if (vm is not null) DownloadItems.Remove(vm);
                }
        };
    }

    // ── URL bar ──────────────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    private string _urlText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchInfoCommand))]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    private bool _isBusy;

    [ObservableProperty] private string? _busyMessage;

    // ── Video info ────────────────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddToQueueCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenPlaylistCommand))]
    private VideoInfo? _currentVideoInfo;

    [ObservableProperty] private BitmapImage? _thumbnail;
    [ObservableProperty] private string?      _infoTitle;
    [ObservableProperty] private string?      _infoDuration;
    [ObservableProperty] private string?      _infoUploader;
    [ObservableProperty] private bool         _isPlaylist;

    // ── Formats ───────────────────────────────────────────────────────────────

    [ObservableProperty] private ObservableCollection<MediaFormat> _availableFormats = [];
    [ObservableProperty] private MediaFormat? _selectedFormat;
    [ObservableProperty] private bool         _audioOnly;
    [ObservableProperty] private string       _selectedContainer = "mp4";
    [ObservableProperty] private string       _selectedAudioFmt  = "m4a";
    [ObservableProperty] private string       _selectedPreset    = "best";

    // ── Queue ─────────────────────────────────────────────────────────────────

    public ObservableCollection<DownloadTaskViewModel> DownloadItems { get; } = [];

    // ── Errors ────────────────────────────────────────────────────────────────

    [ObservableProperty] private string? _errorMessage;
    [ObservableProperty] private bool    _hasError;

    // ── Commands ──────────────────────────────────────────────────────────────

    [RelayCommand(CanExecute = nameof(CanFetch))]
    private async Task FetchInfoAsync()
    {
        IsBusy      = true;
        BusyMessage = "Получение информации…";
        HasError    = false;
        CurrentVideoInfo = null;
        Thumbnail        = null;
        AvailableFormats.Clear();

        try
        {
            var info = await _ytDlp.GetVideoInfoAsync(UrlText.Trim());
            CurrentVideoInfo = info;
            InfoTitle        = info.Title;
            InfoDuration     = info.DurationFormatted;
            InfoUploader     = info.Uploader;
            IsPlaylist       = info.IsPlaylist;

            foreach (var f in info.Formats)
                AvailableFormats.Add(f);

            SelectedFormat = AvailableFormats.FirstOrDefault();
            _ = LoadThumbnailAsync(info.ThumbnailUrl);
        }
        catch (YtDlpException ex) when (ex.IsDrmProtected)
        {
            ShowError("Контент защищён DRM — загрузка невозможна.");
        }
        catch (OperationCanceledException)
        {
            ShowError("Операция отменена.");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            IsBusy      = false;
            BusyMessage = null;
        }
    }

    private bool CanFetch() => !IsBusy && !string.IsNullOrWhiteSpace(UrlText);

    [RelayCommand(CanExecute = nameof(CanAddToQueue))]
    private void AddToQueue()
    {
        if (CurrentVideoInfo is null) return;

        var formatSpec = ResolveFormatSpec();
        var settings   = _settings.Current;

        var task = new DownloadTask
        {
            Url             = UrlText.Trim(),
            Title           = CurrentVideoInfo.Title,
            ThumbnailUrl    = CurrentVideoInfo.ThumbnailUrl,
            FormatSpec      = formatSpec,
            OutputContainer = SelectedContainer,
            AudioOnly       = AudioOnly,
            AudioFormat     = SelectedAudioFmt,
            RemuxOnly       = settings.RemuxOnly,
            OutputFolder    = settings.DownloadFolder,
            VideoInfo       = CurrentVideoInfo,
        };

        _queue.Enqueue(task);
    }

    private bool CanAddToQueue() => !IsBusy && CurrentVideoInfo is not null && !IsPlaylist;

    [RelayCommand(CanExecute = nameof(CanOpenPlaylist))]
    private void OpenPlaylist() { }   // handled in code-behind via event
    private bool CanOpenPlaylist() => CurrentVideoInfo?.IsPlaylist == true;

    [RelayCommand]
    private void DismissError()
    {
        ErrorMessage = null;
        HasError     = false;
    }

    // ── Public helpers (called from code-behind) ──────────────────────────────

    public void EnqueuePlaylistItems(IEnumerable<PlaylistItemVm> selected)
    {
        var settings = _settings.Current;
        foreach (var item in selected.Where(i => i.IsSelected))
        {
            var url = item.Url;
            if (string.IsNullOrEmpty(url)) continue;

            var task = new DownloadTask
            {
                Url             = url,
                Title           = item.Title,
                ThumbnailUrl    = item.Info.ThumbnailUrl,
                FormatSpec      = ResolveFormatSpec(),
                OutputContainer = SelectedContainer,
                AudioOnly       = AudioOnly,
                AudioFormat     = SelectedAudioFmt,
                RemuxOnly       = settings.RemuxOnly,
                OutputFolder    = settings.DownloadFolder,
                VideoInfo       = item.Info,
            };
            _queue.Enqueue(task);
        }
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    private string ResolveFormatSpec()
    {
        if (AudioOnly) return "bestaudio";

        if (SelectedFormat is not null)
        {
            return SelectedFormat.Type == FormatType.VideoOnly
                ? $"{SelectedFormat.FormatId}+bestaudio/best"
                : SelectedFormat.FormatId;
        }

        return SelectedPreset switch
        {
            "1080p" => "bestvideo[height<=1080]+bestaudio/best[height<=1080]",
            "720p"  => "bestvideo[height<=720]+bestaudio/best[height<=720]",
            "480p"  => "bestvideo[height<=480]+bestaudio/best[height<=480]",
            "audio" => "bestaudio",
            _       => "bestvideo+bestaudio/best"
        };
    }

    private async Task LoadThumbnailAsync(string? url)
    {
        if (url is null) return;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource        = new Uri(url);
            bmp.DecodePixelWidth  = 240;
            bmp.CacheOption      = BitmapCacheOption.OnLoad;
            bmp.CreateOptions    = BitmapCreateOptions.IgnoreImageCache;
            bmp.EndInit();
            bmp.Freeze();
            Thumbnail = bmp;
        }
        catch
        {
            Thumbnail = null;
        }
        await Task.CompletedTask;
    }

    private void ShowError(string msg)
    {
        ErrorMessage = msg;
        HasError     = true;
    }
}
