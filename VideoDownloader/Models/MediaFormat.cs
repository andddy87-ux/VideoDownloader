using VideoDownloader.Helpers;

namespace VideoDownloader.Models;

public enum FormatType { VideoAudio, VideoOnly, AudioOnly }

public sealed class MediaFormat
{
    public string   FormatId      { get; init; } = string.Empty;
    public string?  FormatNote    { get; init; }
    public string   Ext           { get; init; } = string.Empty;
    public int?     Width         { get; init; }
    public int?     Height        { get; init; }
    public double?  Fps           { get; init; }
    public string?  VCodec        { get; init; }
    public string?  ACodec        { get; init; }
    public double?  Tbr           { get; init; }
    public double?  Vbr           { get; init; }
    public double?  Abr           { get; init; }
    public long?    Filesize      { get; init; }
    public long?    FilesizeApprox { get; init; }
    public string?  Protocol      { get; init; }
    public FormatType Type        { get; init; }

    public string QualityLabel =>
        Height.HasValue
            ? $"{Height}p{(Fps is > 30 ? $"{Fps:F0}" : "")}"
            : "Audio";

    public string Resolution =>
        Width.HasValue && Height.HasValue ? $"{Width}×{Height}" : "—";

    public long EstimatedFilesize => Filesize ?? FilesizeApprox ?? 0;

    public string DisplaySize => FileSizeHelper.Format(EstimatedFilesize);

    public string BitrateText =>
        Tbr.HasValue ? $"{Tbr:F0} kbps" : "?";
}
