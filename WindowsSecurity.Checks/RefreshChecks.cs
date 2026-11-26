using System.Diagnostics;
using System.Reflection;
using Orbit;
using Orbit.SessionMonitoring;

internal static class RefreshChecks
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static int Run()
    {
        int checks = 0;
        void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); checks++; }

        // Test the actual message-pump class without installing global hooks or
        // injecting input into the user's desktop. Deliberately do not pump UI.
        int uiThread = Environment.CurrentManagedThreadId, installThread = 0, cleanupThread = 0;
        using var pulse = new ManualResetEventSlim();
        using var stopped = new ManualResetEventSlim();
        using (var input = new InputHookThread(() => installThread = Environment.CurrentManagedThreadId,
            () => { cleanupThread = Environment.CurrentManagedThreadId; stopped.Set(); }))
        {
            Check(input.Ready.Wait(5000) && input.Ready.Result, "Input message pump starts.");
            Check(installThread != uiThread, "Hooks are installed on a dedicated thread.");
            Check(input.Post(() => { if (Environment.CurrentManagedThreadId == installThread) pulse.Set(); }), "Input work can be queued.");
            Check(pulse.Wait(2000), "Input stays responsive while the UI thread is blocked.");
            bool accepted = true;
            for (int i = 0; i < 500; i++) accepted &= input.Post(() => { });
            Check(accepted, "Input pump accepts consecutive events.");
            input.Dispose();
            Check(stopped.Wait(2000) && cleanupThread == installThread, "Hooks are removed on their owning thread.");
            Check(!input.Post(() => { }), "Stopped input pump rejects new work.");
            input.Dispose();
        }
        // Also cover stopping during startup, before the dispatcher exists.
        for (int i = 0; i < 8; i++)
        {
            using var cleaned = new ManualResetEventSlim();
            var input = new InputHookThread(() => { }, () => cleaned.Set());
            input.Dispose();
            Check(cleaned.Wait(2000), "Input startup/shutdown race is safe.");
        }

        using (var main = new MainForm(initializeServices: false))
        {
            _ = main.Handle;
            int actionThread = 0;
            using var posted = new ManualResetEventSlim();
            using (var input = new InputHookThread(() => { }, () => { }))
            {
                Check(input.Ready.Wait(5000) && input.Ready.Result, "UI-dispatch integration pump starts.");
                input.Post(() =>
                {
                    Invoke(main, "PostInputAction", (Action)(() => actionThread = Environment.CurrentManagedThreadId));
                    posted.Set();
                });
                Check(posted.Wait(2000) && actionThread == 0, "Hook actions queue without waiting for the blocked UI thread.");
                Application.DoEvents();
                Check(actionThread == uiThread, "Queued actions execute on the UI thread, not inside the hook.");
            }
            var pressed = Field<HashSet<uint>>(main, "_pressedKeys");
            var hook = new NativeMethods.MSLLHOOKSTRUCT { mouseData = (uint)NativeMethods.XBUTTON1 << 16 };
            bool Match(bool x1, bool x2) => (bool)Invoke(main, "IsHotkeyMatch", false, true, false, false, false, "",
                false, false, false, x1, x2, (IntPtr)NativeMethods.WM_XBUTTONDOWN, hook)!;
            Check(!Match(true, false), "Alt+side button requires Alt.");
            pressed.Add(0xA4);
            Check(Match(true, false) && !Match(false, true), "Alt+side button 1 is distinguished from button 2.");
            hook.mouseData = (uint)NativeMethods.XBUTTON2 << 16;
            Check(Match(false, true) && !Match(true, false), "Alt+side button 2 remains supported.");
            pressed.Clear(); pressed.Add(0xA2);
            Check((bool)Invoke(main, "IsKeyboardHotkeyMatch", true, false, false, false, false, "K", (uint)'K')!, "Keyboard-only screenshot combinations remain supported.");
            Check(!(bool)Invoke(main, "IsKeyboardHotkeyMatch", true, false, false, false, false, "K", (uint)'J')!, "Unmatched keyboard keys pass through.");
            // A null payload is intentional: moving the pointer must not marshal it.
            Check((IntPtr)Invoke(main, "MouseHookCallback", 0, (IntPtr)0x0200, IntPtr.Zero)! == IntPtr.Zero,
                "Mouse movement takes the fast path without reading its payload.");
        }
        var config = new Config { ScreenshotHotkeyAlt = true, ScreenshotHotkeyMouseX1 = true };
        var settings = InputHookSettings.FromConfig(config);
        foreach (var property in typeof(InputHookSettings).GetProperties())
            Check(Equals(property.GetValue(settings), typeof(Config).GetProperty(property.Name)!.GetValue(config)), "Input settings are copied completely.");
        config.ScreenshotHotkeyAlt = false;
        config.EnableScreenshotHotkey = false;
        Check(settings.ScreenshotHotkeyAlt && settings.EnableScreenshotHotkey, "Published bindings don't change underneath a callback.");
        Check(!InputHookSettings.FromConfig(config).EnableScreenshotHotkey, "New bindings/scene enables take effect in the next snapshot.");

        string missing = Path.Combine(Path.GetTempPath(), "Orbit-empty-refresh-" + Guid.NewGuid().ToString("N"));
        config.CodexSessionLogDirectory = config.ClaudeSessionLogDirectory = missing;
        using var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
            Location = new Point(-30000, -30000), Size = new Size(1100, 800) };
        using var monitor = new SessionMonitorControl(config, () => { }, publishSelection: false);
        form.Controls.Add(monitor); form.Show(); Application.DoEvents();
        var timer = Field<System.Windows.Forms.Timer>(monitor, "_timer");
        timer.Stop();
        var scan = Field<Task?>(monitor, "_runningScan");
        var timeout = Stopwatch.StartNew();
        while (scan is { IsCompleted: false } && timeout.ElapsedMilliseconds < 5000) { Application.DoEvents(); Thread.Sleep(1); }
        Check(scan == null || scan.IsCompleted, "Empty test sources finish without accessing user sessions.");
        var grid = Field<DataGridView>(monitor, "_grid");
        var follow = Field<CheckBox>(monitor, "_followLatest");
        var sessions = Enumerable.Range(0, 80).Select(i => new SessionSnapshot
        {
            Provider = i % 2 == 0 ? AgentProvider.Codex : AgentProvider.ClaudeCode,
            FilePath = Path.Combine(missing, $"{i:D3}.jsonl"), SessionId = $"session-{i:D3}",
            ProjectDirectory = $"test-project-{i:D3}", Model = "test-model", TotalUsage = new(100, 20, 0, 10, 110),
            ContextUsed = 100, ContextCapacity = 1000, AutomaticCompactions = 0
        }).ToArray();
        void Render(IReadOnlyList<SessionSnapshot> data)
        { typeof(SessionMonitorControl).GetField("_sessions", Private)!.SetValue(monitor, data); Invoke(monitor, "UpdateGrid"); }
        Render(sessions);
        Check(grid.Rows.Count == 80, "Monitor renders a full two-provider session catalog.");
        follow.Checked = false;
        grid.CurrentCell = grid.Rows[35].Cells[2];
        grid.FirstDisplayedScrollingRowIndex = 30;
        var original = grid.Rows.Cast<DataGridViewRow>().ToArray();
        var notes = Field<TextBox>(monitor, "_notes");
        notes.SelectionStart = 3;
        int cellChanges = 0, rowChanges = 0, notesChanges = 0;
        grid.CellValueChanged += (_, _) => cellChanges++;
        grid.RowsAdded += (_, _) => rowChanges++;
        grid.RowsRemoved += (_, _) => rowChanges++;
        notes.TextChanged += (_, _) => notesChanges++;
        var elapsed = Stopwatch.StartNew();
        for (int i = 0; i < 100; i++) Render(sessions.Select(session => session with { }).ToArray());
        elapsed.Stop();
        Check(grid.Rows.Cast<DataGridViewRow>().SequenceEqual(original), "Unchanged refresh reuses every row.");
        Check(cellChanges == 0 && rowChanges == 0 && notesChanges == 0, $"Unchanged refresh produces no cell writes, row churn or notes reset (cells={cellChanges}, rows={rowChanges}, notes={notesChanges}).");
        Check(grid.CurrentRow == original[35] && grid.CurrentCell!.ColumnIndex == 2 && grid.FirstDisplayedScrollingRowIndex == 30,
            "Refresh preserves the pinned session, selected column and scroll position.");
        Check(notes.SelectionStart == 3, "Unchanged details preserve text selection.");
        sessions[35] = sessions[35] with { TotalUsage = new(100, 20, 0, 25, 125) };
        Render(sessions);
        Check(cellChanges == 1 && rowChanges == 0 && grid.Rows[35].Cells[3].Value?.ToString() == "125", "Changed tokens update only the affected cell.");
        Check(Field<Dictionary<string, Label>>(monitor, "_values")["total"].Text == "125", "Selected details receive new token counts.");
        var reordered = sessions.Reverse().ToArray(); Render(reordered);
        Check(grid.CurrentRow == original[35] && ((SessionSnapshot)grid.Rows[grid.FirstDisplayedScrollingRowIndex].Tag!).FilePath == sessions[30].FilePath,
            "Reordering keeps selection and the visible row anchor.");
        Check(grid.Rows.Cast<DataGridViewRow>().All(original.Contains), "Reordering reuses existing rows.");
        var newcomer = sessions[0] with { FilePath = Path.Combine(missing, "new.jsonl"), SessionId = "new-session" };
        Render(reordered.Where(s => s != sessions[0]).Append(newcomer).ToArray());
        Check(grid.Rows.Count == 80 && grid.Rows.Cast<DataGridViewRow>().Count(original.Contains) == 79, "Discovery adds/removes only the changed sessions.");
        grid.Sort(grid.Columns[1], System.ComponentModel.ListSortDirection.Ascending);
        Render(sessions);
        Check(grid.SortedColumn == grid.Columns[1] && grid.Rows[0].Cells[1].Value?.ToString() == "test-project-000", "Manual column sorting survives incremental refresh.");
        follow.Checked = true; Render(sessions);
        Check(((SessionSnapshot)grid.CurrentRow!.Tag!).FilePath == sessions[0].FilePath, "Follow latest still chooses the latest primary session.");
        int oldWidth = Field<Panel>(monitor, "_contextFill").Width;
        form.Width += 100;
        Check(Field<Panel>(monitor, "_contextFill").Width > oldWidth, "Context bar resizes even when the snapshot hasn't changed.");
        // Hold the reader until the page is hidden, making this race deterministic.
        var service = Field<SessionMonitorService>(monitor, "_service");
        var gate = Field<SemaphoreSlim>(service, "_scanGate");
        gate.Wait();
        Task? inFlight;
        try
        {
            Invoke(monitor, "BeginRefresh");
            inFlight = Field<Task?>(monitor, "_runningScan");
            form.Hide();
        }
        finally { gate.Release(); }
        Check(!timer.Enabled, "Hidden monitor stops polling.");
        int changesBeforeHiddenCompletion = rowChanges;
        timeout.Restart();
        while (inFlight is { IsCompleted: false } && timeout.ElapsedMilliseconds < 5000) { Application.DoEvents(); Thread.Sleep(1); }
        Check(inFlight is { IsCompleted: true } && rowChanges == changesBeforeHiddenCompletion && grid.Rows.Count == 80,
            "A scan that finishes while hidden does not repaint or rebuild the hidden grid.");
        form.Show();
        Check(grid.Rows.Count == 0 && timer.Enabled, "Showing the monitor applies pending data and resumes polling.");
        form.Hide();
        Console.WriteLine($"Refresh: 100 unchanged updates / 80 sessions in {elapsed.Elapsed.TotalMilliseconds:F1} ms; no row or cell rewrites.");
        return checks;
    }

    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Private)!.GetValue(owner)!;
    private static object? Invoke(object owner, string name, params object[] arguments) => owner.GetType().GetMethod(name, Private)!.Invoke(owner, arguments);
}
