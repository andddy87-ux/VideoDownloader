using CommunityToolkit.Mvvm.ComponentModel;

namespace VideoDownloader.Models;

public enum DownloadStatus
{
    Pending,
    FetchingInfo,
    Queued,
    Downloading,
    Merging,
    Completed,
    Error,
    Paused,
    Cancelled
}

public sealed partial class DownloadTask : ObservableObject
{
    public Guid     Id        { get; } = Guid.NewGuid();
    public string   Url       { get; init; } = string.Empty;
    public DateTime CreatedAt { get; }      = DateTime.Now;

    [ObservableProperty] private string         _title          = string.Empty;
    [ObservableProperty] private string?        _thumbnailUrl;
    [ObservableProperty] private DownloadStatus _status         = DownloadStatus.Pending;
    [ObservableProperty] private double         _progressPct;
    [ObservableProperty] private string         _speedText      = string.Empty;
    [ObservableProperty] private string         _etaText        = string.Empty;
    [ObservableProperty] private string         _sizeText       = string.Empty;
    [ObservableProperty] private string?        _errorMessage;
    [ObservableProperty] private string         _outputFolder   = string.Empty;
    [ObservableProperty] private string         _actualFilePath = string.Empty;

    // Format / output selection
    public string FormatSpec      { get; set; } = "bestvideo+bestaudio/best";
    public string OutputContainer { get; set; } = "mp4";
    public bool   AudioOnly       { get; set; }
    public string AudioFormat     { get; set; } = "m4a";
    public bool   RemuxOnly       { get; set; } = true;

    public VideoInfo?             VideoInfo { get; set; }
    public CancellationTokenSource Cts      { get; private set; } = new();

    public string StatusLabel => Status switch
    {
        DownloadStatus.Pending      => "Ожидание",
        DownloadStatus.FetchingInfo => "Получение информации…",
        DownloadStatus.Queued       => "В очереди",
        DownloadStatus.Downloading  => "Загрузка",
        DownloadStatus.Merging      => "Обработка…",
        DownloadStatus.Completed    => "Готово",
        DownloadStatus.Error        => "Ошибка",
        DownloadStatus.Paused       => "Пауза",
        DownloadStatus.Cancelled    => "Отменено",
        _                           => string.Empty
    };

    public void ResetCts()
    {
        Cts.Dispose();
        Cts = new CancellationTokenSource();
    }
}
