using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using VideoDownloader.Models;

namespace VideoDownloader.Services;

public sealed class SettingsService : ISettingsService
{
    private static readonly string s_configPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "VideoDownloader", "settings.json");

    private static readonly string s_binDir =
        Path.Combine(AppContext.BaseDirectory, "bin");

    private readonly ILogger<SettingsService> _log;
    public AppSettings Current { get; private set; }

    public SettingsService(ILogger<SettingsService> log)
    {
        _log    = log;
        Current = Load();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(s_configPath)!);
            File.WriteAllText(s_configPath,
                JsonSerializer.Serialize(Current,
                    new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to save settings");
        }
    }

    public void Reload() => Current = Load();

    public string ResolveYtDlpPath()
    {
        if (!string.IsNullOrWhiteSpace(Current.YtDlpPath) && File.Exists(Current.YtDlpPath))
            return Current.YtDlpPath;
        var bundled = Path.Combine(s_binDir, "yt-dlp.exe");
        return File.Exists(bundled) ? bundled : "yt-dlp";
    }

    public string ResolveFfmpegDir()
    {
        if (!string.IsNullOrWhiteSpace(Current.FfmpegPath) && File.Exists(Current.FfmpegPath))
            return Path.GetDirectoryName(Current.FfmpegPath)!;
        return File.Exists(Path.Combine(s_binDir, "ffmpeg.exe")) ? s_binDir : string.Empty;
    }

    private AppSettings Load()
    {
        try
        {
            if (File.Exists(s_configPath))
                return JsonSerializer.Deserialize<AppSettings>(
                    File.ReadAllText(s_configPath)) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Could not load settings; using defaults");
        }
        return new AppSettings();
    }
}
