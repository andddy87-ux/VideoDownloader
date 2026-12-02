using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using VideoDownloader.Core;
using VideoDownloader.Services;
using VideoDownloader.ViewModels;
using VideoDownloader.Views;

namespace VideoDownloader;

public partial class App : Application
{
    private IServiceProvider _sp = null!;

    // ── Startup ──────────────────────────────────────────────────────────────

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ConfigureLogging();

        // Global exception handlers — prevent silent crashes, log everything
        DispatcherUnhandledException += (_, ex) =>
        {
            Log.Fatal(ex.Exception, "UI thread unhandled exception");
            MessageBox.Show(
                $"Непредвиденная ошибка:\n{ex.Exception.Message}\n\nПодробности в логах (%AppData%\\VideoDownloader\\logs).",
                "Ошибка приложения", MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
        {
            if (ex.ExceptionObject is Exception exception)
                Log.Fatal(exception, "Unhandled domain exception (terminating={T})", ex.IsTerminating);
            Log.CloseAndFlush();
        };
        TaskScheduler.UnobservedTaskException += (_, ex) =>
        {
            Log.Warning(ex.Exception, "Unobserved task exception");
            ex.SetObserved();
        };

        _sp = BuildServices();

        // Apply saved theme before any windows open
        var settings = _sp.GetRequiredService<ISettingsService>();
        ApplyTheme(settings.Current.Theme);

        // Disclaimer
        if (settings.Current.ShowDisclaimerOnStartup)
        {
            var dlg = _sp.GetRequiredService<DisclaimerWindow>();
            if (dlg.ShowDialog() != true)
            {
                Shutdown();
                return;
            }
        }

        // Non-blocking version check on startup
        _ = Task.Run(async () =>
        {
            try
            {
                var svc     = _sp.GetRequiredService<IYtDlpService>();
                var updater = _sp.GetRequiredService<IBinaryUpdaterService>();
                var current = await svc.GetInstalledVersionAsync();
                var latest  = await updater.GetLatestYtDlpVersionAsync();

                if (current is not null && latest is not null && current != latest)
                {
                    Dispatcher.Invoke(() => MessageBox.Show(
                        $"Доступна новая версия yt-dlp: {latest}\nУстановлена: {current}\n\n" +
                        "Обновите через Настройки → «Обновить».",
                        "Обновление yt-dlp",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information));
                }
            }
            catch { /* non-critical */ }
        });

        var main = _sp.GetRequiredService<MainWindow>();
        MainWindow = main;
        main.Show();
    }

    // ── Shutdown ─────────────────────────────────────────────────────────────

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_sp is IAsyncDisposable ad)
            await ad.DisposeAsync();

        Log.CloseAndFlush();
        base.OnExit(e);
    }

    // ── Theme ─────────────────────────────────────────────────────────────────

    public static void ApplyTheme(string theme)
    {
        var dicts = Current.Resources.MergedDictionaries;
        var old   = dicts.FirstOrDefault(d =>
            d.Source?.OriginalString.Contains("/Resources/Light.xaml") == true ||
            d.Source?.OriginalString.Contains("/Resources/Dark.xaml")  == true);
        if (old is not null) dicts.Remove(old);

        dicts.Insert(0, new ResourceDictionary
        {
            Source = new Uri($"/Resources/{theme}.xaml", UriKind.Relative)
        });
    }

    // ── DI container ─────────────────────────────────────────────────────────

    private static IServiceProvider BuildServices()
    {
        var sc = new ServiceCollection();

        sc.AddLogging(b => b.ClearProviders().AddSerilog(dispose: true));

        // Core
        sc.AddSingleton<ProcessRunner>();
        sc.AddSingleton<YtDlpWrapper>();

        // Services
        sc.AddSingleton<ISettingsService,      SettingsService>();
        sc.AddSingleton<IYtDlpService,         YtDlpService>();
        sc.AddSingleton<IDownloadQueueService, DownloadQueueService>();
        sc.AddSingleton<IBinaryUpdaterService, BinaryUpdaterService>();

        // ViewModels
        sc.AddSingleton<MainViewModel>();
        sc.AddTransient<SettingsViewModel>();

        // Views
        sc.AddSingleton<MainWindow>(sp =>
            new MainWindow(sp.GetRequiredService<MainViewModel>(), sp));
        sc.AddTransient<SettingsWindow>();
        sc.AddTransient<DisclaimerWindow>();

        return sc.BuildServiceProvider();
    }

    private static void ConfigureLogging()
    {
        var logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "VideoDownloader", "logs", "app-.log");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(logPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();
    }
}
