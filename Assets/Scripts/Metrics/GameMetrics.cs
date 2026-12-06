// Shared dependency-free local telemetry core. No network, game-save or user identity access.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LocalGameMetrics
{
    public sealed class GameMetricsOptions
    {
        public string GameId, BuildId, RootDirectory;
        public string Environment = "playtest", ActorType = "human";
        public Dictionary<string, Dictionary<string, string>> EventSchemas = new Dictionary<string, Dictionary<string, string>>();
        public long MaxSessionBytes = 4 * 1024 * 1024;
        public long MaxDirectoryBytes = 32 * 1024 * 1024;
        public int MaxEventBytes = 4096;
        public Func<long> MonotonicMilliseconds;
        public Func<string, TextWriter> OpenWriter;
    }

    public sealed class MetricContext { public string RunId, ScreenId; }

    public sealed class MetricEvent
    {
        public string EventId, SessionId, RunId, EventName, JsonLine;
        public long Sequence, MonotonicMilliseconds;
        public Dictionary<string, object> Parameters;
    }

    public sealed class GameMetrics : IDisposable
    {
        private static readonly Regex Token = new Regex(@"^[A-Za-z0-9_.:-]{1,128}$");
        private static readonly Regex Key = new Regex(@"^[a-z][a-z0-9_]{0,63}$");
        private readonly GameMetricsOptions options;
        private readonly Dictionary<string, Dictionary<string, string>> schemas = new Dictionary<string, Dictionary<string, string>>();
        private readonly Dictionary<string, long> runs = new Dictionary<string, long>();
        private readonly Dictionary<string, Dictionary<string, object>> runParams = new Dictionary<string, Dictionary<string, object>>();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private TextWriter writer;
        private bool disabled, disposed;
        private long sequence, bytes, lastTime, initialDirectoryBytes;
        public string SessionId { get; private set; }
        public string ActiveRunId { get; private set; }
        public string FilePath { get; private set; }
        public string HealthFilePath { get; private set; }
        public int DroppedEvents { get; private set; }
        public int WriteFailures { get; private set; }
        public string LastErrorCode { get; private set; }

        public static GameMetrics Create(GameMetricsOptions options) { return new GameMetrics(options); }
        private GameMetrics(GameMetricsOptions supplied)
        {
            options = supplied ?? new GameMetricsOptions();
            SessionId = Guid.NewGuid().ToString("D");
            try
            {
                if (!Regex.IsMatch(options.GameId ?? "", @"^game-[0-9]{2}$") || !IsToken(options.BuildId)
                    || !OneOf(options.Environment, "dev", "qa", "playtest", "production")
                    || !OneOf(options.ActorType, "human", "bot", "automation", "unknown")
                    || String.IsNullOrEmpty(options.RootDirectory) || options.MaxSessionBytes < 256
                    || options.MaxDirectoryBytes < options.MaxSessionBytes || options.MaxEventBytes < 256)
                    throw new ArgumentException();
                schemas["session_started"] = Fields();
                schemas["session_ended"] = Fields("dropped_events", "number", "write_failures", "number");
                schemas["run_started"] = Fields("mode_id", "string", "difficulty_id", "string", "stage_id", "string", "previous_run_id", "string");
                schemas["run_ended"] = Fields("mode_id", "string", "difficulty_id", "string", "stage_id", "string", "previous_run_id", "string", "outcome", "string", "elapsed_ms", "number");
                foreach (var entry in options.EventSchemas ?? new Dictionary<string, Dictionary<string,string>>())
                {
                    if (!Key.IsMatch(entry.Key) || entry.Value == null || entry.Value.Count > 32) throw new ArgumentException();
                    Dictionary<string,string> schema;
                    if (!schemas.TryGetValue(entry.Key, out schema)) schemas[entry.Key] = schema = Fields();
                    foreach (var field in entry.Value)
                    {
                        if (!Key.IsMatch(field.Key) || !OneOf(field.Value, "string", "number", "boolean")) throw new ArgumentException();
                        if (schema.ContainsKey(field.Key) && schema[field.Key] != field.Value) throw new ArgumentException();
                        schema[field.Key] = field.Value;
                    }
                }
                var directory = Path.Combine(Path.GetFullPath(options.RootDirectory), "telemetry", options.GameId);
                Directory.CreateDirectory(directory);
                HealthFilePath=Path.Combine(directory,"collector-health.json");
                FilePath = Path.Combine(directory, SessionId + ".jsonl");
                long existing = 0;
                foreach (var file in Directory.GetFiles(directory, "*.jsonl")) existing += new FileInfo(file).Length;
                initialDirectoryBytes=existing;
                if (existing >= options.MaxDirectoryBytes) { DroppedEvents++; Disable("directory_quota_reached"); WriteHealth(); return; }
                Record("session_started");
            }
            catch (ArgumentException) { Disable("invalid_configuration"); }
            catch { FailWrite(); }
        }

        public static Dictionary<string,string> Fields(params string[] pairs)
        {
            var result = new Dictionary<string,string>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) result[pairs[i]] = pairs[i + 1];
            return result;
        }
        public static Dictionary<string,object> Params(params object[] pairs)
        {
            var result = new Dictionary<string,object>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) result[(string)pairs[i]] = pairs[i + 1];
            return result;
        }
        private static bool OneOf(string value, params string[] allowed) { return Array.IndexOf(allowed, value) >= 0; }
        private static bool IsToken(string value) { return value != null && Token.IsMatch(value); }
        private void Disable(string code) { disabled = true; LastErrorCode = code; }
        private void FailWrite() { WriteFailures++; Disable("io_write_failed"); try { if (writer != null) writer.Dispose(); } catch {} writer = null; WriteHealth(); }
        private void WriteHealth()
        {
            // One fixed, bounded file per game survives a full JSONL quota. No paths/raw errors are serialized.
            if (HealthFilePath==null) return;
            try { File.WriteAllText(HealthFilePath,Serialize(Params("schema_version","1.0.0","session_id",SessionId,
                "dropped_events",DroppedEvents,"write_failures",WriteFailures,"last_error_code",LastErrorCode)),new UTF8Encoding(false)); }
            catch { /* A failed disk cannot guarantee diagnostics; gameplay still continues. */ }
        }
        private long Now()
        {
            var time = options.MonotonicMilliseconds == null ? clock.ElapsedMilliseconds : options.MonotonicMilliseconds();
            lastTime = Math.Max(lastTime, Math.Max(0, time)); return lastTime;
        }
        private static bool IsNumber(object value)
        {
            if (!(value is byte || value is sbyte || value is short || value is ushort || value is int || value is uint || value is long || value is ulong || value is float || value is double || value is decimal)) return false;
            double number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
            return !Double.IsNaN(number) && !Double.IsInfinity(number);
        }
        private bool Validate(string name, Dictionary<string,object> parameters)
        {
            Dictionary<string,string> schema;
            if (name == null || !schemas.TryGetValue(name, out schema) || parameters.Count > 32) return false;
            foreach (var p in parameters)
            {
                string type;
                if (!schema.TryGetValue(p.Key, out type)) return false;
                if (type == "string" && !(p.Value is string && IsToken((string)p.Value))) return false;
                if (type == "number" && !IsNumber(p.Value)) return false;
                if (type == "boolean" && !(p.Value is bool)) return false;
            }
            return true;
        }
        public MetricEvent Record(string name, Dictionary<string,object> parameters = null, MetricContext context = null)
        {
            try
            {
                if (disposed || disabled) { DroppedEvents++; return null; }
                var p = parameters == null ? Params() : new Dictionary<string,object>(parameters);
                var runId = name=="session_started" || name=="session_ended" ? null : context != null && context.RunId != null ? context.RunId : ActiveRunId;
                var screen = context != null ? context.ScreenId : null;
                Guid parsed;
                if (!Validate(name, p) || (runId != null && !Guid.TryParse(runId, out parsed)) || (screen != null && !IsToken(screen)))
                { DroppedEvents++; LastErrorCode = "invalid_event"; return null; }
                var e = new MetricEvent { EventId = Guid.NewGuid().ToString("D"), SessionId = SessionId, RunId = runId,
                    EventName = name, Sequence = ++sequence, MonotonicMilliseconds = Now(), Parameters = p };
                var envelope = Params("schema_version", "1.0.0", "game_id", options.GameId, "build_id", options.BuildId,
                    "environment", options.Environment, "actor_type", options.ActorType, "session_id", SessionId,
                    "run_id", runId, "event_id", e.EventId, "sequence", e.Sequence,
                    "occurred_at_utc", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                    "monotonic_ms", e.MonotonicMilliseconds, "event_name", name, "screen_id", screen, "params", p);
                e.JsonLine = Serialize(envelope);
                int size = Encoding.UTF8.GetByteCount(e.JsonLine + "\n");
                if (size > options.MaxEventBytes || bytes + size > options.MaxSessionBytes || initialDirectoryBytes + bytes + size > options.MaxDirectoryBytes)
                { DroppedEvents++; LastErrorCode = "session_quota_reached"; WriteHealth(); return null; }
                if (writer == null) writer = options.OpenWriter != null ? options.OpenWriter(FilePath)
                    : new StreamWriter(new FileStream(FilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false));
                writer.Write(e.JsonLine); writer.Write('\n'); writer.Flush(); bytes += size;
                return e;
            }
            catch { DroppedEvents++; FailWrite(); return null; }
        }
        public string StartRun(Dictionary<string,object> parameters = null)
        {
            try
            {
                if (runs.Count >= 64) { DroppedEvents++; LastErrorCode = "run_limit_reached"; return null; }
                var p = parameters == null ? Params() : new Dictionary<string,object>(parameters);
                if (!disabled && !Validate("run_started", p)) { DroppedEvents++; LastErrorCode = "invalid_event"; return null; }
                var id = Guid.NewGuid().ToString("D");var started=Now();
                if (Record("run_started",p,new MetricContext {RunId=id})==null) return null;
                runs[id]=started;runParams[id]=p;ActiveRunId=id;return id;
            }
            catch { DroppedEvents++; LastErrorCode="invalid_event"; return null; }
        }
        public MetricEvent EndRun(string outcome, Dictionary<string,object> parameters = null, MetricContext context = null)
        {
            try
            {
                var id = context != null && context.RunId != null ? context.RunId : ActiveRunId;
                long start;
                if (id == null || !runs.TryGetValue(id, out start) || !OneOf(outcome,"win","loss","draw","complete","quit","disconnect","unknown")) return null;
                var p = new Dictionary<string,object>();
                foreach (var v in runParams[id]) if (schemas["run_ended"].ContainsKey(v.Key)) p[v.Key]=v.Value;
                if (parameters != null) foreach (var v in parameters) p[v.Key]=v.Value;
                p["outcome"]=outcome;p["elapsed_ms"]=(double)Math.Max(0,Now()-start);
                if (!disabled && !Validate("run_ended",p)) { DroppedEvents++; LastErrorCode="invalid_event"; return null; }
                runs.Remove(id);runParams.Remove(id);
                var result=Record("run_ended",p,new MetricContext {RunId=id,ScreenId=context==null?null:context.ScreenId});
                if (ActiveRunId==id) ActiveRunId=null;
                return result;
            }
            catch { DroppedEvents++; LastErrorCode="invalid_event"; return null; }
        }
        public void Dispose()
        {
            if (disposed) return;
            // An active run is deliberately left unresolved: closing the app is not proof of defeat.
            Record("session_ended",Params("dropped_events",DroppedEvents,"write_failures",WriteFailures));
            WriteHealth();
            disposed=true;
            try { if (writer!=null) writer.Dispose(); } catch { WriteFailures++; LastErrorCode="io_write_failed"; }
            writer=null;
        }
        private static string Serialize(object value)
        {
            if (value==null) return "null";
            var str=value as string;if (str!=null) return "\""+str.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r","\\r").Replace("\n","\\n").Replace("\t","\\t")+"\"";
            if (value is bool) return (bool)value?"true":"false";
            var map=value as Dictionary<string,object>;
            if (map!=null) { var b=new StringBuilder("{");bool first=true;foreach(var p in map) {if(!first)b.Append(',');first=false;b.Append(Serialize(p.Key)).Append(':').Append(Serialize(p.Value));}return b.Append('}').ToString(); }
            return Convert.ToString(value,CultureInfo.InvariantCulture);
        }
    }
}
