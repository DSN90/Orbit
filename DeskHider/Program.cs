namespace DeskHider;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => AppLogger.Error("UI", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception) AppLogger.Error("Unhandled", exception);
        };
        ApplicationConfiguration.Initialize();

        // Share the legacy mutex so old and renamed builds cannot install duplicate hooks.
        using var mutex = new System.Threading.Mutex(true, "DeskHider_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            bool english = ConfigManager.Load().Language == "English";
            AppDialog.Show(english ? "Orbit is already running. Open it from the system tray." : "星环已在运行中，请从托盘打开。", AppBrand.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        AppLogger.Info("Orbit started");
        Application.Run(new MainForm());
    }
}
