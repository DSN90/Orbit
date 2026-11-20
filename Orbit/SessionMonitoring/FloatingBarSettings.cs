using System.Globalization;

namespace Orbit.SessionMonitoring;

public enum FloatingSessionMode { Selected, Foreground, Pinned }
public enum FloatingMetric { TotalTokens, Context, LatestTokens, CacheHit, OutputSpeed, AutoCompactions, AllCompactions, Model, Project, ContextTokens }

public sealed class FloatingBarSettings
{
    public List<FloatingMetric> Fields { get; set; } = new()
    {
        FloatingMetric.TotalTokens, FloatingMetric.Context, FloatingMetric.CacheHit,
        FloatingMetric.OutputSpeed, FloatingMetric.AutoCompactions
    };
    public FloatingSessionMode FollowMode { get; set; } = FloatingSessionMode.Selected;
    public string PinnedSessionPath { get; set; } = "";
    public int? Left { get; set; }
    public int? Top { get; set; }
    public int FontSize { get; set; } = 10;
    public int OpacityPercent { get; set; } = 95;
    public bool TopMost { get; set; } = true;
    public bool LightTheme { get; set; }
    public bool SessionAlerts { get; set; } = true;
    public bool ShowOnStartup { get; set; }
    private int _diameter = 88;
    public int Diameter
    {
        get => _diameter;
        set => _diameter = Math.Clamp(value, 72, 112);
    }
    private int _rotationIntervalSeconds = 5;
    public int RotationIntervalSeconds
    {
        get => _rotationIntervalSeconds;
        set => _rotationIntervalSeconds = Math.Clamp(value, 1, 30);
    }

    public IReadOnlyList<FloatingMetric> VisibleFields => (Fields ?? new()).Where(Enum.IsDefined).Distinct().ToArray();
}

/// <summary>Rotation uses elapsed monotonic time, independently of log refreshes.</summary>
public sealed class FloatingMetricRotation
{
    private FloatingMetric[] _fields = Array.Empty<FloatingMetric>();
    private TimeSpan _lastChange;
    private int _seconds = 5;
    public int Index { get; private set; }
    public FloatingMetric? Current => _fields.Length == 0 ? null : _fields[Index];
    public void Configure(IReadOnlyList<FloatingMetric> fields, int seconds, TimeSpan now)
    {
        seconds = Math.Clamp(seconds, 1, 30);
        if (_fields.SequenceEqual(fields) && _seconds == seconds) return;
        _fields = fields.ToArray(); _seconds = seconds; Index = 0; _lastChange = now;
    }
    public bool Advance(TimeSpan now, bool paused)
    {
        if (paused || _fields.Length < 2) { _lastChange = now; return false; }
        if ((now - _lastChange).TotalSeconds < _seconds) return false;
        Index = (Index + 1) % _fields.Length; _lastChange = now;
        return true;
    }
}

public static class SessionSelectionState
{
    public static string CurrentFilePath { get; set; } = "";
}

public sealed record ForegroundSessionMatch(SessionSnapshot? Session, string Reason);

/// <summary>Never treats the most recently active log as proof of a foreground-window match.</summary>
public static class ForegroundSessionMatcher
{
    public static ForegroundSessionMatch Match(IReadOnlyList<SessionSnapshot> sessions, string processName, string title)
    {
        var candidates = sessions.Where(s => !s.IsSubagent).ToArray();
        var byId = candidates.Where(s => s.SessionId.Length >= 8 && title.Contains(s.SessionId, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (byId.Length == 1) return new(byId[0], "id");
        bool codex = processName.Contains("codex", StringComparison.OrdinalIgnoreCase) ||
            processName.Equals("ChatGPT", StringComparison.OrdinalIgnoreCase) || title.Contains("codex", StringComparison.OrdinalIgnoreCase);
        bool claude = processName.Equals("claude", StringComparison.OrdinalIgnoreCase) || title.Contains("claude", StringComparison.OrdinalIgnoreCase);
        if (codex == claude) return new(null, "unsupported");
        AgentProvider provider = codex ? AgentProvider.Codex : AgentProvider.ClaudeCode;
        candidates = candidates.Where(s => s.Provider == provider).ToArray();
        var byProject = candidates.Where(s => s.ProjectDirectory.Length > 0 &&
            (ContainsWholeName(title, s.ProjectDirectory) ||
             ContainsWholeName(title, Path.GetFileName(s.ProjectDirectory.TrimEnd('/', '\\'))))).ToArray();
        if (byProject.Length == 1) return new(byProject[0], "project");
        // Generic app titles and multiple chats in the same project are deliberately ambiguous.
        return new(null, candidates.Length == 0 ? "missing" : "ambiguous");
    }

    private static bool ContainsWholeName(string title, string project)
    {
        if (project.Length < 3) return false;
        int from = 0;
        while (from < title.Length)
        {
            int index = title.IndexOf(project, from, StringComparison.OrdinalIgnoreCase);
            if (index < 0) return false;
            int end = index + project.Length;
            if ((index == 0 || !char.IsLetterOrDigit(title[index - 1])) &&
                (end == title.Length || !char.IsLetterOrDigit(title[end]))) return true;
            from = end;
        }
        return false;
    }
}

public static class FloatingMetricText
{
    public static string Title(FloatingMetric field, bool english) => field switch
    {
        FloatingMetric.TotalTokens => english ? "Total" : "累计",
        FloatingMetric.Context => english ? "Context" : "上下文",
        FloatingMetric.LatestTokens => english ? "Latest" : "最近用量",
        FloatingMetric.CacheHit => english ? "Cache" : "缓存命中",
        FloatingMetric.OutputSpeed => english ? "Speed" : "速度",
        FloatingMetric.AutoCompactions => english ? "Auto compact" : "自动压缩",
        FloatingMetric.AllCompactions => english ? "All compacts" : "压缩总数",
        FloatingMetric.Model => english ? "Model" : "模型",
        FloatingMetric.ContextTokens => english ? "Used / capacity" : "用量/容量",
        _ => english ? "Project" : "项目"
    };

    public static string Value(FloatingMetric field, SessionSnapshot? s, bool english)
    {
        if (s == null) return "—";
        bool incomplete = s.IsReadingHistory || s.ReadError != null;
        string value = field switch
        {
            FloatingMetric.TotalTokens => Number(s.TotalUsage?.Total),
            FloatingMetric.Context => s.ContextRatio is double ratio ? ratio.ToString("P1", CultureInfo.InvariantCulture) + (s.CapacityIsOverride ? "*" : "") : "—",
            FloatingMetric.LatestTokens => Number(s.LastUsage?.Total) + (s.LastUsage == null ? "" : s.LastUsageIsTurn ? english ? "/turn" : "/轮" : english ? "/req" : "/请求"),
            FloatingMetric.CacheHit => s.LastUsage?.CacheHitRate is double hit ? hit.ToString("P1", CultureInfo.InvariantCulture) : "—",
            FloatingMetric.OutputSpeed => s.OutputTokensPerSecond is double speed ? (s.SpeedSource == "turn_average" ? "≈" : "") + speed.ToString("F1", CultureInfo.InvariantCulture) + "/s" : "—",
            FloatingMetric.AutoCompactions => s.AutomaticCompactions?.ToString(CultureInfo.InvariantCulture) ?? "?",
            FloatingMetric.AllCompactions => s.Compactions.ToString(CultureInfo.InvariantCulture),
            FloatingMetric.Model => s.Model.Length > 0 ? s.Model : "—",
            FloatingMetric.ContextTokens => !s.ContextIsStale && !incomplete && s.ContextUsed.HasValue ? Number(s.ContextUsed) + "/" + Number(s.ContextCapacity) + (s.CapacityIsOverride ? "*" : "") : "—",
            _ => s.ProjectDirectory.Length > 0 ? s.ProjectDirectory : "—"
        };
        return incomplete && field is not (FloatingMetric.Context or FloatingMetric.ContextTokens or FloatingMetric.Model or FloatingMetric.Project) ? value + "…" : value;
    }

    public static string Number(long? number) => number switch
    {
        null => "—", >= 1_000_000_000 => (number.Value / 1_000_000_000d).ToString("0.##", CultureInfo.InvariantCulture) + "B",
        >= 1_000_000 => (number.Value / 1_000_000d).ToString("0.##", CultureInfo.InvariantCulture) + "M",
        >= 1000 => (number.Value / 1000d).ToString("0.##", CultureInfo.InvariantCulture) + "k",
        _ => number.Value.ToString(CultureInfo.InvariantCulture)
    };
}
