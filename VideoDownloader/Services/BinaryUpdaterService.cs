using System.IO;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace VideoDownloader.Services;

public sealed class BinaryUpdaterService : IBinaryUpdaterService, IDisposable
{
    private readonly HttpClient                    _http;
    private readonly ILogger<BinaryUpdaterService> _log;

    private const string YtDlpApi =
        "https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest";

    public BinaryUpdaterService(ILogger<BinaryUpdaterService> log)
    {
        _log  = log;
        _http = new HttpClient();
        _http.DefaultRequestHeaders.Add("User-Agent", "VideoDownloader/1.0");
        _http.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<string?> GetLatestYtDlpVersionAsync(CancellationToken ct)
    {
        try
        {
            var json = await _http.GetStringAsync(YtDlpApi, ct);
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("tag_name").GetString();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Could not check yt-dlp version");
            return null;
        }
    }

    public async Task UpdateYtDlpAsync(
        string targetPath, IProgress<double> progress, CancellationToken ct)
    {
        var json = await _http.GetStringAsync(YtDlpApi, ct);
        using var doc = JsonDocument.Parse(json);

        string? downloadUrl = null;
        foreach (var asset in doc.RootElement.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() == "yt-dlp.exe")
            {
                downloadUrl = asset.GetProperty("browser_download_url").GetString();
                break;
            }
        }

        if (downloadUrl is null)
            throw new InvalidOperationException("yt-dlp.exe не найден в последнем релизе.");

        await DownloadFileAsync(downloadUrl, targetPath, progress, ct);
        _log.LogInformation("yt-dlp updated at {Path}", targetPath);
    }

    private async Task DownloadFileAsync(
        string url, string dest, IProgress<double> progress, CancellationToken ct)
    {
        using var resp = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        var total = resp.Content.Headers.ContentLength ?? -1L;
        var tmp   = dest + ".tmp";

        await using var fs     = File.Create(tmp);
        await using var stream = await resp.Content.ReadAsStreamAsync(ct);

        var buffer      = new byte[81920];
        long downloaded = 0;
        int  read;

        while ((read = await stream.ReadAsync(buffer, ct)) > 0)
        {
            await fs.WriteAsync(buffer.AsMemory(0, read), ct);
            downloaded += read;
            if (total > 0) progress.Report((double)downloaded / total * 100);
        }

        fs.Close();
        if (File.Exists(dest)) File.Replace(tmp, dest, null);
        else File.Move(tmp, dest);
    }

    public void Dispose() => _http.Dispose();
}
