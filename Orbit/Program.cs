namespace Orbit;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => AppLogger.Error("UI", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception) AppLogger.Error("Unhandled", exception);
        };
        ApplicationConfiguration.Initialize();

        bool quiet = args.Contains("--startup", StringComparer.OrdinalIgnoreCase);
        var options = new NamedWaitHandleOptions { CurrentUserOnly = true, CurrentSessionOnly = true };
        using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, "Orbit_Activate", options);
        using var mutex = new Mutex(true, "Orbit_SingleInstance", out bool first); // Keep compatibility with an older running instance.
        if (!first)
        {
            if (!quiet) { AllowExistingWindowToActivate(); activate.Set(); }
            return;
        }
        AppLogger.Info("Orbit started");
        using var form = new MainForm();
        using var context = new ApplicationContext();
        form.FormClosed += (_, _) => context.ExitThread();
        _ = form.Handle;
        var listener = ThreadPool.RegisterWaitForSingleObject(activate, (_, _) =>
        {
            try { form.BeginInvoke(form.ShowMainWindow); } catch (InvalidOperationException) { }
        }, null, Timeout.Infinite, false);
        try
        {
            if (!quiet) form.ShowMainWindow();
            form.RestoreStartupBall();
            Application.Run(context);
        }
        finally { listener.Unregister(null); form.Cleanup(); }
    }

    private static void AllowExistingWindowToActivate()
    {
        using var current = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var candidate in System.Diagnostics.Process.GetProcessesByName(current.ProcessName))
        {
            using (candidate)
            {
                try
                {
                    if (candidate.Id != current.Id && candidate.SessionId == current.SessionId &&
                        string.Equals(candidate.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                        NativeMethods.AllowSetForegroundWindow((uint)candidate.Id);
                }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            }
        }
    }
}
