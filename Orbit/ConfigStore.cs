using System.Text.Json;

namespace Orbit;

/// <summary>Bounded typed JSON with validated recovery and same-directory atomic writes.</summary>
public sealed class ConfigStore(string directory)
{
    public const int MaximumBytes = 1024 * 1024;
    private readonly object _sync = new();
    public string FilePath { get; } = Path.Combine(directory, "config.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true, MaxDepth = 32 };

    public static Config Read(string path)
    {
        if (!LocalPathPolicy.IsUnlinkedLocalPath(path)) throw new IOException("Configuration must be an ordinary local file.");
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > MaximumBytes) throw new InvalidDataException("Configuration is too large.");
        byte[] bytes = new byte[(int)file.Length];
        file.ReadExactly(bytes);
        ReadOnlySpan<byte> json = bytes;
        if (json.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) json = json[3..];
        var config = JsonSerializer.Deserialize<Config>(json, JsonOptions) ?? throw new InvalidDataException("Configuration is empty.");
        config.Normalize();
        return config;
    }

    public Config Load()
    {
        lock (_sync)
        {
            try { return Read(FilePath); } catch { }
            try { return Read(FilePath + ".lastgood"); } catch { }
            return new Config();
        }
    }

    public bool Save(Config config)
    {
        lock (_sync)
        {
            string temp = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                if (!LocalPathPolicy.IsUnlinkedLocalPath(FilePath) || !LocalPathPolicy.IsUnlinkedLocalPath(FilePath + ".lastgood")) return false;
                config.Normalize();
                byte[] json = JsonSerializer.SerializeToUtf8Bytes(config, JsonOptions);
                if (json.Length > MaximumBytes) return false;
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { file.Write(json); file.Flush(flushToDisk: true); }
                try { _ = Read(FilePath); File.Copy(FilePath, FilePath + ".lastgood", overwrite: true); }
                catch { /* A damaged primary must not overwrite the valid recovery copy. */ }
                File.Move(temp, FilePath, overwrite: true);
                return true;
            }
            catch { return false; }
            finally { try { if (File.Exists(temp)) File.Delete(temp); } catch { } }
        }
    }
}
