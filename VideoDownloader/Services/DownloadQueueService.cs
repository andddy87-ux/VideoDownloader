using System.Collections.ObjectModel;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using VideoDownloader.Core;
using VideoDownloader.Models;

namespace VideoDownloader.Services;

public sealed class DownloadQueueService : IDownloadQueueService, IAsyncDisposable
{
    private readonly IYtDlpService                _ytDlp;
    private readonly ISettingsService             _settings;
    private readonly ILogger<DownloadQueueService> _log;
    private readonly Channel<DownloadTask>         _channel;
    private readonly CancellationTokenSource       _shutdown = new();
    private SemaphoreSlim                          _semaphore;

    public ObservableCollection<DownloadTask> Tasks { get; } = [];

    public DownloadQueueService(
        IYtDlpService ytDlp,
        ISettingsService settings,
        ILogger<DownloadQueueService> log)
    {
        _ytDlp     = ytDlp;
        _settings  = settings;
        _log       = log;
        _semaphore = new SemaphoreSlim(_settings.Current.MaxConcurrentDownloads);
        _channel   = Channel.CreateUnbounded<DownloadTask>(
            new UnboundedChannelOptions { SingleReader = false });

        _ = Task.Run(async () =>
        {
            try { await ProcessLoopAsync(); }
            catch (OperationCanceledException) { /* expected on shutdown */ }
            catch (Exception ex) { _log.LogCritical(ex, "ProcessLoop crashed unexpectedly"); }
        });
    }

    public void Enqueue(DownloadTask task)
    {
        task.Status = DownloadStatus.Queued;
        UI(() => Tasks.Add(task));
        _channel.Writer.TryWrite(task);
    }

    public void Pause(DownloadTask task)
    {
        if (task.Status is not DownloadStatus.Downloading) return;
        task.Cts.Cancel();
        task.Status = DownloadStatus.Paused;
    }

    public void Resume(DownloadTask task)
    {
        if (task.Status is not DownloadStatus.Paused) return;
        task.ResetCts();
        task.Status = DownloadStatus.Queued;
        _channel.Writer.TryWrite(task);
    }

    public void Cancel(DownloadTask task)
    {
        task.Cts.Cancel();
        task.Status = DownloadStatus.Cancelled;
    }

    public void Remove(DownloadTask task)
    {
        task.Cts.Cancel();
        UI(() => Tasks.Remove(task));
    }

    public void Retry(DownloadTask task)
    {
        task.ResetCts();
        task.ErrorMessage = null;
        task.ProgressPct  = 0;
        task.SpeedText    = string.Empty;
        task.EtaText      = string.Empty;
        task.Status       = DownloadStatus.Queued;
        _channel.Writer.TryWrite(task);
    }

    // ── Background processor ─────────────────────────────────────────────────

    private async Task ProcessLoopAsync()
    {
        await foreach (var task in _channel.Reader.ReadAllAsync(_shutdown.Token))
        {
            if (task.Status is DownloadStatus.Cancelled or DownloadStatus.Completed)
                continue;

            await _semaphore.WaitAsync(_shutdown.Token).ConfigureAwait(false);

            _ = Task.Run(async () =>
            {
                try
                {
                    await _ytDlp.DownloadAsync(task, task.Cts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    UI(() =>
                    {
                        if (task.Status is not DownloadStatus.Paused)
                            task.Status = DownloadStatus.Cancelled;
                    });
                }
                catch (YtDlpException ex)
                {
                    _log.LogError(ex, "Download failed: {Url}", task.Url);
                    UI(() =>
                    {
                        task.Status       = DownloadStatus.Error;
                        task.ErrorMessage = ex.Message;
                    });
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "Unexpected error: {Url}", task.Url);
                    UI(() =>
                    {
                        task.Status       = DownloadStatus.Error;
                        task.ErrorMessage = $"Непредвиденная ошибка: {ex.Message}";
                    });
                }
                finally
                {
                    _semaphore.Release();
                }
            });
        }
    }

    private static void UI(Action a) =>
        System.Windows.Application.Current.Dispatcher.Invoke(a);

    public async ValueTask DisposeAsync()
    {
        _shutdown.Cancel();
        _channel.Writer.Complete();
        await Task.Delay(300).ConfigureAwait(false);
        _semaphore.Dispose();
        _shutdown.Dispose();
    }
}
