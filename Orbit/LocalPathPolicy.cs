namespace Orbit;

/// <summary>Reject network locations and link redirection before probing a configured path.</summary>
public static class LocalPathPolicy
{
    public static bool IsLocalPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal)) return false;
        try
        {
            if (!Path.IsPathFullyQualified(path)) return false;
            string full = Path.GetFullPath(path);
            string root = Path.GetPathRoot(full)!;
            if (new DriveInfo(root).DriveType == DriveType.Network) return false;
            return true;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException) { return false; }
    }

    public static bool IsUnlinkedLocalPath(string? path)
    {
        if (!IsLocalPath(path)) return false;
        try
        {
            for (string? current = Path.GetFullPath(path!); current != null; current = Path.GetDirectoryName(current))
            {
                try { if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) return false; }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
            return true;
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { return false; }
    }
}
