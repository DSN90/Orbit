using System.Reflection;
using Orbit;

internal static class LayoutChecks
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static int Run()
    {
        int checks = 0;
        foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
        {
            using var form = new MainForm(initializeServices: false);
            form.ShowInTaskbar = false;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-30000, -30000);
            var title = Field<Label>(form, "lblTitle");
            var language = Field<ComboBox>(form, "cmbLanguage");
            var config = Field<Config>(form, "_config");
            var header = Field<TableLayoutPanel>(form, "_headerPanel");
            var logo = title.Parent!.Controls.OfType<PictureBox>().Single();
            form.Show();
            if (scale != 1) form.Scale(new SizeF(scale, scale));
            Application.DoEvents();

            void ValidateHeader()
            {
                if (!header.DisplayRectangle.Contains(logo.Parent!.Bounds) ||
                    !logo.Parent.ClientRectangle.Contains(logo.Bounds) ||
                    !logo.Parent.ClientRectangle.Contains(title.Bounds))
                    throw new InvalidOperationException($"Brand content extends beyond the header at layout scale {scale}.");
            }

            foreach (int width in new[] { form.MinimumSize.Width, (int)(1180 * scale), (int)(1600 * scale) })
            {
                form.Width = width;
                form.PerformLayout();
                Application.DoEvents();
                ValidateHeader();
                int initialTop = logo.Top + logo.Parent!.Top;
                int initialHeaderHeight = header.Height;
                for (int i = 0; i < 40; i++)
                {
                    config.Language = language.Text = i % 2 == 0 ? "English" : "中文";
                    Invoke(form, "ApplyLanguage");
                    Application.DoEvents();
                    ValidateHeader();
                    if (logo.Top + logo.Parent.Top != initialTop || header.Height != initialHeaderHeight)
                        throw new InvalidOperationException($"Brand moved after language change {i + 1}, width {width}, layout scale {scale}.");
                }
                checks++;
            }

            // Also exercise translated page rebuilding, using empty test sources rather
            // than the user's sessions. The UI-only form has no immediate-save handlers.
            config.CodexSessionLogDirectory = config.ClaudeSessionLogDirectory =
                Path.Combine(Path.GetTempPath(), "Orbit-empty-layout-source-" + Guid.NewGuid().ToString("N"));
            Invoke(form, "InitializeFeatureCenter");
            int topBeforeRebuild = logo.Top + logo.Parent!.Top;
            for (int i = 0; i < 4; i++)
            {
                config.Language = language.Text = i % 2 == 0 ? "English" : "中文";
                Invoke(form, "ApplyLanguage");
                Application.DoEvents();
                ValidateHeader();
                if (logo.Top + logo.Parent.Top != topBeforeRebuild)
                    throw new InvalidOperationException("Rebuilding translated pages moved the header brand.");
                var center = Field<FeatureCenterControl>(form, "_featureCenter");
                if (center.Top < header.Bottom)
                    throw new InvalidOperationException("Feature pages overlap the header.");
            }
            checks++;
        }
        return checks;
    }

    private static T Field<T>(MainForm form, string name) => (T)typeof(MainForm).GetField(name, Private)!.GetValue(form)!;
    private static void Invoke(MainForm form, string name) => typeof(MainForm).GetMethod(name, Private)!.Invoke(form, null);
}
