using System.IO;
using Microsoft.Extensions.Logging;
using VideoDownloader.Core;
using VideoDownloader.Models;

namespace VideoDownloader.Services;

public sealed class YtDlpService : IYtDlpService
{
    private readonly YtDlpWrapper          _wrapper;
    private readonly ISettingsService      _settings;
    private readonly ILogger<YtDlpService> _log;

    public YtDlpService(YtDlpWrapper wrapper,
                        ISettingsService settings,
                        ILogger<YtDlpService> log)
    {
        _wrapper  = wrapper;
        _settings = settings;
        _log      = log;
    }

    public Task<VideoInfo> GetVideoInfoAsync(string url, CancellationToken ct) =>
        _wrapper.GetVideoInfoAsync(_settings.ResolveYtDlpPath(), url, ct);

    public async Task DownloadAsync(DownloadTask task, CancellationToken ct)
    {
        Directory.CreateDirectory(task.OutputFolder);

        Dispatch(() => task.Status = DownloadStatus.Downloading);

        var filePath = await _wrapper.DownloadAsync(
            _settings.ResolveYtDlpPath(),
            _settings.ResolveFfmpegDir(),
            task,
            progress => Dispatch(() =>
            {
                task.ProgressPct = progress.Percent;
                task.SpeedText   = progress.SpeedText;
                task.EtaText     = progress.EtaText;
                task.SizeText    = progress.SizeText;
            }),
            status => Dispatch(() => task.Status = status),
            ct);

        if (!ct.IsCancellationRequested)
        {
            Dispatch(() =>
            {
                task.Status         = DownloadStatus.Completed;
                task.ProgressPct    = 100;
                task.ActualFilePath = filePath ?? string.Empty;
            });
        }
    }

    public Task<string?> GetInstalledVersionAsync(CancellationToken ct) =>
        _wrapper.GetVersionAsync(_settings.ResolveYtDlpPath(), ct);

    private static void Dispatch(Action a) =>
        System.Windows.Application.Current.Dispatcher.Invoke(a);
}
