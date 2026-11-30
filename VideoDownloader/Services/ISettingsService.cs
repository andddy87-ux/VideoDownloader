using VideoDownloader.Models;

namespace VideoDownloader.Services;

public interface ISettingsService
{
    AppSettings Current { get; }
    void Save();
    void Reload();
    string ResolveYtDlpPath();
    string ResolveFfmpegDir();
}
