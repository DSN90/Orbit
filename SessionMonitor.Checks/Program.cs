using System.Text.Json;
using Orbit;
using Orbit.SessionMonitoring;

int checks = 0;
void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException(description);
    checks++;
}

var codex = new SessionLogParser(AgentProvider.Codex, "codex.jsonl");
codex.Consume("""{"type":"session_meta","payload":{"id":"codex-session","cwd":"E:/project"}}""");
codex.Consume("""{"type":"turn_context","payload":{"model":"example-model"}}""");
string legacy = """{"timestamp":"2026-11-13T01:00:10Z","type":"event_msg","payload":{"type":"token_count","info":{"total_token_usage":{"input_tokens":900,"cached_input_tokens":600,"output_tokens":100,"reasoning_output_tokens":20,"total_tokens":1000},"last_token_usage":{"input_tokens":900,"cached_input_tokens":600,"output_tokens":100,"reasoning_output_tokens":20,"total_tokens":1000},"model_context_window":2000}}}""";
codex.Consume(legacy);
codex.Consume(legacy);
Check(codex.Snapshot().TotalUsage?.Total == 1000, "Codex repeated cumulative events must not double-count.");
Check(codex.Snapshot().TotalUsage?.Output == 100, "Reasoning is a subset of output; it must not be counted twice.");
Check(codex.Snapshot().ContextUsed == 1000 && codex.Snapshot().ContextCapacity == 2000, "Codex context comes from request usage, not cumulative total.");
Check(codex.Snapshot().GetAlert() == ContextAlert.Green, "Green context threshold.");
Check((codex.Snapshot() with { IsReadingHistory = true }).GetAlert() == ContextAlert.Unknown, "Incomplete history must not show a reassuring context color.");
Check((codex.Snapshot() with { ReadError = "locked" }).GetAlert() == ContextAlert.Unknown, "An unreadable log must not show stale context alerts.");
Check(Math.Abs(codex.Snapshot().LastUsage!.CacheHitRate!.Value - 2d / 3) < .0001, "Codex cache hit denominator includes cache reads.");
codex.Consume("""{"timestamp":"2026-11-13T01:01:00Z","type":"event_msg","payload":{"type":"task_started"}}""");
string record = """{"timestamp":"2026-11-13T01:01:10Z","type":"token_usage_record","payload":{"session_id":"codex-session","usage":{"input_tokens":1500,"cached_input_tokens":1200,"output_tokens":100,"total_tokens":1600},"turn_token_usage":{"input_tokens":3500,"cached_input_tokens":2700,"output_tokens":300,"total_tokens":3800},"thread_token_usage":{"input_tokens":4500,"cached_input_tokens":3300,"output_tokens":400,"total_tokens":4900}}}""";
codex.Consume(record);
Check(codex.Snapshot().TotalUsage?.Total == 4900 && codex.Snapshot().LastUsage?.Total == 3800 && codex.Snapshot().LastUsageIsTurn, "New Codex records separate session, turn and request counts.");
Check(codex.Snapshot().ContextUsed == 1600 && codex.Snapshot().GetAlert() == ContextAlert.Yellow, "Context yellow uses latest request against capacity.");
codex.Consume("""{"timestamp":"2026-11-13T01:01:11Z","type":"event_msg","payload":{"type":"token_count","info":{"total_token_usage":{"input_tokens":4500,"cached_input_tokens":3300,"output_tokens":400,"total_tokens":4900},"last_token_usage":{"input_tokens":1500,"cached_input_tokens":1200,"output_tokens":100,"total_tokens":1600},"model_context_window":2000}}}""");
Check(codex.Snapshot().LastUsage?.Total == 3800 && codex.Snapshot().LastUsageIsTurn, "Mirrored legacy events must not replace whole-turn totals with one request.");
codex.Consume("""{"timestamp":"2026-11-13T01:01:15Z","type":"event_msg","payload":{"type":"task_complete"}}""");
Check(codex.Snapshot().OutputTokensPerSecond == 20 && codex.Snapshot().SpeedSource == "turn_average", "Turn-average output rate uses turn output delta and elapsed time and is labeled separately.");
codex.Consume("""{"timestamp":"2026-11-13T01:02:00Z","type":"compacted","payload":{}}""");
Check(codex.Snapshot().Compactions == 1 && codex.Snapshot().AutomaticCompactions == null, "An unclassified compaction is not silently classified as automatic.");
Check(codex.Snapshot().ContextUsed == null && codex.Snapshot().GetAlert() == ContextAlert.Unknown, "Compaction invalidates the old context reading.");
codex.Consume("""{"timestamp":"2026-11-13T01:03:00Z","type":"event_msg","payload":{"type":"token_count","info":{"last_token_usage":{"input_tokens":1800,"output_tokens":100,"total_tokens":1900}}}}""");
Check(codex.Snapshot().GetAlert() == ContextAlert.Red && !codex.Snapshot().ContextIsStale, "Fresh post-compaction usage restores red context alert.");
codex.Consume("""{"type":"event_msg","payload":{"type":"token_count","info":null}}""");
Check(codex.Snapshot().ContextUsed == 1900, "Rate-limit-only records must preserve usage.");
codex.Consume("{broken}");
Check(codex.Snapshot().ParseErrors == 1, "Malformed records are counted, not fatal.");

var claude = new SessionLogParser(AgentProvider.ClaudeCode, "claude.jsonl");
claude.Consume("""{"type":"user","sessionId":"claude-session","cwd":"E:/project","timestamp":"2026-11-13T01:00:00Z","message":{"content":"fixture"}}""");
string claude1 = """{"type":"assistant","timestamp":"2026-11-13T01:00:01Z","message":{"id":"message-1","model":"example-claude","usage":{"input_tokens":100,"cache_read_input_tokens":700,"cache_creation_input_tokens":200,"output_tokens":30}}}""";
claude.Consume(claude1);
claude.Consume(claude1);
Check(claude.Snapshot().TotalUsage?.Total == 1030, "Claude repeated message ID does not inflate totals.");
Check(claude.Snapshot().TotalUsage?.Input == 1000 && claude.Snapshot().LastUsage?.CacheHitRate == .7, "Claude cache creation + cache read + uncached input normalize correctly.");
claude.Consume("""{"type":"assistant","timestamp":"2026-11-13T01:00:02Z","message":{"id":"message-1","usage":{"input_tokens":100,"cache_read_input_tokens":700,"cache_creation_input_tokens":200,"output_tokens":80}}}""");
Check(claude.Snapshot().TotalUsage?.Total == 1080, "Claude streamed usage updates replace the previous message usage.");
claude.Consume("""{"type":"user","message":{"content":[{"type":"tool_result"}]}}""");
claude.Consume("""{"type":"assistant","message":{"id":"message-2","usage":{"input_tokens":100,"cache_read_input_tokens":800,"cache_creation_input_tokens":200,"output_tokens":90}}}""");
Check(claude.Snapshot().LastUsage?.Total == 2270 && claude.Snapshot().LastUsageIsTurn, "Tool results are not user-turn boundaries.");
Check(claude.Snapshot().ContextUsed == 1190 && claude.Snapshot().ContextCapacity == null && claude.Snapshot().GetAlert() == ContextAlert.Unknown, "Unknown Claude capacity is not guessed from model names.");
Check(claude.Snapshot(2000).CapacityIsOverride && claude.Snapshot(2000).ContextCapacity == 2000, "Manual capacity fallback is labeled.");
claude.Consume("""{"type":"system","subtype":"compact_boundary","uuid":"compact-a","compactMetadata":{"trigger":"auto"}}""");
claude.Consume("""{"type":"system","subtype":"compact_boundary","uuid":"compact-a","compactMetadata":{"trigger":"auto"}}""");
claude.Consume("""{"type":"system","subtype":"compact_boundary","uuid":"compact-b","compactMetadata":{"trigger":"manual"}}""");
Check(claude.Snapshot().Compactions == 2 && claude.Snapshot().AutomaticCompactions == 1, "Compactions are deduplicated and auto/manual are distinguished.");
claude.Consume("""{"type":"user","timestamp":"2026-11-13T01:01:00Z","message":{"content":"fixture next turn"}}""");
claude.Consume("""{"type":"assistant","generation_duration_ms":2000,"message":{"id":"message-3","usage":{"input_tokens":100,"output_tokens":50}}}""");
Check(claude.Snapshot().LastUsage?.Total == 150 && claude.Snapshot().OutputTokensPerSecond == 25, "New turn resets turn total and logged generation timing produces measured rate.");
claude.Consume("""{"type":"user","timestamp":"2026-11-13T01:02:00Z","message":{"content":"next"}}""");
Check(claude.Snapshot().OutputTokensPerSecond == null, "New user turn clears previous speed.");
claude.Consume("""{"type":"assistant","generation_duration_ms":1000,"message":{"id":"message-4","usage":{"input_tokens":100,"output_tokens":50}}}""");
claude.Consume("""{"type":"assistant","message":{"id":"message-5","usage":{"input_tokens":100,"output_tokens":60}}}""");
Check(claude.Snapshot().OutputTokensPerSecond == null, "A request without timing must not inherit the previous request speed.");

string temporary = Path.Combine(Path.GetTempPath(), "Orbit-MonitorChecks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temporary);
try
{
    string codexDir = Path.Combine(temporary, "codex"), claudeDir = Path.Combine(temporary, "claude");
    Directory.CreateDirectory(codexDir); Directory.CreateDirectory(claudeDir);
    string log = Path.Combine(codexDir, "session.jsonl");
    using var writer = new FileStream(log, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
    async Task Write(string text)
    {
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(text);
        await writer.WriteAsync(bytes); await writer.FlushAsync();
    }
    await Write(legacy + "\n" + record[..30]);
    using var service = new SessionMonitorService();
    var options = new SessionMonitorOptions(codexDir, claudeDir);
    SessionScanResult first = await service.ScanAsync(options);
    Check(first.Sessions.Single().TotalUsage?.Total == 1000 && first.Sessions.Single().ParseErrors == 0, "Live writer and half-written trailing JSON are supported.");
    await Write(record[30..] + "\n");
    SessionScanResult second = await service.ScanAsync(options);
    Check(second.Sessions.Single().TotalUsage?.Total == 4900, "An appended record is processed only once after its newline arrives.");
    Check((await service.ScanAsync(options)).Sessions.Single().TotalUsage?.Total == 4900, "Polling unchanged files is idempotent.");
    writer.SetLength(0); writer.Position = 0;
    await Write(legacy + "\n");
    Check((await service.ScanAsync(options)).Sessions.Single().TotalUsage?.Total == 1000, "Log truncation resets offsets and parser state.");
    var missing = await service.ScanAsync(options with { ClaudeDirectory = Path.Combine(temporary, "missing") });
    Check(missing.Sources.Any(source => source.Provider == AgentProvider.ClaudeCode && !source.Exists), "Missing providers produce visible source status.");
}
finally { Directory.Delete(temporary, recursive: true); }

var foregroundA = new SessionSnapshot { Provider = AgentProvider.Codex, FilePath = "a.jsonl", SessionId = "session-aaa", ProjectDirectory = "E:/alpha", TotalUsage = new(100, 50, 0, 20, 120), ContextUsed = 120, ContextCapacity = 200 };
var foregroundB = foregroundA with { FilePath = "b.jsonl", SessionId = "session-bbb" };
Check(ForegroundSessionMatcher.Match(new[] { foregroundA, foregroundB }, "Codex", "ChatGPT").Session == null, "Generic app window title must not select an arbitrary latest session.");
Check(ForegroundSessionMatcher.Match(new[] { foregroundA, foregroundB }, "Codex", "alpha - Codex").Session == null, "Multiple sessions in one project must remain ambiguous.");
Check(ForegroundSessionMatcher.Match(new[] { foregroundA }, "Codex", "alpha - Codex").Session == foregroundA, "Unique project title can match a foreground session.");
Check(ForegroundSessionMatcher.Match(new[] { foregroundA }, "Codex", "alphabeta - Codex").Session == null, "Partial project names must not match other windows.");
Check(ForegroundSessionMatcher.Match(new[] { foregroundA, foregroundB }, "WindowsTerminal", "session-bbb - Terminal").Session == foregroundB, "Explicit session ID identifies the correct terminal session.");
Check(ForegroundSessionMatcher.Match(new[] { foregroundA }, "explorer", "alpha").Session == null, "Unrelated application titles must not match by project alone.");
Check(ForegroundSessionMatcher.Match(new[] { foregroundA with { IsSubagent = true } }, "Codex", "alpha - Codex").Session == null, "Foreground matching excludes subagents.");
Check(FloatingMetricText.Value(FloatingMetric.AutoCompactions, foregroundA with { AutomaticCompactions = null }, false) == "?", "Unknown compaction type remains visibly unknown on the bar.");
Check(FloatingMetricText.Value(FloatingMetric.Context, foregroundA with { ContextIsStale = true }, false) == "—", "Bar hides stale post-compaction context.");
Check(FloatingMetricText.Value(FloatingMetric.Context, foregroundA with { IsReadingHistory = true }, false) == "—", "Bar hides partial-history context percentages.");
Check(FloatingMetricText.Value(FloatingMetric.TotalTokens, foregroundA with { IsReadingHistory = true }, false).EndsWith('…'), "Partial total remains labeled on the bar.");
Check(FloatingMetricText.Value(FloatingMetric.OutputSpeed, foregroundA with { OutputTokensPerSecond = 20, SpeedSource = "turn_average" }, false) == "≈20.0/s", "Bar distinguishes turn average from measured generation throughput.");
Check(FloatingMetricText.Value(FloatingMetric.Context, foregroundA with { CapacityIsOverride = true }, false).EndsWith('*'), "Bar labels manual context capacity.");
Check(FloatingMetricText.Value(FloatingMetric.ContextTokens, foregroundA, false) == "120/200", "Context tokens are independently configurable.");
Check(FloatingMetricText.Value(FloatingMetric.ContextTokens, foregroundA with { ContextCapacity = null }, false) == "120/—", "Measured context remains visible when capacity is unknown.");
var barSettings = new FloatingBarSettings { Fields = new() { FloatingMetric.Model, FloatingMetric.Context, FloatingMetric.Model, (FloatingMetric)999 } };
Check(barSettings.VisibleFields.SequenceEqual(new[] { FloatingMetric.Model, FloatingMetric.Context }), "Custom field ordering preserves order and removes invalid duplicates.");
var restoredBar = JsonSerializer.Deserialize<FloatingBarSettings>(JsonSerializer.Serialize(barSettings));
Check(restoredBar?.VisibleFields.SequenceEqual(barSettings.VisibleFields) == true, "Floating-bar customization persists across restarts.");
Check(new FloatingBarSettings().Diameter == 88 && JsonSerializer.Deserialize<FloatingBarSettings>("{}")?.Diameter == 88, "New and existing settings use the smaller 88-pixel ball by default.");
Check(JsonSerializer.Deserialize<FloatingBarSettings>("{\"Diameter\":1}")?.Diameter == 72 && JsonSerializer.Deserialize<FloatingBarSettings>("{\"Diameter\":999}")?.Diameter == 112, "Imported ball sizes stay within the supported display range.");
Check(JsonSerializer.Deserialize<FloatingBarSettings>(JsonSerializer.Serialize(new FloatingBarSettings { Diameter = 76 }))?.Diameter == 76, "Custom ball diameter survives saving and reloading.");
Check(new FloatingBarSettings().RotationIntervalSeconds == 5, "New floating balls rotate every five seconds by default.");
Check(JsonSerializer.Deserialize<FloatingBarSettings>("{}")?.RotationIntervalSeconds == 5, "Existing bar settings without an interval migrate to five seconds.");
Check(new FloatingBarSettings { RotationIntervalSeconds = 60 }.RotationIntervalSeconds == 30, "Rotation cannot exceed thirty seconds, including imported settings.");
Check(new FloatingBarSettings { RotationIntervalSeconds = 0 }.RotationIntervalSeconds == 1, "Rotation interval cannot be zero or negative.");
var rotation = new FloatingMetricRotation();
var rotationFields = new[] { FloatingMetric.TotalTokens, FloatingMetric.Context, FloatingMetric.CacheHit };
rotation.Configure(rotationFields, 5, TimeSpan.Zero);
Check(rotation.Current == FloatingMetric.TotalTokens && !rotation.Advance(TimeSpan.FromSeconds(4.9), false), "First checked metric remains until its full interval elapses.");
Check(rotation.Advance(TimeSpan.FromSeconds(5), false) && rotation.Current == FloatingMetric.Context, "Rotation advances in checked field order at five seconds.");
rotation.Configure(rotationFields, 5, TimeSpan.FromSeconds(7));
Check(rotation.Advance(TimeSpan.FromSeconds(10), false) && rotation.Current == FloatingMetric.CacheHit, "Refreshing unchanged settings and data must not restart the rotation clock.");
Check(rotation.Advance(TimeSpan.FromSeconds(15), false) && rotation.Current == FloatingMetric.TotalTokens, "Rotation loops from the final checked metric to the first.");
Check(!rotation.Advance(TimeSpan.FromSeconds(40), true) && !rotation.Advance(TimeSpan.FromSeconds(44), false), "Expanded details pause rotation without an immediate jump on collapse.");
Check(rotation.Advance(TimeSpan.FromSeconds(45), false), "Rotation resumes after a full interval following expansion.");
rotation.Configure(rotationFields.Reverse().ToArray(), 30, TimeSpan.FromSeconds(45));
Check(rotation.Current == FloatingMetric.CacheHit && !rotation.Advance(TimeSpan.FromSeconds(74.9), false) && rotation.Advance(TimeSpan.FromSeconds(75), false), "Reordered fields and thirty-second custom timing apply together.");
rotation.Configure(new[] { FloatingMetric.Context }, 1, TimeSpan.FromSeconds(75));
Check(!rotation.Advance(TimeSpan.FromSeconds(100), false) && rotation.Current == FloatingMetric.Context, "One checked field remains stable without redundant animation.");
rotation.Configure(Array.Empty<FloatingMetric>(), 5, TimeSpan.FromSeconds(100));
Check(rotation.Current == null && !rotation.Advance(TimeSpan.FromSeconds(110), false), "Unchecking all fields yields an empty state without indexing errors.");
Check(!new Config().EnableScreenshotHistory && !new Config().AutoSaveScreenshots && !new Config().AutoStart && !new Config().AutoMinimizeWindows,
    "New installs must not save screenshots, autostart or minimize apps without opting in.");
var hostileConfig = JsonSerializer.Deserialize<Config>("""{"MinimizeDelaySeconds":-4,"ClickIntervalMs":0,"MemoryOptimizationIntervalSeconds":2147483647,"CornerRadius":-1,"Language":null,"Scenes":null,"AppSceneRules":null,"SessionFloatingBar":null,"ScreenshotFormat":null,"ScreenshotHotkeyKeys":null}""")!;
hostileConfig.Normalize();
Check(hostileConfig.MinimizeDelaySeconds == 1 && hostileConfig.ClickIntervalMs == 10 && hostileConfig.MemoryOptimizationIntervalSeconds == 600 && hostileConfig.CornerRadius == 1,
    "Imported numeric values cannot escape supported UI and timer limits.");
Check(hostileConfig.Scenes != null && hostileConfig.AppSceneRules != null && hostileConfig.SessionFloatingBar != null && hostileConfig.ScreenshotFormat == "PNG" && hostileConfig.Language == "中文",
    "Null and unsupported imported fields recover safely.");
Check(!LocalPathPolicy.IsLocalPath(@"\\server\share\sessions") && !LocalPathPolicy.IsLocalPath(@"\\?\UNC\server\share") && !LocalPathPolicy.IsLocalPath("//server/share") && !LocalPathPolicy.IsLocalPath("https://example.com") && !LocalPathPolicy.IsLocalPath("relative/path"),
    "Network, device and relative input paths are rejected before access.");
string securityDirectory = Path.Combine(Path.GetTempPath(), "Orbit-SecurityChecks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(securityDirectory);
try
{
    var store = new ConfigStore(securityDirectory);
    Check(store.Save(new Config { Language = "English" }) && store.Load().Language == "English", "Validated settings save and reload successfully.");
    Check(store.Save(new Config { Language = "中文" }) && ConfigStore.Read(store.FilePath + ".lastgood").Language == "English", "The previous valid settings become the recovery copy.");
    File.WriteAllText(store.FilePath, "{ broken JSON");
    Check(store.Load().Language == "English", "Corrupt primary settings fall back to the last valid copy.");
    Check(store.Save(new Config { Language = "中文" }) && ConfigStore.Read(store.FilePath + ".lastgood").Language == "English", "Saving after corruption must not replace good recovery data with broken JSON.");
    File.Delete(store.FilePath);
    Check(store.Load().Language == "English", "A missing primary also recovers from the saved copy.");
    string oversized = Path.Combine(securityDirectory, "oversized.json");
    using (var oversizedFile = File.Create(oversized)) oversizedFile.SetLength(ConfigStore.MaximumBytes + 1L);
    bool rejected = false;
    try { _ = ConfigStore.Read(oversized); } catch (InvalidDataException) { rejected = true; }
    Check(rejected, "Oversized configuration is rejected before allocating its contents.");
    Check(!Directory.EnumerateFiles(securityDirectory, "*.tmp").Any(), "Atomic settings writes leave no temporary files behind.");
    string link = Path.Combine(securityDirectory, "redirected");
    try
    {
        Directory.CreateSymbolicLink(link, Path.GetTempPath());
        Check(!LocalPathPolicy.IsUnlinkedLocalPath(Path.Combine(link, "config.json")), "Symbolic-link redirection is rejected for private application data.");
        Directory.Delete(link);
    }
    catch (IOException e) when ((e.HResult & 0xFFFF) == 1314)
    { Console.WriteLine("SKIP: symbolic-link creation is unavailable without Windows developer mode or the required privilege."); }
    using var localService = new SessionMonitorService();
    var blocked = await localService.ScanAsync(new SessionMonitorOptions(@"\\server\share\codex", @"\\server\share\claude"));
    Check(blocked.Sessions.Count == 0 && blocked.Sources.All(s => !s.Exists && s.Error!.Contains("network")), "Session discovery refuses network directories without probing them.");
    string largeLog = Path.Combine(securityDirectory, "large.jsonl");
    File.WriteAllText(largeLog, new string('x', 8 * 1024 * 1024 + 1) + "\n" + legacy + "\n");
    var localOptions = new SessionMonitorOptions(securityDirectory, Path.Combine(securityDirectory, "missing"));
    SessionScanResult bounded = await localService.ScanAsync(localOptions);
    for (int i = 0; i < 4 && bounded.Sessions.Any(s => s.IsReadingHistory); i++) bounded = await localService.ScanAsync(localOptions);
    Check(bounded.Sessions.Single().ParseErrors == 1 && bounded.Sessions.Single().TotalUsage?.Total == 1000, "Oversized JSONL lines are skipped and subsequent valid usage is still read.");
}
finally { Directory.Delete(securityDirectory, recursive: true); }
var overflowParser = new SessionLogParser(AgentProvider.ClaudeCode, "overflow.jsonl");
overflowParser.Consume("""{"type":"assistant","message":{"id":"huge","usage":{"input_tokens":9223372036854775807,"output_tokens":10}}}""");
Check(overflowParser.Snapshot().ParseErrors == 1 && overflowParser.Snapshot().TotalUsage == null, "Overflowing usage values cannot produce wrapped token totals.");
var limited = new SessionLogParser(AgentProvider.ClaudeCode, "limited.jsonl", trackingLimit: 2);
for (int i = 0; i < 3; i++) limited.Consume(JsonSerializer.Serialize(new { type = "assistant", message = new { id = "id-" + i, usage = new { input_tokens = 10, output_tokens = 1 } } }));
Check(limited.Snapshot().ReadError != null && limited.Snapshot().ContextRatio == null && FloatingMetricText.Value(FloatingMetric.TotalTokens, limited.Snapshot(), false).EndsWith('…'),
    "Deduplication stops at a bounded memory limit and marks totals incomplete.");
foreach (string pathArgument in args.Where(a => a.StartsWith("--reject-path=", StringComparison.Ordinal)))
    Check(!LocalPathPolicy.IsUnlinkedLocalPath(pathArgument[14..]), "External redirected-path fixture must be rejected.");
var noticeParser = new SessionLogParser(AgentProvider.Codex, "a");
string done = """{"type":"event_msg","payload":{"type":"task_complete","turn_id":"turn-1"}}""";
noticeParser.Consume(done); noticeParser.Consume(done);
Check(noticeParser.Snapshot().CompletedTurns == 1, "Mirrored explicit completion is counted once.");
var cc = new SessionLogParser(AgentProvider.ClaudeCode, "b");
cc.Consume("""{"type":"assistant","message":{"id":"tool","stop_reason":"tool_use"}}""");
Check(cc.Snapshot().CompletedTurns == 0, "A tool request or inactivity is not an end of turn.");
string end = """{"type":"assistant","message":{"id":"msg-2","stop_reason":"end_turn"}}""";
cc.Consume(end); cc.Consume(end);
Check(cc.Snapshot().CompletedTurns == 1, "Claude end_turn counts once even without usage.");
string duration = """{"type":"system","subtype":"turn_duration"}""";
cc.Consume(duration);
Check(cc.Snapshot().CompletedTurns == 1, "Claude end_turn and matching turn_duration do not double count.");
cc.Consume("""{"type":"assistant","message":{"id":"msg-3","stop_reason":null}}"""); cc.Consume(duration);
Check(cc.Snapshot().CompletedTurns == 2, "Claude explicit turn_duration works when stop_reason was not logged.");
var tracker = new SessionAlertTracker();
var a = noticeParser.Snapshot() with { ContextCapacity = 100, ContextUsed = 50 };
var b = cc.Snapshot();
Check(tracker.Observe([a,b],70,90).Count == 0, "Initial history does not emit alerts.");
a = a with { ContextUsed = 71 }; b = b with { CompletedTurns = b.CompletedTurns + 2, Compactions = 1 };
var notices = tracker.Observe([a,b],70,90);
Check(notices.Count == 3 && notices.Any(n => n.Kind == NoticeKind.Turn && n.Count == 2 && n.Provider == AgentProvider.ClaudeCode) && notices.Any(n => n.Kind == NoticeKind.Warning) && notices.Any(n => n.Kind == NoticeKind.Compact), "Simultaneous cross-session events retain their source and counts.");
Check(tracker.Observe([a,b],70,90).Count == 0, "Polling identical snapshots stays silent.");
a = a with { ContextUsed = 91 };
Check(tracker.Observe([a,b],70,90).Single().Kind == NoticeKind.Critical, "Crossing the red threshold alerts once.");
Check(tracker.Observe([a with {CompletedTurns = 4, IsReadingHistory = true},b],70,90).Count == 0 && tracker.Observe([a,b],70,90).Count == 0,"Incremental history reloading never replays alerts.");
Check(tracker.Observe([a with {CompletedTurns = 5, LogGeneration = Guid.NewGuid()},b],70,90).Count == 0,"Replaced logs are rebaselined.");
Check(tracker.Observe([a,b with {CompletedTurns = 5}],60,80).Count == 0,"Threshold edits cannot produce synthetic notices.");
tracker.Reset(); Check(tracker.Observe([a,b],60,80).Count == 0,"Reopening the ball does not replay hidden events.");
Console.WriteLine($"PASS: {checks} telemetry, floating-ball, configuration and security checks.");
if (args.Contains("--live"))
{
    string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    string? codexDirectory = args.FirstOrDefault(arg => arg.StartsWith("--codex=", StringComparison.Ordinal))?[8..];
    string? claudeDirectory = args.FirstOrDefault(arg => arg.StartsWith("--claude=", StringComparison.Ordinal))?[9..];
    var options = new SessionMonitorOptions(codexDirectory ?? Path.Combine(profile, ".codex", "sessions"), claudeDirectory ?? Path.Combine(profile, ".claude", "projects"), SessionLimitPerProvider: 3);
    using var live = new SessionMonitorService();
    SessionScanResult result = await live.ScanAsync(options);
    for (int i = 0; i < 20 && result.Sessions.Any(session => session.IsReadingHistory); i++) result = await live.ScanAsync(options);
    foreach (SourceStatus source in result.Sources) Console.WriteLine(JsonSerializer.Serialize(source));
    foreach (AgentProvider provider in Enum.GetValues<AgentProvider>())
    {
        SessionSnapshot? snapshot = result.Sessions.FirstOrDefault(session => session.Provider == provider && session.TotalUsage != null);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            provider = provider.ToString(), sessions = result.Sessions.Count(session => session.Provider == provider),
            total = snapshot?.TotalUsage?.Total, contextUsed = snapshot?.ContextUsed, capacity = snapshot?.ContextCapacity,
            latestIsTurn = snapshot?.LastUsageIsTurn, compactions = snapshot?.Compactions, automatic = snapshot?.AutomaticCompactions,
            parseErrors = snapshot?.ParseErrors, loading = snapshot?.IsReadingHistory
        }));
    }
}
