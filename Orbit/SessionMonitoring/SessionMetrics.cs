namespace Orbit.SessionMonitoring;

public enum AgentProvider { Codex, ClaudeCode }
public enum ContextAlert { Unknown, Green, Yellow, Red }

public sealed record TokenUsage(long Input, long CachedInput, long CacheWriteInput, long Output, long Total)
{
    public static readonly TokenUsage Zero = new(0, 0, 0, 0, 0);
    public static TokenUsage operator +(TokenUsage a, TokenUsage b) => new(
        checked(a.Input + b.Input), checked(a.CachedInput + b.CachedInput), checked(a.CacheWriteInput + b.CacheWriteInput),
        checked(a.Output + b.Output), checked(a.Total + b.Total));
    public static TokenUsage operator -(TokenUsage a, TokenUsage b) => new(
        a.Input - b.Input, a.CachedInput - b.CachedInput, a.CacheWriteInput - b.CacheWriteInput,
        a.Output - b.Output, a.Total - b.Total);
    // Input is always normalized to include cache reads/writes. Reasoning is a subset of Output.
    public double? CacheHitRate => Input > 0 ? Math.Clamp(CachedInput / (double)Input, 0, 1) : null;
}

public sealed record SessionSnapshot
{
    public required AgentProvider Provider { get; init; }
    public required string FilePath { get; init; }
    public string SessionId { get; init; } = "";
    public string ProjectDirectory { get; init; } = "";
    public string Model { get; init; } = "";
    public DateTimeOffset? UpdatedAt { get; init; }
    public TokenUsage? TotalUsage { get; init; }
    public TokenUsage? LastUsage { get; init; }
    public bool LastUsageIsTurn { get; init; }
    public long? ContextUsed { get; init; }
    public long? ContextCapacity { get; init; }
    public bool CapacityIsOverride { get; init; }
    public bool ContextIsStale { get; init; }
    public double? OutputTokensPerSecond { get; init; }
    public string SpeedSource { get; init; } = "";
    public Guid LogGeneration { get; init; }
    public int CompletedTurns { get; init; }
    public int Compactions { get; init; }
    public int? AutomaticCompactions { get; init; }
    public int ParseErrors { get; init; }
    public bool IsSubagent { get; init; }
    public bool IsReadingHistory { get; init; }
    public string? ReadError { get; init; }

    public double? ContextRatio => !IsReadingHistory && ReadError == null && !ContextIsStale && ContextUsed.HasValue && ContextCapacity > 0
        ? ContextUsed.Value / (double)ContextCapacity.Value : null;

    public ContextAlert GetAlert(int warningPercent = 70, int criticalPercent = 90)
    {
        if (ContextRatio is not double ratio) return ContextAlert.Unknown;
        int warning = Math.Clamp(warningPercent, 1, 99);
        int critical = Math.Clamp(criticalPercent, warning + 1, 100);
        return ratio * 100 >= critical ? ContextAlert.Red : ratio * 100 >= warning ? ContextAlert.Yellow : ContextAlert.Green;
    }
}

public sealed record SessionMonitorOptions(string CodexDirectory, string ClaudeDirectory,
    int CodexCapacityOverride = 0, int ClaudeCapacityOverride = 0, int SessionLimitPerProvider = 40);

public sealed record SourceStatus(AgentProvider Provider, string Directory, bool Exists, string? Error);
public sealed record SessionScanResult(IReadOnlyList<SessionSnapshot> Sessions, IReadOnlyList<SourceStatus> Sources);
