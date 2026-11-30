using System.Text.RegularExpressions;
using System.Globalization;

namespace VideoDownloader.Helpers;

public sealed record ProgressInfo(
    string Status,
    double Percent,
    string SpeedText,
    string EtaText,
    string SizeText);

public static class ProgressParser
{
    // Matches our custom progress template:
    // "download:%(progress.status)s|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s|%(progress._total_bytes_estimate_str)s"
    private static readonly Regex s_template =
        new(@"^download:(.+)\|(.+)\|(.+)\|(.+)\|(.+)$", RegexOptions.Compiled);

    // Fallback: "[download]  25.0% of 120.00MiB at   5.00MiB/s ETA 00:57"
    private static readonly Regex s_default =
        new(@"\[download\]\s+(?<pct>[\d.]+)%.*?at\s+(?<spd>\S+)\s+ETA\s+(?<eta>\S+)",
            RegexOptions.Compiled);

    public static ProgressInfo? TryParse(string line)
    {
        var m = s_template.Match(line);
        if (m.Success)
        {
            double.TryParse(m.Groups[2].Value.Trim().TrimEnd('%'),
                NumberStyles.Float, CultureInfo.InvariantCulture, out var pct);
            return new ProgressInfo(
                m.Groups[1].Value.Trim(),
                pct,
                m.Groups[3].Value.Trim(),
                m.Groups[4].Value.Trim(),
                m.Groups[5].Value.Trim());
        }

        m = s_default.Match(line);
        if (m.Success)
        {
            double.TryParse(m.Groups["pct"].Value,
                NumberStyles.Float, CultureInfo.InvariantCulture, out var pct);
            return new ProgressInfo(
                "downloading", pct,
                m.Groups["spd"].Value,
                m.Groups["eta"].Value,
                string.Empty);
        }

        return null;
    }
}
