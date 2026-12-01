using VideoDownloader.Models;

namespace VideoDownloader.Services;

public interface IYtDlpService
{
    Task<VideoInfo> GetVideoInfoAsync(string url, CancellationToken ct = default);
    Task DownloadAsync(DownloadTask task, CancellationToken ct = default);
    Task<string?> GetInstalledVersionAsync(CancellationToken ct = default);
}
