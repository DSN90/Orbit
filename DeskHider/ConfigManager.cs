using System.Text.Json;

namespace DeskHider;

/// <summary>
/// 配置管理器
/// </summary>
public static class ConfigManager
{
    // Retain the original storage location so the rebrand preserves user settings.
    private static readonly string ConfigFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DeskHider",
        "config.json"
    );

    public static string FilePath => ConfigFilePath;

    /// <summary>
    /// 加载配置
    /// </summary>
    public static Config Load()
    {
        try
        {
            if (File.Exists(ConfigFilePath))
            {
                string json = File.ReadAllText(ConfigFilePath);
                return JsonSerializer.Deserialize<Config>(json) ?? new Config();
            }
        }
        catch
        {
            try
            {
                string backup = ConfigFilePath + ".lastgood";
                if (File.Exists(backup))
                {
                    return JsonSerializer.Deserialize<Config>(File.ReadAllText(backup)) ?? new Config();
                }
            }
            catch { }
        }
        return new Config();
    }

    /// <summary>
    /// 保存配置
    /// </summary>
    public static bool Save(Config config)
    {
        try
        {
            string directory = Path.GetDirectoryName(ConfigFilePath)!;
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            string json = JsonSerializer.Serialize(config, options);
            string temp = ConfigFilePath + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(ConfigFilePath)) File.Copy(ConfigFilePath, ConfigFilePath + ".lastgood", true);
            File.Move(temp, ConfigFilePath, true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool Export(string destination)
    {
        try
        {
            if (!File.Exists(ConfigFilePath)) Save(new Config());
            File.Copy(ConfigFilePath, destination, true);
            return true;
        }
        catch { return false; }
    }

    public static Config? Import(string source)
    {
        try
        {
            string json = File.ReadAllText(source);
            Config? config = JsonSerializer.Deserialize<Config>(json);
            if (config is null) return null;
            Backup();
            return Save(config) ? config : null;
        }
        catch { return null; }
    }

    public static string? Backup()
    {
        try
        {
            if (!File.Exists(ConfigFilePath)) return null;
            string backup = ConfigFilePath + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
            File.Copy(ConfigFilePath, backup, true);
            return backup;
        }
        catch { return null; }
    }

    /// <summary>
    /// 设置开机自启
    /// </summary>
    public static bool SetAutoStart(bool enable)
    {
        try
        {
            string appPath = Application.ExecutablePath;
            string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            string shortcutPath = Path.Combine(startupFolder, "Orbit.lnk");
            string legacyShortcutPath = Path.Combine(startupFolder, "DeskHider.lnk");

            if (enable)
            {
                // 创建快捷方式
                CreateShortcut(shortcutPath, appPath);
                if (File.Exists(legacyShortcutPath)) File.Delete(legacyShortcutPath);
            }
            else
            {
                // 删除快捷方式
                if (File.Exists(shortcutPath))
                {
                    File.Delete(shortcutPath);
                }
                if (File.Exists(legacyShortcutPath)) File.Delete(legacyShortcutPath);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void CreateShortcut(string shortcutPath, string targetPath)
    {
        // 使用IWshRuntimeLibrary需要COM引用，这里用简单的方法
        // 创建VBS脚本来创建快捷方式
        string escapedShortcutPath = shortcutPath.Replace("\"", "\"\"");
        string escapedTargetPath = targetPath.Replace("\"", "\"\"");
        string escapedWorkingDirectory = (Path.GetDirectoryName(targetPath) ?? string.Empty).Replace("\"", "\"\"");
        string vbsScript = $@"
Set oWS = WScript.CreateObject(""WScript.Shell"")
sLinkFile = ""{escapedShortcutPath}""
Set oLink = oWS.CreateShortcut(sLinkFile)
oLink.TargetPath = ""{escapedTargetPath}""
oLink.WorkingDirectory = ""{escapedWorkingDirectory}""
oLink.Description = ""Orbit - Desktop tools and session monitor""
oLink.IconLocation = ""{escapedTargetPath},0""
oLink.Save
";
        string tempVbs = Path.GetTempFileName() + ".vbs";
        try
        {
            File.WriteAllText(tempVbs, vbsScript);

            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "cscript.exe",
                Arguments = $"//nologo \"{tempVbs}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });
            process?.WaitForExit();

            if (process is null || process.ExitCode != 0)
            {
                throw new InvalidOperationException("无法创建开机启动快捷方式。");
            }
        }
        finally
        {
            try { File.Delete(tempVbs); } catch { }
        }
    }
}
