namespace VideoDownloader.Helpers;

public static class FileSizeHelper
{
    public static string Format(long bytes) => bytes switch
    {
        0             => "—",
        < 1_024       => $"{bytes} B",
        < 1_048_576   => $"{bytes / 1024.0:F1} KB",
        < 1_073_741_824 => $"{bytes / 1_048_576.0:F1} MB",
        _             => $"{bytes / 1_073_741_824.0:F2} GB"
    };
}
