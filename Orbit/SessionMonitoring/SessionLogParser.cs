using System.Globalization;
using System.Text.Json;

namespace Orbit.SessionMonitoring;

/// <summary>Consumes metadata and numeric usage only; never retains prompts or assistant text.</summary>
public sealed class SessionLogParser
{
    private readonly AgentProvider _provider;
    private readonly string _filePath;
    private readonly Dictionary<string, TokenUsage> _claudeMessages = new(StringComparer.Ordinal);
    private readonly HashSet<string> _turnMessages = new(StringComparer.Ordinal);
    private readonly Guid _generation = Guid.NewGuid();
    private readonly HashSet<string> _completed = new(StringComparer.Ordinal);
    private readonly HashSet<string> _compactIds = new(StringComparer.Ordinal);
    private string _sessionId = "", _project = "", _model = "";
    private TokenUsage? _total, _last;
    private TokenUsage _claudeTotal = TokenUsage.Zero;
    private long? _capacity, _context;
    private bool _isTurn, _contextStale, _isSubagent;
    private DateTimeOffset? _updated, _turnStart;
    private double? _speed;
    private string _speedSource = "";
    private long _turnStartOutput;
    private int _compactions, _autoCompactions, _unknownCompactions, _parseErrors;
    private readonly int _trackingLimit;
    private bool _limitReached;

    public SessionLogParser(AgentProvider provider, string filePath, int trackingLimit = 100_000)
    {
        _provider = provider;
        _filePath = filePath;
        _trackingLimit = Math.Clamp(trackingLimit, 1, 100_000);
    }

    public void Consume(string line)
    {
        if (_limitReached || string.IsNullOrWhiteSpace(line)) return;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = 256 });
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) { _parseErrors++; return; }
            string type = Text(root, "type");
            JsonElement payload = Object(root, "payload");
            DateTimeOffset? timestamp = Timestamp(root);
            if (_provider == AgentProvider.Codex) ConsumeCodex(root, payload, type, timestamp);
            else ConsumeClaude(root, type, timestamp);
        }
        catch (JsonException) { _parseErrors++; }
        catch (OverflowException) { _parseErrors++; }
    }

    public void RecordSkippedLine() => _parseErrors++;

    public SessionSnapshot Snapshot(int capacityOverride = 0) => new()
    {
        Provider = _provider, FilePath = _filePath,
        SessionId = _sessionId.Length > 0 ? _sessionId : Path.GetFileNameWithoutExtension(_filePath),
        ProjectDirectory = _project, Model = _model, UpdatedAt = _updated,
        TotalUsage = _total, LastUsage = _last, LastUsageIsTurn = _isTurn,
        ContextUsed = _context, ContextCapacity = _capacity ?? (capacityOverride > 0 ? capacityOverride : null),
        CapacityIsOverride = !_capacity.HasValue && capacityOverride > 0,
        ContextIsStale = _contextStale, OutputTokensPerSecond = _speed, SpeedSource = _speedSource,
        CompletedTurns = _completed.Count, LogGeneration = _generation,
        Compactions = _compactions, AutomaticCompactions = _unknownCompactions == 0 ? _autoCompactions : null,
        ParseErrors = _parseErrors, IsSubagent = _isSubagent,
        ReadError = _limitReached ? "日志去重记录达到安全上限，用量不完整 / Tracking limit reached; usage is incomplete" : null
    };

    private void ConsumeCodex(JsonElement root, JsonElement payload, string type, DateTimeOffset? timestamp)
    {
        if (type == "session_meta")
        {
            _sessionId = FirstText(payload, "id", "session_id");
            _project = Text(payload, "cwd");
            ReadCapacity(payload);
            string source = Text(payload, "source");
            JsonElement threadSource = Object(payload, "thread_source");
            _isSubagent = source.Contains("subagent", StringComparison.OrdinalIgnoreCase) ||
                threadSource.ValueKind == JsonValueKind.Object && threadSource.TryGetProperty("subagent", out _);
        }
        if (type == "turn_context")
        {
            _model = Text(payload, "model");
            if (Text(payload, "cwd").Length > 0) _project = Text(payload, "cwd");
        }

        string eventType = type == "event_msg" ? Text(payload, "type") : type;
        if (eventType is "task_started" or "turn_started")
        {
            _turnStart = timestamp;
            _turnStartOutput = _total?.Output ?? 0;
            _speed = null;
            _speedSource = "";
        }
        if (eventType == "token_count")
        {
            JsonElement info = Object(payload, "info");
            if (info.ValueKind != JsonValueKind.Object) return; // rate-limit-only events have no usage.
            TokenUsage? total = ReadUsage(Object(info, "total_token_usage"));
            TokenUsage? last = ReadUsage(Object(info, "last_token_usage"));
            if (total != null) _total = total;
            if (last != null)
            {
                // A new-format token_usage_record carries whole-turn totals; keep it when this
                // duplicate legacy event describes the same cumulative usage.
                if (!_isTurn || total?.Total != _lastRecordTotal) { _last = last; _isTurn = false; }
                _context = last.Total;
                _contextStale = false;
            }
            ReadCapacity(info);
            _updated = timestamp ?? _updated;
        }
        if (type == "token_usage_record")
        {
            TokenUsage? total = ReadUsage(Object(payload, "thread_token_usage"));
            TokenUsage? turn = ReadUsage(Object(payload, "turn_token_usage"));
            TokenUsage? request = ReadUsage(Object(payload, "usage"));
            if (total != null) { _total = total; _lastRecordTotal = total.Total; }
            _last = turn ?? request ?? _last;
            _isTurn = turn != null;
            if (request != null) { _context = request.Total; _contextStale = false; }
            _updated = timestamp ?? _updated;
            if (_sessionId.Length == 0) _sessionId = Text(payload, "session_id");
            ReadCapacity(payload);
            ReadMeasuredSpeed(payload, request);
        }
        if (eventType is "task_complete" or "task_completed" or "turn_completed")
        {
            string id = FirstText(payload, "turn_id", "id");
            Complete(id.Length > 0 ? id : (_turnStart ?? timestamp)?.ToString("O") ?? "");
            if (_turnStart.HasValue && timestamp.HasValue && _total != null && _speed == null)
            {
                double seconds = (timestamp.Value - _turnStart.Value).TotalSeconds;
                long output = _total.Output - _turnStartOutput;
                if (seconds > 0 && output > 0)
                {
                    _speed = output / seconds;
                    _speedSource = "turn_average";
                }
            }
        }
        if (eventType == "compacted") RecordCompaction(root, payload, timestamp);
    }

    private long? _lastRecordTotal;
    private string _lastClaudeAssistant = "";

    private void ConsumeClaude(JsonElement root, string type, DateTimeOffset? timestamp)
    {
        string sessionId = Text(root, "sessionId");
        if (sessionId.Length > 0) _sessionId = sessionId;
        if (Text(root, "cwd").Length > 0) _project = Text(root, "cwd");
        _isSubagent |= Bool(root, "isSidechain") == true;
        ReadCapacity(root);

        if (type == "system" && Text(root, "subtype") == "compact_boundary")
            RecordCompaction(root, Object(root, "compactMetadata"), timestamp);

        if (type == "system" && Text(root, "subtype") == "turn_duration") Complete(_lastClaudeAssistant);

        JsonElement message = Object(root, "message");
        if (type == "user" && Bool(root, "isCompactSummary") != true && !IsToolResult(message))
        {
            _lastClaudeAssistant = "";
            _turnMessages.Clear();
            _turnStart = timestamp;
            _speed = null;
            _speedSource = "";
        }
        if (type != "assistant") return;
        _lastClaudeAssistant = FirstText(message, "id");
        if (Text(message, "stop_reason") == "end_turn") Complete(_lastClaudeAssistant);
        JsonElement usage = Object(message, "usage");
        TokenUsage? current = ReadUsage(usage, claude: true);
        if (current == null) return;

        string id = FirstText(message, "id");
        if (id.Length == 0) id = FirstText(root, "requestId", "uuid");
        if (id.Length == 0) { _parseErrors++; return; } // No trustworthy ID: do not inflate totals.
        if (!_claudeMessages.ContainsKey(id) && _claudeMessages.Count >= _trackingLimit) { _limitReached = true; return; }
        TokenUsage previous = _claudeMessages.GetValueOrDefault(id) ?? TokenUsage.Zero;
        if (!_claudeMessages.ContainsKey(id)) { _speed = null; _speedSource = ""; }
        TokenUsage merged = new(Math.Max(previous.Input, current.Input), Math.Max(previous.CachedInput, current.CachedInput),
            Math.Max(previous.CacheWriteInput, current.CacheWriteInput), Math.Max(previous.Output, current.Output), Math.Max(previous.Total, current.Total));
        _claudeTotal += merged - previous;
        _claudeMessages[id] = merged;
        _total = _claudeTotal;
        _turnMessages.Add(id);
        _last = _turnMessages.Select(key => _claudeMessages[key]).Aggregate(TokenUsage.Zero, (a, b) => a + b);
        _isTurn = _turnStart.HasValue;
        _context = current.Total;
        _contextStale = false;
        _model = Text(message, "model");
        _updated = timestamp ?? _updated;
        ReadCapacity(usage);
        ReadMeasuredSpeed(root, current);
    }

    private void Complete(string id)
    {
        if (id.Length == 0 || _completed.Contains(id)) return;
        if (_completed.Count >= _trackingLimit) { _limitReached = true; return; }
        _completed.Add(id);
    }

    private static bool IsToolResult(JsonElement message)
    {
        JsonElement content = Object(message, "content");
        return content.ValueKind == JsonValueKind.Array && content.EnumerateArray().Any(item => Text(item, "type") == "tool_result");
    }

    private void ReadMeasuredSpeed(JsonElement element, TokenUsage? usage)
    {
        long? milliseconds = Number(element, "generation_duration_ms");
        if (milliseconds > 0 && usage?.Output > 0)
        {
            _speed = usage.Output / (milliseconds.Value / 1000d);
            _speedSource = "generation_duration";
        }
    }

    private void ReadCapacity(JsonElement element)
    {
        long? capacity = Number(element, "model_context_window") ?? Number(element, "context_window_size");
        JsonElement context = Object(element, "context_window");
        capacity ??= Number(context, "context_window_size") ?? (context.ValueKind == JsonValueKind.Number && context.TryGetInt64(out long value) ? value : null);
        if (capacity > 0) _capacity = capacity;
    }

    private void RecordCompaction(JsonElement root, JsonElement metadata, DateTimeOffset? timestamp)
    {
        string id = FirstText(root, "uuid", "id");
        if (id.Length == 0) id = timestamp?.ToString("O") ?? "line-" + _compactions;
        if (!_compactIds.Contains(id) && _compactIds.Count >= _trackingLimit) { _limitReached = true; return; }
        if (!_compactIds.Add(id)) return;
        _compactions++;
        string trigger = FirstText(metadata, "trigger", "reason", "mode");
        bool? automatic = Bool(metadata, "automatic");
        if (automatic == true || trigger.Equals("auto", StringComparison.OrdinalIgnoreCase) || trigger.Equals("automatic", StringComparison.OrdinalIgnoreCase)) _autoCompactions++;
        else if (automatic != false && !trigger.Equals("manual", StringComparison.OrdinalIgnoreCase)) _unknownCompactions++;
        _contextStale = true;
        _context = null;
        _updated = timestamp ?? _updated;
    }

    private static TokenUsage? ReadUsage(JsonElement usage, bool claude = false)
    {
        long? input = Number(usage, "input_tokens");
        long? output = Number(usage, "output_tokens");
        if (!input.HasValue || !output.HasValue) return null;
        long cached = Math.Max(0, Number(usage, claude ? "cache_read_input_tokens" : "cached_input_tokens") ?? 0);
        long write = Math.Max(0, Number(usage, claude ? "cache_creation_input_tokens" : "cache_write_input_tokens") ?? 0);
        long normalizedInput = checked(Math.Max(0, input.Value) + (claude ? checked(cached + write) : 0));
        long normalizedOutput = Math.Max(0, output.Value);
        long total = claude ? checked(normalizedInput + normalizedOutput) : Number(usage, "total_tokens") ?? checked(normalizedInput + normalizedOutput);
        return new TokenUsage(normalizedInput, cached, write, normalizedOutput, Math.Max(0, total));
    }

    private static JsonElement Object(JsonElement parent, string name) => parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out JsonElement value) ? value : default;
    private static string Text(JsonElement parent, string name) => Object(parent, name) is var value && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
    private static string FirstText(JsonElement parent, params string[] names) => names.Select(name => Text(parent, name)).FirstOrDefault(value => value.Length > 0) ?? "";
    private static long? Number(JsonElement parent, string name) => Object(parent, name) is var value && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long number) ? number : null;
    private static bool? Bool(JsonElement parent, string name) => Object(parent, name).ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => null };
    private static DateTimeOffset? Timestamp(JsonElement root) => DateTimeOffset.TryParse(Text(root, "timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time) ? time : null;
}
