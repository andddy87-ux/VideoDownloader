namespace VideoDownloader.Core;

public sealed class YtDlpException : Exception
{
    public bool IsDrmProtected { get; }

    public YtDlpException(string message, bool isDrm = false)
        : base(message) => IsDrmProtected = isDrm;
}
