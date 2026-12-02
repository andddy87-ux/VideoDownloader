using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using VideoDownloader.Services;

namespace VideoDownloader.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsService       _settings;
    private readonly IBinaryUpdaterService  _updater;
    private readonly IYtDlpService          _ytDlp;

    public SettingsViewModel(
        ISettingsService settings,
        IBinaryUpdaterService updater,
        IYtDlpService ytDlp)
    {
        _settings = settings;
        _updater  = updater;
        _ytDlp    = ytDlp;
        Load();
    }

    [ObservableProperty] private string  _downloadFolder   = string.Empty;
    [ObservableProperty] private string  _fileNameTemplate = "%(title)s.%(ext)s";
    [ObservableProperty] private int     _maxConcurrent    = 3;
    [ObservableProperty] private int     _maxFragments     = 4;
    [ObservableProperty] private int     _speedLimitKbps   = 0;
    [ObservableProperty] private string  _proxyUrl         = string.Empty;
    [ObservableProperty] private string? _cookiesFile;
    [ObservableProperty] private string  _ytDlpPath        = string.Empty;
    [ObservableProperty] private string  _ffmpegPath       = string.Empty;
    [ObservableProperty] private string  _theme            = "Light";
    [ObservableProperty] private string  _language         = "ru";
    [ObservableProperty] private bool    _remuxOnly        = true;
    [ObservableProperty] private string  _defaultContainer = "mp4";
    [ObservableProperty] private bool    _noCertChecks          = false;
    [ObservableProperty] private string  _cookiesFromBrowser    = string.Empty;

    [ObservableProperty] private string? _ytDlpVersion;
    [ObservableProperty] private string? _updateStatus;
    [ObservableProperty] private bool    _isCheckingUpdate;

    private void Load()
    {
        var s             = _settings.Current;
        DownloadFolder    = s.DownloadFolder;
        FileNameTemplate  = s.FileNameTemplate;
        MaxConcurrent     = s.MaxConcurrentDownloads;
        MaxFragments      = s.MaxConcurrentFragments;
        SpeedLimitKbps    = s.SpeedLimitKbps;
        ProxyUrl          = s.ProxyUrl;
        CookiesFile       = s.CookiesFilePath;
        YtDlpPath         = s.YtDlpPath;
        FfmpegPath        = s.FfmpegPath;
        Theme             = s.Theme;
        Language          = s.Language;
        RemuxOnly         = s.RemuxOnly;
        DefaultContainer  = s.DefaultContainer;
        NoCertChecks         = s.NoCertChecks;
        CookiesFromBrowser   = s.CookiesFromBrowser;
    }

    [RelayCommand]
    private void Save()
    {
        var s = _settings.Current;
        s.DownloadFolder         = DownloadFolder;
        s.FileNameTemplate       = FileNameTemplate;
        s.MaxConcurrentDownloads = MaxConcurrent;
        s.MaxConcurrentFragments = MaxFragments;
        s.SpeedLimitKbps         = SpeedLimitKbps;
        s.ProxyUrl               = ProxyUrl;
        s.CookiesFilePath        = CookiesFile;
        s.YtDlpPath              = YtDlpPath;
        s.FfmpegPath             = FfmpegPath;
        s.Theme                  = Theme;
        s.Language               = Language;
        s.RemuxOnly              = RemuxOnly;
        s.DefaultContainer       = DefaultContainer;
        s.NoCertChecks           = NoCertChecks;
        s.CookiesFromBrowser     = CookiesFromBrowser;
        _settings.Save();

        // Apply theme immediately
        App.ApplyTheme(Theme);
    }

    [RelayCommand]
    private void BrowseFolder()
    {
        // OpenFolderDialog is available natively in .NET 8 WPF
        var dlg = new OpenFolderDialog
        {
            Title              = "Выберите папку для сохранения",
            InitialDirectory   = DownloadFolder,
        };
        if (dlg.ShowDialog() == true)
            DownloadFolder = dlg.FolderName;
    }

    [RelayCommand]
    private void BrowseCookies()
    {
        var dlg = new OpenFileDialog
        {
            Title  = "Выберите файл cookies",
            Filter = "Netscape cookies|cookies.txt|Все файлы|*.*",
        };
        if (dlg.ShowDialog() == true)
            CookiesFile = dlg.FileName;
    }

    [RelayCommand]
    private async Task CheckUpdateAsync()
    {
        IsCheckingUpdate = true;
        UpdateStatus     = "Проверка…";
        try
        {
            var installed = await _ytDlp.GetInstalledVersionAsync();
            var latest    = await _updater.GetLatestYtDlpVersionAsync();
            YtDlpVersion  = installed ?? "неизвестно";
            UpdateStatus  = installed == latest
                ? $"Актуальная версия: {installed}"
                : $"Доступна новая версия: {latest}  (установлена: {installed})";
        }
        catch (Exception ex)
        {
            UpdateStatus = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }

    [RelayCommand]
    private async Task UpdateYtDlpAsync()
    {
        IsCheckingUpdate = true;
        UpdateStatus     = "Обновление…";
        try
        {
            var target = _settings.ResolveYtDlpPath();
            await _updater.UpdateYtDlpAsync(target,
                new Progress<double>(p => UpdateStatus = $"Загрузка: {p:F0}%"));
            UpdateStatus = "Обновление завершено!";
            await CheckUpdateAsync();
        }
        catch (Exception ex)
        {
            UpdateStatus = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }
}
