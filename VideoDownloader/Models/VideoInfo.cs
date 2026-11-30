namespace VideoDownloader.Models;

public sealed class VideoInfo
{
    public string  Id            { get; init; } = string.Empty;
    public string  Title         { get; init; } = string.Empty;
    public string? Description   { get; init; }
    public double? Duration      { get; init; }
    public string? ThumbnailUrl  { get; init; }
    public string? Uploader      { get; init; }
    public string? WebpageUrl    { get; init; }
    public string? Extractor     { get; init; }
    public long?   ViewCount     { get; init; }
    public string? UploadDate    { get; init; }
    public bool    IsLive        { get; init; }
    public bool    IsPlaylist    { get; init; }

    public IReadOnlyList<MediaFormat> Formats       { get; init; } = [];
    public IReadOnlyList<VideoInfo>   PlaylistItems { get; init; } = [];

    public string DurationFormatted =>
        Duration.HasValue
            ? TimeSpan.FromSeconds(Duration.Value)
                .ToString(Duration >= 3600 ? @"h\:mm\:ss" : @"m\:ss")
            : "Live";
}
