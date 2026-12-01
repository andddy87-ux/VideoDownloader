using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VideoDownloader.Models;
using VideoDownloader.Services;

namespace VideoDownloader.ViewModels;

public sealed partial class DownloadTaskViewModel : ObservableObject
{
    public  DownloadTask           Task   { get; }
    private readonly IDownloadQueueService _queue;

    public DownloadTaskViewModel(DownloadTask task, IDownloadQueueService queue)
    {
        Task   = task;
        _queue = queue;

        // Forward all property changes from the domain model to this VM
        task.PropertyChanged += (_, e) =>
        {
            OnPropertyChanged(e.PropertyName);

            // Re-evaluate command availability when status changes
            if (e.PropertyName == nameof(DownloadTask.Status)
             || e.PropertyName == nameof(DownloadTask.ActualFilePath))
            {
                PauseCommand.NotifyCanExecuteChanged();
                ResumeCommand.NotifyCanExecuteChanged();
                CancelCommand.NotifyCanExecuteChanged();
                RetryCommand.NotifyCanExecuteChanged();
                OpenFolderCommand.NotifyCanExecuteChanged();
            }
        };
    }

    // Forwarded properties
    public string         Title       => Task.Title;
    public string?        Thumbnail   => Task.ThumbnailUrl;
    public double         Progress    => Task.ProgressPct;
    public string         Speed       => Task.SpeedText;
    public string         Eta         => Task.EtaText;
    public string         Size        => Task.SizeText;
    public string         StatusLabel => Task.StatusLabel;
    public string?        Error       => Task.ErrorMessage;
    public DownloadStatus Status      => Task.Status;

    private bool CanPause()      => Task.Status == DownloadStatus.Downloading;
    private bool CanResume()     => Task.Status == DownloadStatus.Paused;
    private bool CanCancel()     => Task.Status is DownloadStatus.Downloading
                                                 or DownloadStatus.Queued
                                                 or DownloadStatus.Paused;
    private bool CanRetry()      => Task.Status is DownloadStatus.Error
                                                 or DownloadStatus.Cancelled;
    private bool CanOpenFolder() => Task.Status == DownloadStatus.Completed
                                    && !string.IsNullOrEmpty(Task.ActualFilePath);

    [RelayCommand(CanExecute = nameof(CanPause))]
    private void Pause() => _queue.Pause(Task);

    [RelayCommand(CanExecute = nameof(CanResume))]
    private void Resume() => _queue.Resume(Task);

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel() => _queue.Cancel(Task);

    [RelayCommand(CanExecute = nameof(CanRetry))]
    private void Retry() => _queue.Retry(Task);

    [RelayCommand]
    private void Remove() => _queue.Remove(Task);

    [RelayCommand(CanExecute = nameof(CanOpenFolder))]
    private void OpenFolder()
    {
        var path = Task.ActualFilePath;
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
            Process.Start("explorer.exe", $"/select,\"{path}\"");
        else if (Directory.Exists(Task.OutputFolder))
            Process.Start("explorer.exe", Task.OutputFolder);
    }
}
