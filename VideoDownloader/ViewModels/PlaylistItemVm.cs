using CommunityToolkit.Mvvm.ComponentModel;
using VideoDownloader.Models;

namespace VideoDownloader.ViewModels;

public sealed partial class PlaylistItemVm : ObservableObject
{
    public VideoInfo Info { get; }

    [ObservableProperty] private bool _isSelected = true;

    public PlaylistItemVm(VideoInfo info) => Info = info;

    public string Title    => Info.Title;
    public string Duration => Info.DurationFormatted;
    public string? Url     => Info.WebpageUrl;
}
