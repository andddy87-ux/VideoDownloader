namespace VideoDownloader.Services;

public interface IBinaryUpdaterService
{
    Task<string?> GetLatestYtDlpVersionAsync(CancellationToken ct = default);
    Task UpdateYtDlpAsync(string targetPath, IProgress<double> progress,
                          CancellationToken ct = default);
}
