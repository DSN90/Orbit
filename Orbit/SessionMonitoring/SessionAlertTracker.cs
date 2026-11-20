namespace Orbit.SessionMonitoring;

internal enum NoticeKind { Turn, Compact, Warning, Critical }
internal sealed record SessionNotice(AgentProvider Provider, string Project, string SessionId, NoticeKind Kind, int Count);

// Only compare complete snapshots from the same reader generation. No replay after a
// restart, log replacement, failed read, threshold edit or period with the ball hidden.
internal sealed class SessionAlertTracker
{
    private sealed record State(Guid Generation, string Id, ContextAlert Level, long? Capacity, int Turns, int Compactions);
    private Dictionary<string, State> _previous = new(StringComparer.OrdinalIgnoreCase);
    private (int, int) _thresholds;
    public void Reset() => _previous.Clear();
    public List<SessionNotice> Observe(IEnumerable<SessionSnapshot> sessions, int warning, int critical)
    {
        if (_thresholds != (warning, critical)) { Reset(); _thresholds = (warning, critical); }
        var next = new Dictionary<string, State>(StringComparer.OrdinalIgnoreCase);
        var result = new List<SessionNotice>();
        foreach (var s in sessions.Where(s => !s.IsSubagent && !s.IsReadingHistory && s.ReadError == null))
        {
            var level = s.GetAlert(warning, critical);
            next[s.FilePath] = new(s.LogGeneration, s.SessionId, level, s.ContextCapacity, s.CompletedTurns, s.Compactions);
            if (!_previous.TryGetValue(s.FilePath, out var old) || old.Generation != s.LogGeneration || old.Id != s.SessionId || s.CompletedTurns < old.Turns || s.Compactions < old.Compactions) continue;
            string project = Path.GetFileName(s.ProjectDirectory.TrimEnd('/', (char)92));
            void Add(NoticeKind kind, int count) => result.Add(new(s.Provider, project, s.SessionId, kind, count));
            if (level >= ContextAlert.Yellow && level > old.Level && old.Capacity == s.ContextCapacity)
                Add(level == ContextAlert.Red ? NoticeKind.Critical : NoticeKind.Warning, 1);
            if (s.Compactions > old.Compactions) Add(NoticeKind.Compact, s.Compactions - old.Compactions);
            if (s.CompletedTurns > old.Turns) Add(NoticeKind.Turn, s.CompletedTurns - old.Turns);
        }
        _previous = next;
        return result;
    }
}
