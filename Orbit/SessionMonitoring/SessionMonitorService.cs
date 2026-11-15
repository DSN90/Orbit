using System.Text;

namespace Orbit.SessionMonitoring;

/// <summary>Incremental, shared-read JSONL ingestion. Does not launch or change either agent.</summary>
public sealed class SessionMonitorService : IDisposable
{
    private readonly Dictionary<string, LogCursor> _cursors = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _scanGate = new(1, 1);
    private List<(AgentProvider Provider, string Path)> _catalog = new();
    private IReadOnlyList<SourceStatus> _sources = Array.Empty<SourceStatus>();
    private SessionMonitorOptions? _lastOptions;
    private DateTime _nextDiscovery;
    private bool _disposed;

    public Task<SessionScanResult> ScanAsync(SessionMonitorOptions options, CancellationToken cancellationToken = default) =>
        Task.Run(async () =>
        {
            await _scanGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_lastOptions != options || DateTime.UtcNow >= _nextDiscovery)
                {
                    _lastOptions = options;
                    Discover(options, cancellationToken);
                    _nextDiscovery = DateTime.UtcNow.AddSeconds(10);
                }

                var snapshots = new List<SessionSnapshot>();
                int budget = 24 * 1024 * 1024;
                foreach (var entry in _catalog)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!_cursors.TryGetValue(entry.Path, out LogCursor? cursor))
                        _cursors[entry.Path] = cursor = new LogCursor(entry.Provider, entry.Path);
                    int capacity = entry.Provider == AgentProvider.Codex ? options.CodexCapacityOverride : options.ClaudeCapacityOverride;
                    try
                    {
                        int allowance = Math.Min(4 * 1024 * 1024, budget);
                        if (allowance > 0) budget -= cursor.ReadAvailable(allowance, cancellationToken);
                        snapshots.Add(cursor.Parser.Snapshot(capacity) with { IsReadingHistory = cursor.HasMore });
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                    {
                        snapshots.Add(cursor.Parser.Snapshot(capacity) with { ReadError = e.Message, IsReadingHistory = cursor.HasMore });
                    }
                }
                return new SessionScanResult(snapshots.OrderByDescending(item => item.UpdatedAt).ToList(), _sources);
            }
            finally { _scanGate.Release(); }
        }, cancellationToken);

    public void RequestDiscovery() => _nextDiscovery = DateTime.MinValue;

    private void Discover(SessionMonitorOptions options, CancellationToken token)
    {
        var catalog = new List<(AgentProvider Provider, string Path)>();
        var statuses = new List<SourceStatus>();
        foreach (var source in new[] { (AgentProvider.Codex, options.CodexDirectory), (AgentProvider.ClaudeCode, options.ClaudeDirectory) })
        {
            token.ThrowIfCancellationRequested();
            string path = Environment.ExpandEnvironmentVariables(source.Item2);
            if (!LocalPathPolicy.IsUnlinkedLocalPath(path))
            {
                statuses.Add(new(source.Item1, path, false, "仅支持普通本地目录，不读取网络路径或链接 / Use an ordinary local folder; network paths and links are not read"));
                continue;
            }
            if (!Directory.Exists(path))
            {
                statuses.Add(new(source.Item1, path, false, "目录不存在或无读取权限 / Missing or inaccessible directory"));
                continue;
            }
            try
            {
                var enumeration = new EnumerationOptions
                {
                    RecurseSubdirectories = true, IgnoreInaccessible = true,
                    AttributesToSkip = FileAttributes.ReparsePoint
                };
                var files = Directory.EnumerateFiles(path, "*.jsonl", enumeration)
                    .Where(file => !file.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                        .Any(part => part.Equals("subagents", StringComparison.OrdinalIgnoreCase)))
                    .Select(file => new FileInfo(file)).OrderByDescending(info => info.LastWriteTimeUtc)
                    .Take(Math.Clamp(options.SessionLimitPerProvider, 1, 100)).ToList();
                catalog.AddRange(files.Select(file => (source.Item1, file.FullName)));
                statuses.Add(new(source.Item1, path, true, files.Count == 0 ? "暂无 JSONL 会话日志 / No JSONL sessions" : null));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                statuses.Add(new(source.Item1, path, false, e.Message));
            }
        }
        _catalog = catalog;
        _sources = statuses;
        var active = catalog.Select(entry => entry.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (string old in _cursors.Keys.Where(key => !active.Contains(key)).ToList())
        {
            _cursors[old].Dispose();
            _cursors.Remove(old);
        }
    }

    public void Dispose()
    {
        // UI cancels and awaits a scan before disposing. Log cursors never keep files open.
        _disposed = true;
        foreach (LogCursor cursor in _cursors.Values) cursor.Dispose();
        _cursors.Clear();
    }

    private sealed class LogCursor : IDisposable
    {
        private const int MaxLineBytes = 8 * 1024 * 1024;
        private readonly AgentProvider _provider;
        private readonly string _path;
        private readonly MemoryStream _partial = new();
        private long _offset;
        private byte[] _prefix = Array.Empty<byte>();
        private bool _skippingLine;
        public SessionLogParser Parser { get; private set; }
        public bool HasMore { get; private set; } = true;

        public LogCursor(AgentProvider provider, string path)
        {
            _provider = provider; _path = path;
            Parser = new(provider, path);
        }

        public int ReadAvailable(int budget, CancellationToken token)
        {
            if (!LocalPathPolicy.IsUnlinkedLocalPath(_path)) throw new IOException("Session log is no longer an ordinary local file.");
            using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            byte[] prefix = new byte[Math.Min(stream.Length, 128)];
            stream.ReadExactly(prefix);
            bool replaced = _prefix.Length > 0 && (prefix.Length < _prefix.Length || !prefix.AsSpan(0, _prefix.Length).SequenceEqual(_prefix));
            if (stream.Length < _offset || replaced)
            {
                Parser = new(_provider, _path);
                _offset = 0;
                _partial.SetLength(0);
                _skippingLine = false;
            }
            _prefix = prefix;
            stream.Position = _offset;
            byte[] buffer = new byte[Math.Min(budget, 64 * 1024)];
            int consumed = 0;
            while (consumed < budget)
            {
                token.ThrowIfCancellationRequested();
                int count = stream.Read(buffer, 0, Math.Min(buffer.Length, budget - consumed));
                if (count == 0) break;
                for (int i = 0; i < count; i++)
                {
                    byte value = buffer[i];
                    if (value == (byte)'\n')
                    {
                        if (!_skippingLine && _partial.Length > 0)
                        {
                            string line = Encoding.UTF8.GetString(_partial.GetBuffer(), 0, (int)_partial.Length).TrimEnd('\r');
                            Parser.Consume(line.TrimStart('\uFEFF'));
                        }
                        _partial.SetLength(0);
                        _skippingLine = false;
                    }
                    else if (!_skippingLine)
                    {
                        if (_partial.Length >= MaxLineBytes)
                        {
                            Parser.RecordSkippedLine();
                            _partial.SetLength(0);
                            _skippingLine = true;
                        }
                        else _partial.WriteByte(value);
                    }
                }
                consumed += count;
                _offset += count;
            }
            HasMore = _offset < stream.Length;
            return consumed;
        }

        public void Dispose() => _partial.Dispose();
    }
}
