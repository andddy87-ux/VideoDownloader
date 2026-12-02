using System.IO;

namespace VideoDownloader.Models;

public sealed class AppSettings
{
    public string DownloadFolder { get; set; } =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");

    public string FileNameTemplate         { get; set; } = "%(title)s.%(ext)s";
    public int    MaxConcurrentDownloads   { get; set; } = 3;
    public int    MaxConcurrentFragments   { get; set; } = 4;
    public int    SpeedLimitKbps           { get; set; } = 0;   // 0 = unlimited
    public string ProxyUrl                 { get; set; } = string.Empty;
    public string? CookiesFilePath         { get; set; }
    public string? UserAgent               { get; set; }
    public string YtDlpPath               { get; set; } = string.Empty;
    public string FfmpegPath              { get; set; } = string.Empty;
    public string Language                { get; set; } = "ru";
    public string Theme                   { get; set; } = "Light";
    public bool   ShowDisclaimerOnStartup { get; set; } = true;
    public string DefaultContainer        { get; set; } = "mp4";
    public string DefaultAudioFormat      { get; set; } = "m4a";
    public bool   RemuxOnly               { get; set; } = true;
    public bool   NoCertChecks            { get; set; } = false;
    public string CookiesFromBrowser      { get; set; } = string.Empty;
}
