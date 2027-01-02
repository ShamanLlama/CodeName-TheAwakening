using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Awakening.Core.Json;
using static Awakening.Core.Playtest.PlaytestJson;

namespace Awakening.Core.Playtest
{
    /// <summary>Consent, active run and event capture. Performs no I/O and changes no game rules.</summary>
    public sealed class PlaytestCapture
    {
        public const int MaxEvents = 5000;
        public const int MaxBytes = 8388608;
        public const int Ttl = 604800;
        public const int MaxClockMs = 604800000;
        public const int MaxSequence = 20000;
        public const int MaxSessions = 64;
        public const int MaxBodyBytes = 65536;
        public const int BatchEvents = 32;
        public const string Adapter = "awakening-9";
        static readonly Regex IdPattern = new Regex("^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$", RegexOptions.CultureInvariant);
        readonly Func<double> _unixSeconds;
        readonly Func<byte[]> _randomBytes;
        readonly Func<double> _jitter;
        readonly bool _debugBuild;
        readonly Func<string, string, bool> _maySend;
        PlaytestQueue _queue;
        Dictionary<string, object> _config = Map();
        Dictionary<string, object> _data;

        // Inspection never grants write access to live consent, clocks or pending batches.
        public Dictionary<string, object> Config => Clone(_config);
        public Dictionary<string, object> Data
        {
            get
            {
                var snapshot = Clone(_data);
                _queue.CopyTo(snapshot);
                return snapshot;
            }
        }
        public Dictionary<string, object> Active() => Clone(ActiveRun());
        public bool Confirmed { get; private set; }
        public bool SessionLive { get; private set; }
        public string Warning { get; private set; } = "";
        public bool Corrupt { get; private set; }
        public object RawStored { get; private set; }
        public bool Urgent { get; private set; }
        // Restore and StartRun can prune the queue before the outbox's first poll.
        internal bool ExpiryNeedsSave { get; set; }
        internal bool ReceiptPending => _queue.ReceiptPending;
        internal void ReceiptSaved() => _queue.ReceiptSaved();
        internal void UndoPendingReceipt()
        {
            if (_queue.UndoPending()) Expire();
        }

        public PlaytestCapture(Func<double> unixSeconds = null, Func<byte[]> randomBytes = null, Func<double> jitter = null, bool debugBuild = false)
        {
            _unixSeconds = unixSeconds ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d);
            _randomBytes = randomBytes ?? RandomBytes;
            var random = new Random();
            _jitter = jitter ?? random.NextDouble;
            _debugBuild = debugBuild;
            _maySend = (runId, roundId) => !IsRejected(runId) && Flag(Obj(_data, "choices"), roundId);
            LoadRecord(Fresh());
        }

        // Transfer the queue branches once. Keep their original key positions for ordered snapshots.
        void LoadRecord(Dictionary<string, object> record, int count = 0, int bytes = 0)
        {
            _data = record;
            var jobs = Arr(record, "jobs");
            // Older saves recorded permanent rejection only on the jobs already sealed.
            foreach (Dictionary<string, object> job in jobs)
                if (Flag(job, "blocked")) Run(Str(job, "run_id"))["rejected"] = true;
            _queue = new PlaytestQueue(Arr(record, "staging"), jobs, Obj(record, "receipt"), NewId, count, bytes);
            record["staging"] = record["jobs"] = record["receipt"] = null;
        }

        Dictionary<string, object> Run(string id) => Obj(Obj(_data, "runs"), id);
        bool IsRejected(string id) => Flag(Run(id), "rejected");

        static byte[] RandomBytes()
        {
            var bytes = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes;
        }
        public static string Identifier(Func<byte[]> randomBytes = null)
        {
            byte[] source = (randomBytes ?? RandomBytes)();
            if (source == null || source.Length != 16) throw new ArgumentException("An identifier needs 16 random bytes", nameof(randomBytes));
            var bytes = (byte[])source.Clone();
            bytes[6] = (byte)((bytes[6] & 15) | 64);
            bytes[8] = (byte)((bytes[8] & 63) | 128);
            var s = new StringBuilder(36);
            for (int i = 0; i < bytes.Length; i++)
            {
                if (i == 4 || i == 6 || i == 8 || i == 10) s.Append('-');
                s.Append(bytes[i].ToString("x2", CultureInfo.InvariantCulture));
            }
            return s.ToString();
        }
        string NewId() => Identifier(_randomBytes);
        public static bool ValidId(object value) => value is string text && IdPattern.IsMatch(text);
        public static Dictionary<string, object> Fresh() => Map("version", 1, "choices", Map(), "testers", Map(), "runs", Map(), "active", "", "signature", "", "staging", new List<object>(), "jobs", new List<object>(), "losses", 0, "receipt", Map());
        public static Dictionary<string, object> EmptyClock() => Map("elapsed_ms", 0, "simulation_ms", 0, "planning_ms", 0, "background_ms", 0, "excluded_ms", 0);
        // A migrated game can keep its progress, but cannot extend a capture from another ruleset.
        public static string Signature(CaptureState state) => state == null ? "" : JsonWriter.Write(new List<object> { state.Seed, state.Difficulty, state.ElapsedMonths, state.NextLogId, state.Status, state.Ruleset, state.Legacy });
        public static bool ValidEndpoint(object value, bool debugBuild = false)
        {
            if (!(value is string text) || !text.EndsWith("/api/playtests/v1/batches/", StringComparison.Ordinal)) return false;
            foreach (string forbidden in new[] { "@", "?", "#", "\n", "\r" }) if (text.Contains(forbidden)) return false;
            return text.StartsWith("https://", StringComparison.Ordinal) || (debugBuild && text.StartsWith("http://127.0.0.1:", StringComparison.Ordinal));
        }
        public void Configure(Dictionary<string, object> options) => Configure(options, Map());
        public void Configure(Dictionary<string, object> options, object stored)
        {
            _config = Clone(options) ?? Map();
            Confirmed = false;
            SessionLive = false;
            Urgent = ExpiryNeedsSave = false;
            Corrupt = !PlaytestStoreContract.Validate(stored, _debugBuild, out int count, out int bytes);
            RawStored = Corrupt ? stored : null;
            if (!Corrupt && stored is Dictionary<string, object> map && map.Count != 0)
                LoadRecord(Clone(map), count, bytes);
            else LoadRecord(Fresh());
            Warning = Corrupt ? "The saved playtest record is unreadable. Gameplay is available; export or clear the local record." : "";
        }
        public bool Configured() => Flag(_config, "enabled") && ValidEndpoint(Get(_config, "endpoint"), _debugBuild) && ValidId(Get(_config, "collection_id")) && ValidId(Get(_config, "build_id")) && ValidId(Get(_config, "round_id"));
        bool CanRecordChoice(string round, bool joining)
        {
            var choices = Obj(_data, "choices");
            var testers = Obj(_data, "testers");
            if ((choices.ContainsKey(round) || choices.Count < 64) &&
                (!joining || testers.ContainsKey(round) || testers.Count < 64)) return true;
            Warning = "The local record has reached its round limit. This choice was not saved. Export and clear the local record.";
            return false;
        }
        public bool Accept()
        {
            if (!Configured() || Corrupt) return false;
            Expire();
            var testers = Obj(_data, "testers");
            string round = Str(_config, "round_id");
            if (!CanRecordChoice(round, true)) return false;
            Confirmed = true;
            if (Str(_data, "active").Length == 0) Warning = "";
            Obj(_data, "choices")[round] = true;
            if (!testers.ContainsKey(round)) testers[round] = NewId();
            return true;
        }
        public bool Restore() => Configured() && !Corrupt && Flag(Obj(_data, "choices"), Str(_config, "round_id")) && Obj(_data, "testers").ContainsKey(Str(_config, "round_id")) && Accept();
        public bool Answered() => Configured() && Obj(_data, "choices").ContainsKey(Str(_config, "round_id"));
        public void Decline()
        {
            if (!Configured() || Corrupt || Confirmed) return;
            string round = Str(_config, "round_id");
            if (CanRecordChoice(round, false)) Obj(_data, "choices")[round] = false;
        }
        public void Withdraw()
        {
            LoadRecord(Fresh());
            if (Configured()) Obj(_data, "choices")[Str(_config, "round_id")] = false;
            Confirmed = false;
            SessionLive = false;
            Corrupt = false;
            RawStored = null;
            Urgent = false;
            ExpiryNeedsSave = false;
            Warning = "Sharing stopped in this window.";
        }
        public object Snapshot(CaptureState state = null)
        {
            if (Corrupt) return RawStored;
            if (state != null && Capturing()) _data["signature"] = Signature(state);
            return Data;
        }
        Dictionary<string, object> ActiveRun() => Get(Obj(_data, "runs"), Str(_data, "active")) as Dictionary<string, object> ?? Map();
        public bool Capturing()
        {
            var run = ActiveRun();
            return Confirmed && SessionLive && !Corrupt && run.Count != 0 && !Flag(run, "closed") && !Flag(run, "stopped");
        }
        public void StartRun(CaptureState state, bool fromStart = true)
        {
            if (!Confirmed || !Configured() || Corrupt || state.IsOver) return;
            Expire();
            // A new game supersedes the previous ending even if this one cannot be recorded.
            if (Flag(ActiveRun(), "rejected")) Warning = "";
            SessionLive = false;
            _data["active"] = _data["signature"] = "";
            var used = _queue.PendingRunIds();
            var runs = Obj(_data, "runs");
            foreach (string existing in new List<string>(runs.Keys)) if (!used.Contains(existing)) runs.Remove(existing);
            if (runs.Count >= 64 || !_queue.HasRoom(5, 8192))
            {
                Warning = "Playtest storage is full. Export the local record; gameplay continues without capture.";
                return;
            }
            if (!ValidText(state.Seed, 64))
            {
                Warning = "Playtest capture needs a seed of 1 to 64 complete characters. Gameplay is available.";
                return;
            }
            string id = NewId();
            var context = Map("schema_version", "1.0", "adapter", Adapter, "collection_id", _config["collection_id"], "build_id", _config["build_id"], "round_id", _config["round_id"], "tester_id", Obj(_data, "testers")[Str(_config, "round_id")], "run_id", id, "participation_version", "playtests-v1", "coverage", fromStart ? "from_start" : "partial");
            runs[id] = Map("context", context, "endpoint", _config["endpoint"], "sequence", 0, "session_id", NewId(), "clock", EmptyClock(), "sessions", 1, "comments", 0, "closed", false, "stopped", false, "seen", Map(), "last_event", Map(), "last_session_id", "");
            _data["active"] = id;
            SessionLive = true;
            EmitEvent(fromStart ? "run_started" : "capture_started", Map("difficulty", state.Difficulty, "seed", state.Seed, "ruleset", state.Ruleset, "legacy", state.Legacy), state);
            EmitEvent("session_started", Map("mode", fromStart ? "new" : "partial"), state);
            _data["signature"] = Signature(state);
            Urgent = true;
        }
        bool CurrentDestination(Dictionary<string, object> run)
        {
            if (run.Count == 0 || !Equals(run["endpoint"], _config["endpoint"])) return false;
            var context = Obj(run, "context");
            return Equals(context["round_id"], _config["round_id"]) && Equals(context["build_id"], _config["build_id"])
                && Equals(context["collection_id"], _config["collection_id"]);
        }
        public void Resume(CaptureState state)
        {
            if (!Confirmed || !Configured() || Corrupt || SessionLive || state.IsOver) return;
            var run = ActiveRun();
            bool current = CurrentDestination(run);
            if (current && Flag(run, "rejected"))
            {
                Warning = "Collection rejected this run. Capture stopped. Export the local record and contact the GTC operator.";
                return;
            }
            if (!current || Flag(run, "closed") || Flag(run, "stopped") || Str(Obj(run, "context"), "adapter") != Adapter || Str(_data, "signature") != Signature(state))
            {
                StartRun(state, false);
                return;
            }
            if (Num(run, "sessions") >= MaxSessions || Num(run, "sequence") >= MaxSequence - 1)
            {
                run["stopped"] = true;
                StartRun(state, false);
                return;
            }
            run["sessions"] = (int)Num(run, "sessions") + 1;
            run["session_id"] = NewId();
            run["clock"] = EmptyClock();
            SessionLive = true;
            EmitEvent("session_started", Map("mode", "resume"), state);
            EmitEvent("capture_gap", Map("reason", "unknown_time", "missing_events", null), state);
            Urgent = true;
        }
        public void Tick(int milliseconds, string mode)
        {
            if (!Capturing() || milliseconds <= 0) return;
            var clock = Obj(ActiveRun(), "clock");
            string partition = mode + "_ms";
            if (partition == "elapsed_ms" || !clock.ContainsKey(partition)) return;
            if (Num(clock, "elapsed_ms") + milliseconds > MaxClockMs)
            {
                StopCapture("A capture session reached seven days. Reopen the game to start a new session.");
                return;
            }
            clock["elapsed_ms"] = (int)Num(clock, "elapsed_ms") + milliseconds;
            clock[partition] = (int)Num(clock, partition) + milliseconds;
        }
        public void EmitEvent(string kind, Dictionary<string, object> payload, CaptureState state, string phase = "", bool reserve = false)
        {
            if (!Capturing()) return;
            var run = ActiveRun();
            var entry = Map("event_id", NewId(), "sequence", (int)Num(run, "sequence") + 1, "type", kind, "phase", phase.Length != 0 ? phase : state.IsOver ? "ended" : state.Status, "game_month", state.ElapsedMonths, "clock", Clone(Obj(run, "clock")), "data", Clone(payload));
            int size = Bytes(entry);
            if (!reserve && (!_queue.HasRoom(3, size + 4096) || Num(run, "sequence") >= MaxSequence - 2))
            {
                if (_queue.HasRoom(1, 4096))
                    EmitEvent("capture_gap", Map("reason", "queue_full", "missing_events", null), state, (string)Get(Obj(run, "last_event"), "phase", state.Status), true);
                StopCapture("Playtest storage is full. Capture stopped; export the local record. Gameplay continues.");
                return;
            }
            _queue.Stage(Str(_data, "active"), Str(run, "session_id"), entry, size, _unixSeconds());
            run["sequence"] = entry["sequence"];
            run["last_event"] = Clone(entry);
            run["last_session_id"] = run["session_id"];
            if (kind == "run_finished" || kind == "run_abandoned")
            {
                run["closed"] = true;
                SessionLive = false;
                Urgent = true;
            }
        }
        // Persist the bounded observation set independently of acknowledged batches and reloads.
        public void RiteMonth(Dictionary<string, object> payload, CaptureState state)
        {
            if (!Capturing()) return;
            var seen = Obj(ActiveRun(), "seen");
            string key = "rite_month:" + state.ElapsedMonths;
            if (seen.ContainsKey(key) || seen.Keys.Count(k => k.StartsWith("rite_month:", StringComparison.Ordinal)) >= 24) return;
            seen[key] = true;
            EmitEvent("rite_month", payload, state, "awakening");
        }
        public void Checkpoint(string name, object region, CaptureState state)
        {
            if (!Capturing() || Obj(ActiveRun(), "seen").ContainsKey(name)) return;
            Obj(ActiveRun(), "seen")[name] = true;
            EmitEvent("checkpoint_reached", Map("checkpoint", name, "region", region), state);
        }
        public void StopCapture(string message)
        {
            if (ActiveRun().Count != 0) ActiveRun()["stopped"] = true;
            SessionLive = false;
            Warning = message;
            Urgent = true;
        }
        public Dictionary<string, object> SealBatch()
        {
            if (Corrupt || StagedCount == 0) return Map();
            var run = Run(_queue.FirstRunId);
            var sealedJob = _queue.Seal(PlaytestStoreContract.BatchContext(run), Str(run, "endpoint"), Flag(run, "rejected"));
            Urgent = StagedCount != 0 && sealedJob.Count != 0;
            return sealedJob;
        }
        public bool CanComment()
        {
            var run = ActiveRun();
            return Confirmed && !Corrupt && CurrentDestination(run) && Flag(run, "closed")
                && !Flag(run, "stopped") && !Flag(run, "rejected") && Num(run, "comments") < 10
                && _queue.HasRoom(3, 16384);
        }

        public bool QueueComment(string text)
        {
            if (!CanComment() || string.IsNullOrEmpty(text)) return false;
            text = StripEdges(text);
            if (!ValidText(text, 1000)) return false;
            var run = ActiveRun();
            var body = PlaytestStoreContract.BatchContext(run);
            body["session_id"] = run["last_session_id"];
            body["events"] = new List<object> { Clone(Obj(run, "last_event")) };
            if (!_queue.AddComment(body, Str(run, "endpoint"), text, _unixSeconds())) return false;
            run["comments"] = (int)Num(run, "comments") + 1;
            Urgent = true;
            return true;
        }

        public Dictionary<string, object> NextJob(double? now = null) => Confirmed && Configured() && !Corrupt
            ? _queue.Next(Str(_config, "endpoint"), now ?? _unixSeconds(), _maySend) : Map();
        public Dictionary<string, object> FindJob(string id) => _queue.Snapshot(id);
        public void Attempted(Dictionary<string, object> job) => _queue.Attempted(job, _unixSeconds());
        public void Postpone(Dictionary<string, object> job, double retryAfter = 0) =>
            _queue.Postpone(job, _unixSeconds(), retryAfter, _jitter());
        public void Reject(Dictionary<string, object> job, string message)
        {
            string rejected = _queue.Reject(job);
            if (rejected == null) return;
            var run = Run(rejected);
            run["stopped"] = run["rejected"] = true;
            if (Equals(_data["active"], rejected)) SessionLive = false;
            Warning = message;
        }
        public bool SplitJob(Dictionary<string, object> job) => _queue.Split(job, IsRejected);
        public Dictionary<string, object> ConfirmJob(Dictionary<string, object> job, Dictionary<string, object> receipt) =>
            _queue.Confirm(job, receipt);
        public void UndoConfirmation(Dictionary<string, object> undo)
        {
            if (_queue.Undo(undo)) Expire();
        }
        public bool Expire(double? now = null)
        {
            if (_queue.Count == 0) return false;
            var expired = _queue.Expire(now ?? _unixSeconds());
            if (expired == null) return false;
            foreach (string id in expired) Run(id)["stopped"] = true;
            _data["losses"] = (long)Num(_data, "losses") + 1;
            ExpiryNeedsSave = true;
            if (expired.Contains(Str(_data, "active"))) StopCapture("Pending playtest records expired after seven days. Coverage is incomplete; gameplay continues.");
            return true;
        }
        public int PendingEvents() => _queue.Count;
        internal int StagedCount => _queue.StagedCount;
        public static bool ValidStore(object value, bool debugBuild = false) =>
            PlaytestStoreContract.Validate(value, debugBuild, out _, out _);
        public static bool ValidEvent(object value) => PlaytestEventContract.ValidEvent(value, Adapter);
    }
}
