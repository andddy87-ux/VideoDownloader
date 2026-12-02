using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using VideoDownloader.Helpers;
using VideoDownloader.Models;
using VideoDownloader.Services;

namespace VideoDownloader.Core;

// ── JSON DTOs (match yt-dlp --dump-json output) ──────────────────────────────

internal sealed class YtDlpFormat
{
    [JsonPropertyName("format_id")]       public string?  FormatId       { get; init; }
    [JsonPropertyName("format_note")]     public string?  FormatNote     { get; init; }
    [JsonPropertyName("ext")]             public string?  Ext            { get; init; }
    [JsonPropertyName("width")]           public int?     Width          { get; init; }
    [JsonPropertyName("height")]          public int?     Height         { get; init; }
    [JsonPropertyName("fps")]             public double?  Fps            { get; init; }
    [JsonPropertyName("vcodec")]          public string?  VCodec         { get; init; }
    [JsonPropertyName("acodec")]          public string?  ACodec         { get; init; }
    [JsonPropertyName("tbr")]             public double?  Tbr            { get; init; }
    [JsonPropertyName("vbr")]             public double?  Vbr            { get; init; }
    [JsonPropertyName("abr")]             public double?  Abr            { get; init; }
    [JsonPropertyName("filesize")]        public long?    Filesize       { get; init; }
    [JsonPropertyName("filesize_approx")] public long?    FilesizeApprox { get; init; }
    [JsonPropertyName("protocol")]        public string?  Protocol       { get; init; }
}

internal sealed class YtDlpEntry
{
    [JsonPropertyName("id")]          public string? Id         { get; init; }
    [JsonPropertyName("title")]       public string? Title      { get; init; }
    [JsonPropertyName("url")]         public string? Url        { get; init; }
    [JsonPropertyName("webpage_url")] public string? WebpageUrl { get; init; }
    [JsonPropertyName("duration")]    public double? Duration   { get; init; }
    [JsonPropertyName("thumbnail")]   public string? Thumbnail  { get; init; }
    [JsonPropertyName("uploader")]    public string? Uploader   { get; init; }
}

internal sealed class YtDlpRoot
{
    [JsonPropertyName("_type")]        public string?           Type        { get; init; }
    [JsonPropertyName("id")]           public string?           Id          { get; init; }
    [JsonPropertyName("title")]        public string?           Title       { get; init; }
    [JsonPropertyName("description")]  public string?           Description { get; init; }
    [JsonPropertyName("duration")]     public double?           Duration    { get; init; }
    [JsonPropertyName("thumbnail")]    public string?           Thumbnail   { get; init; }
    [JsonPropertyName("uploader")]     public string?           Uploader    { get; init; }
    [JsonPropertyName("webpage_url")]  public string?           WebpageUrl  { get; init; }
    [JsonPropertyName("extractor")]    public string?           Extractor   { get; init; }
    [JsonPropertyName("view_count")]   public long?             ViewCount   { get; init; }
    [JsonPropertyName("upload_date")]  public string?           UploadDate  { get; init; }
    [JsonPropertyName("is_live")]      public bool?             IsLive      { get; init; }
    [JsonPropertyName("formats")]      public List<YtDlpFormat>? Formats    { get; init; }
    [JsonPropertyName("entries")]      public List<YtDlpEntry>?  Entries    { get; init; }
}

// ── DRM detection ─────────────────────────────────────────────────────────────

internal static class DrmDetector
{
    private static readonly string[] s_patterns =
    [
        "drm protected", "digital rights management",
        "this video is protected",
        "this content is protected",
    ];

    public static bool IsDrm(string stderr) =>
        s_patterns.Any(p => stderr.Contains(p, StringComparison.OrdinalIgnoreCase));
}

// ── Main wrapper ──────────────────────────────────────────────────────────────

public sealed class YtDlpWrapper
{
    private readonly ProcessRunner         _runner;
    private readonly ILogger<YtDlpWrapper> _log;
    private readonly ISettingsService      _settings;

    private static readonly JsonSerializerOptions s_json =
        new() { PropertyNameCaseInsensitive = true };

    public YtDlpWrapper(ProcessRunner runner, ILogger<YtDlpWrapper> log, ISettingsService settings)
    {
        _runner   = runner;
        _log      = log;
        _settings = settings;
    }

    // ── Metadata ──────────────────────────────────────────────────────────────

    public async Task<VideoInfo> GetVideoInfoAsync(
        string ytDlpPath, string url, CancellationToken ct = default)
    {
        url = ArgumentSanitizer.SanitizeUrl(url);

        // Flat playlist first to quickly detect playlist vs single video
        var metaArgs = new List<string> { "--dump-json", "--flat-playlist", "--no-warnings", "--no-call-home" };
        AppendCommonArgs(metaArgs);
        metaArgs.Add(url);
        var r = await _runner.RunAsync(ytDlpPath, metaArgs, ct: ct);

        ThrowIfError(r);

        var root = Deserialize<YtDlpRoot>(r.Stdout.Trim());
        if (root is null)
            throw new YtDlpException("Не удалось разобрать ответ yt-dlp.");

        if (root.Type is "playlist" && root.Entries?.Count > 0)
            return MapPlaylist(root);

        // Single video – refetch with full format info
        return await GetSingleAsync(ytDlpPath, url, ct);
    }

    private async Task<VideoInfo> GetSingleAsync(
        string ytDlpPath, string url, CancellationToken ct)
    {
        var singleArgs = new List<string> { "--dump-json", "--no-playlist", "--no-warnings", "--no-call-home" };
        AppendCommonArgs(singleArgs);
        singleArgs.Add(url);
        var r = await _runner.RunAsync(ytDlpPath, singleArgs, ct: ct);
        ThrowIfError(r);
        return MapVideo(Deserialize<YtDlpRoot>(r.Stdout.Trim())
            ?? throw new YtDlpException("Не удалось разобрать метаданные видео."));
    }

    // ── Download ──────────────────────────────────────────────────────────────

    /// <returns>Path of the downloaded file, or null if cancelled.</returns>
    public async Task<string?> DownloadAsync(
        string              ytDlpPath,
        string              ffmpegDir,
        DownloadTask        task,
        Action<ProgressInfo> onProgress,
        Action<DownloadStatus> onStatusChange,
        CancellationToken   ct = default)
    {
        string? capturedFilePath = null;
        var args = BuildDownloadArgs(task, ffmpegDir);
        _log.LogInformation("yt-dlp args: {A}", string.Join(' ', args));

        void HandleLine(string line)
        {
            var info = ProgressParser.TryParse(line);
            if (info is not null)
            {
                onProgress(info);
                return;
            }
            if (line.Contains("[Merger]") || line.Contains("[ExtractAudio]"))
                onStatusChange(DownloadStatus.Merging);

            // Capture final file path printed by --print after_move:filepath
            if (capturedFilePath is null && line.Length > 3
                && !line.StartsWith('[') && !line.StartsWith("download:")
                && (line.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)
                 || line.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase)
                 || line.EndsWith(".webm", StringComparison.OrdinalIgnoreCase)
                 || line.EndsWith(".m4a", StringComparison.OrdinalIgnoreCase)
                 || line.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)
                 || line.EndsWith(".opus", StringComparison.OrdinalIgnoreCase)
                 || line.EndsWith(".flac", StringComparison.OrdinalIgnoreCase)))
            {
                capturedFilePath = line.Trim();
            }
        }

        var result = await _runner.RunAsync(
            ytDlpPath, args,
            onStdout: HandleLine,
            onStderr: HandleLine,
            ct: ct);

        if (ct.IsCancellationRequested) return null;

        if (!result.Success)
        {
            var isDrm = DrmDetector.IsDrm(result.Stderr);
            throw new YtDlpException(
                isDrm ? "Контент защищён DRM. Загрузка невозможна."
                      : FirstErrorLine(result.Stderr),
                isDrm);
        }

        return capturedFilePath;
    }

    // ── Version ───────────────────────────────────────────────────────────────

    public async Task<string?> GetVersionAsync(string ytDlpPath, CancellationToken ct = default)
    {
        var r = await _runner.RunAsync(ytDlpPath, ["--version"], ct: ct);
        return r.Success ? r.Stdout.Trim() : null;
    }

    // ── Arg builder ───────────────────────────────────────────────────────────

    private List<string> BuildDownloadArgs(DownloadTask t, string ffmpegDir)
    {
        var s = _settings.Current;
        var args = new List<string>
        {
            "--newline",
            "--no-warnings",
            "--no-call-home",
            "--progress-template",
            "download:%(progress.status)s|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s|%(progress._total_bytes_estimate_str)s",
            "--print", "after_move:filepath",
            "--concurrent-fragments", s.MaxConcurrentFragments.ToString(),
            "--continue",
        };

        if (t.AudioOnly)
        {
            args.AddRange(["-x", "--audio-format", t.AudioFormat]);
        }
        else
        {
            args.AddRange(["-f", t.FormatSpec]);
            args.AddRange(t.RemuxOnly
                ? ["--remux-video", t.OutputContainer]
                : ["--merge-output-format", t.OutputContainer]);
        }

        if (!string.IsNullOrWhiteSpace(ffmpegDir))
            args.AddRange(["--ffmpeg-location", ffmpegDir]);

        if (s.SpeedLimitKbps > 0)
            args.AddRange(["--limit-rate", $"{s.SpeedLimitKbps}K"]);

        AppendCommonArgs(args);

        // Output path uses yt-dlp template; actual path is captured from stdout
        var outputTemplate = Path.Combine(
            ArgumentSanitizer.SanitizePath(t.OutputFolder),
            "%(title)s.%(ext)s");
        args.AddRange(["-o", outputTemplate]);

        args.Add(ArgumentSanitizer.SanitizeUrl(t.Url));
        return args;
    }

    private void AppendCommonArgs(List<string> args)
    {
        var s = _settings.Current;
        if (!string.IsNullOrWhiteSpace(s.ProxyUrl))
            args.AddRange(["--proxy", s.ProxyUrl]);
        if (!string.IsNullOrWhiteSpace(s.CookiesFilePath))
            args.AddRange(["--cookies", s.CookiesFilePath]);
        if (!string.IsNullOrWhiteSpace(s.UserAgent))
            args.AddRange(["--user-agent", s.UserAgent]);
        if (s.NoCertChecks)
            args.Add("--no-check-certificates");
        if (!string.IsNullOrWhiteSpace(s.CookiesFromBrowser))
            args.AddRange(["--cookies-from-browser", s.CookiesFromBrowser]);
    }

    // ── Mappers ───────────────────────────────────────────────────────────────

    private static VideoInfo MapPlaylist(YtDlpRoot r)
    {
        var items = (r.Entries ?? [])
            .Where(e => e.Id is not null && e.Title is not null)
            .Select(e => new VideoInfo
            {
                Id          = e.Id!,
                Title       = e.Title!,
                ThumbnailUrl = e.Thumbnail,
                WebpageUrl  = e.WebpageUrl ?? e.Url,
                Duration    = e.Duration,
                Uploader    = e.Uploader,
            })
            .ToList();

        return new VideoInfo
        {
            Id           = r.Id ?? string.Empty,
            Title        = r.Title ?? "Плейлист",
            IsPlaylist   = true,
            PlaylistItems = items,
        };
    }

    private static VideoInfo MapVideo(YtDlpRoot r)
    {
        var formats = (r.Formats ?? [])
            .Where(f => f.Ext is not null && f.FormatId is not null)
            .Select(f =>
            {
                var noVideo = string.IsNullOrEmpty(f.VCodec) || f.VCodec == "none";
                var noAudio = string.IsNullOrEmpty(f.ACodec) || f.ACodec == "none";
                var type = (noVideo, noAudio) switch
                {
                    (false, false) => FormatType.VideoAudio,
                    (false, true)  => FormatType.VideoOnly,
                    _              => FormatType.AudioOnly,
                };
                return new MediaFormat
                {
                    FormatId       = f.FormatId!,
                    FormatNote     = f.FormatNote,
                    Ext            = f.Ext!,
                    Width          = f.Width,
                    Height         = f.Height,
                    Fps            = f.Fps,
                    VCodec         = f.VCodec,
                    ACodec         = f.ACodec,
                    Tbr            = f.Tbr,
                    Vbr            = f.Vbr,
                    Abr            = f.Abr,
                    Filesize       = f.Filesize,
                    FilesizeApprox = f.FilesizeApprox,
                    Protocol       = f.Protocol,
                    Type           = type,
                };
            })
            .OrderByDescending(f => f.Height ?? 0)
            .ThenByDescending(f => f.Tbr ?? 0)
            .ToList();

        return new VideoInfo
        {
            Id           = r.Id ?? string.Empty,
            Title        = r.Title ?? "Без названия",
            Description  = r.Description,
            Duration     = r.Duration,
            ThumbnailUrl = r.Thumbnail,
            Uploader     = r.Uploader,
            WebpageUrl   = r.WebpageUrl,
            Extractor    = r.Extractor,
            ViewCount    = r.ViewCount,
            UploadDate   = r.UploadDate,
            IsLive       = r.IsLive ?? false,
            Formats      = formats,
        };
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void ThrowIfError(ProcessResult r)
    {
        if (r.Success) return;
        if (DrmDetector.IsDrm(r.Stderr))
            throw new YtDlpException("Контент защищён DRM. Загрузка невозможна.", isDrm: true);
        throw new YtDlpException(
            $"yt-dlp завершился с кодом {r.ExitCode}:\n{FirstErrorLine(r.Stderr)}");
    }

    private static string FirstErrorLine(string stderr)
    {
        var line = stderr.Split('\n')
            .FirstOrDefault(l => l.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
            ?? stderr;
        return line[..Math.Min(line.Length, 400)];
    }

    private static T? Deserialize<T>(string json) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(json, s_json); }
        catch { return null; }
    }
}
