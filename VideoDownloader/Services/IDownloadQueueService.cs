using System.Collections.ObjectModel;
using VideoDownloader.Models;

namespace VideoDownloader.Services;

public interface IDownloadQueueService
{
    ObservableCollection<DownloadTask> Tasks { get; }
    void Enqueue(DownloadTask task);
    void Pause(DownloadTask task);
    void Resume(DownloadTask task);
    void Cancel(DownloadTask task);
    void Remove(DownloadTask task);
    void Retry(DownloadTask task);
}
