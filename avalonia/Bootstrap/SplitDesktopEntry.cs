using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace ShareFileWatch;

internal static class SplitDesktopEntry
{
    internal static int Start(string[] args)
    {
#if KAWATTAYO_COMMUNICATION_ONLY
        if (args is [MapMockWorker.Switch]) return MapMockWorker.Run().GetAwaiter().GetResult();
        if (args.FirstOrDefault() == MapObservationLaunch.Switch)
        {
            if (!MapObservationLaunch.TryParse(args, out var launch) || launch is null ||
                !MapObservationLaunch.IsAdministrator()) return 1;
            using var log = AppLog.Initialize();
            SplitDesktopApp.ObservationLaunch = launch;
            return Run([]);
        }
#endif
        using var mutex = new Mutex(false, MutexName());
        bool owner;
        try { owner = mutex.WaitOne(0); }
        catch (AbandonedMutexException) { owner = true; }
        if (!owner)
        {
#if KAWATTAYO_WATCH_ONLY
            if (WindowActivation.Send(WindowActivation.FromArguments(args))) return 0;
#endif
            WinDesktop.Message("このアプリはすでに起動しています。");
            return 1;
        }
        using var appLog = AppLog.Initialize();
        try
        {
#if KAWATTAYO_TRIAL_ONLY
            if (args is ["--import-checkpoints", var source])
            {
                try
                {
                    TrialCheckpointTransfer.Import(source, AppContext.BaseDirectory);
                    return 0;
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
                {
                    AppLog.Error("desktop.checkpoint_import_failed", error);
                    WinDesktop.Message(error.Message);
                    return 1;
                }
            }
#endif
            return Run(args);
        }
        finally { mutex.ReleaseMutex(); }
    }

    private static string MutexName()
    {
#if KAWATTAYO_WATCH_ONLY
        // 旧統合版の更新監視と同時起動しない。
        return @"Local\ShareFileWatch-v1";
#else
        string path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory)).ToUpperInvariant();
        string key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path)));
        return $@"Local\{typeof(SplitDesktopEntry).Assembly.GetName().Name}-{key}";
#endif
    }

    private static int Run(string[] args)
    {
        try
        {
#if KAWATTAYO_COMMUNICATION_ONLY
            var mode = SplitDesktopApp.ObservationLaunch is null ? ShutdownMode.OnLastWindowClose : ShutdownMode.OnMainWindowClose;
#else
            const ShutdownMode mode = ShutdownMode.OnMainWindowClose;
#endif
            return AppBuilder.Configure<SplitDesktopApp>().UseWin32().UseSkia().UseHarfBuzz()
                .StartWithClassicDesktopLifetime(args, mode);
        }
        catch (Exception error)
        {
            AppLog.Error("desktop.unhandled", error);
            WinDesktop.Message(error.Message);
            return 1;
        }
    }
}

internal sealed class SplitDesktopApp : Application
{
#if KAWATTAYO_COMMUNICATION_ONLY
    internal static MapObservationLaunch? ObservationLaunch;
#endif
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
#if KAWATTAYO_COMMUNICATION_ONLY
        Styles.Add(new global::Dock.Avalonia.Themes.Fluent.DockFluentTheme());
#endif
        DesktopAppearance.Install(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string directory = AppContext.BaseDirectory;
#if KAWATTAYO_WATCH_ONLY
            var monitor = new MonitorSession(StateStore.BesideExecutable(directory), new AvaloniaMonitorTimer(), new AvaloniaMonitorTimer());
            var window = new DesktopWindow(monitor, new WindowsAppPaths(directory).CreateCheckpoints());
            desktop.MainWindow = window;
            if (WindowActivation.FromArguments(desktop.Args ?? []) == WindowRequest.Collector)
            {
                window.ShowActivated = false;
                window.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
                {
                    window.ShowActivated = true;
                    window.ActivateWindow(WindowRequest.Collector);
                    window.Hide();
                });
            }
#elif KAWATTAYO_COMMUNICATION_ONLY
            if (ObservationLaunch is { } launch)
            {
                RequestedThemeVariant = launch.Dark ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
                desktop.MainWindow = new CommunicationMapWindow(observationLaunch: launch);
            }
            else desktop.MainWindow = new CommunicationDesktop(directory).CreateMainWindow();
#elif KAWATTAYO_TRIAL_ONLY
            desktop.MainWindow = new TrialDesktop(directory).CreateMainWindow();
#endif
        }
        base.OnFrameworkInitializationCompleted();
    }
}
