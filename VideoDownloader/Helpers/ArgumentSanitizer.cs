using System.Text.RegularExpressions;

namespace VideoDownloader.Helpers;

/// <summary>Guards against argument injection into yt-dlp / ffmpeg child processes.</summary>
public static class ArgumentSanitizer
{
    private static readonly Regex s_urlPattern =
        new(@"^https?://[^\s""'<>\\]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly char[] s_forbiddenPathChars = ['|', '&', ';', '$', '`', '>', '<'];

    public static string SanitizeUrl(string url)
    {
        url = url.Trim();
        if (!s_urlPattern.IsMatch(url))
            throw new ArgumentException(
                $"URL contains invalid characters: {url[..Math.Min(url.Length, 80)]}");
        return url;
    }

    public static string SanitizePath(string path)
    {
        if (path.IndexOfAny(s_forbiddenPathChars) >= 0)
            throw new ArgumentException("Path contains forbidden shell characters.");
        return path;
    }

    /// <summary>Wraps a single value in double quotes and escapes internal quotes.</summary>
    public static string QuoteArg(string value) =>
        $"\"{value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"";
}
