using System;
using System.Collections.Generic;
using System.Text;
using Awakening.Core.Json;
using static Awakening.Core.Playtest.PlaytestCapture;
using static Awakening.Core.Playtest.PlaytestJson;

namespace Awakening.Core.Playtest
{
    /// <summary>Owns the validated staging list, sealed jobs and receipt in a single save.
    /// Public job snapshots identify a batch but never supply its body or routing for mutations.</summary>
    internal sealed class PlaytestQueue
    {
        Dictionary<string, object> _receipt;
        readonly List<object> _staging;
        readonly List<object> _jobs;
        readonly Func<string> _newId;
        Dictionary<string, object> _pendingJob, _previousReceipt, _undoToken;
        int _pendingCount;
        int _bytes;

        internal int Count { get; private set; }
        internal int StagedCount => _staging.Count;
        internal string FirstRunId => Str((Dictionary<string, object>)_staging[0], "run_id");
        internal bool ReceiptPending => _pendingJob != null;
        // Do not spend space needed for a rollback while the receipt is being written.
        internal bool HasRoom(int events, int bytes) => Count + _pendingCount + events <= MaxEvents && _bytes + bytes <= MaxBytes;

        internal PlaytestQueue(List<object> staging, List<object> jobs, Dictionary<string, object> receipt,
            Func<string> newId, int count, int bytes)
        {
            _staging = staging;
            _jobs = jobs;
            _receipt = receipt;
            _newId = newId;
            Count = count;
            _bytes = bytes;
        }

        internal void CopyTo(Dictionary<string, object> snapshot)
        {
            snapshot["staging"] = Clone(_staging);
            snapshot["jobs"] = Clone(_jobs);
            snapshot["receipt"] = Clone(_receipt);
        }

        static int BodyBytes(Dictionary<string, object> job) => Encoding.UTF8.GetByteCount(Str(job, "body"));
        static Dictionary<string, object> Body(Dictionary<string, object> job) => (Dictionary<string, object>)JsonReader.Parse(Str(job, "body"));

        internal void Stage(string runId, string sessionId, Dictionary<string, object> entry, int size, double now)
        {
            _staging.Add(Map("run_id", runId, "session_id", sessionId, "event", entry, "created_at", now));
            Count++;
            _bytes += size;
        }

        static Dictionary<string, object> Job(Dictionary<string, object> body, string endpoint, double queued) =>
            Map("id", body["batch_id"], "run_id", body["run_id"], "round_id", body["round_id"], "endpoint", endpoint,
                "body", Stringify(body), "queued_at", queued, "attempts", 0, "next_retry", 0, "blocked", false);

        internal Dictionary<string, object> Seal(Dictionary<string, object> body, string endpoint, bool rejected)
        {
            var first = (Dictionary<string, object>)_staging[0];
            body["session_id"] = first["session_id"];
            body["batch_id"] = _newId();
            var events = new List<object>();
            body["events"] = events;
            int overhead = Bytes(body);
            int eventBytes = 0;
            double queued = Num(first, "created_at");
            foreach (Dictionary<string, object> entry in _staging)
            {
                if (!Equals(entry["run_id"], first["run_id"]) || !Equals(entry["session_id"], first["session_id"]) || events.Count >= BatchEvents) break;
                int size = Bytes(entry["event"]);
                // The empty envelope includes the brackets. Each additional event adds one comma.
                if (overhead + eventBytes + size + events.Count > MaxBodyBytes) break;
                events.Add(entry["event"]);
                eventBytes += size;
                queued = Math.Min(queued, Num(entry, "created_at"));
            }
            if (events.Count == 0 || !HasRoom(0, overhead + events.Count - 1)) return Map();
            var job = Job(body, endpoint, queued);
            job["blocked"] = rejected;
            _jobs.Add(job);
            _staging.RemoveRange(0, events.Count);
            _bytes += BodyBytes(job) - eventBytes;
            return Clone(job);
        }

        internal bool AddComment(Dictionary<string, object> body, string endpoint, string text, double now)
        {
            body["batch_id"] = _newId();
            body["comment"] = Map("comment_id", _newId(), "text", text);
            var job = Job(body, endpoint, now);
            int size = BodyBytes(job);
            if (size > MaxBodyBytes || !HasRoom(1, size)) return false;
            _jobs.Add(job);
            _bytes += size;
            Count++;
            return true;
        }

        internal Dictionary<string, object> Next(string endpoint, double now, Func<string, string, bool> maySend)
        {
            foreach (Dictionary<string, object> job in _jobs)
                if (!Flag(job, "blocked") && Equals(job["endpoint"], endpoint) && now >= Num(job, "next_retry")
                    && maySend(Str(job, "run_id"), Str(job, "round_id"))) return Clone(job);
            return Map();
        }

        Dictionary<string, object> Find(string id)
        {
            foreach (Dictionary<string, object> job in _jobs) if (Str(job, "id") == id) return job;
            return null;
        }
        Dictionary<string, object> Resolve(Dictionary<string, object> view) => Find(Get(view, "id") as string);
        internal Dictionary<string, object> Snapshot(string id) => Clone(Find(id)) ?? Map();

        internal void Attempted(Dictionary<string, object> view, double now)
        {
            var job = Resolve(view);
            if (job == null) return;
            job["attempts"] = (long)Num(job, "attempts") + 1;
            job["next_retry"] = now + 10;
        }

        internal void Postpone(Dictionary<string, object> view, double now, double retryAfter, double jitter)
        {
            var job = Resolve(view);
            if (job == null) return;
            double delay = Math.Min(120, Math.Pow(2, Math.Min(Num(job, "attempts") - 1, 7))) * (0.8 + jitter * 0.4);
            job["next_retry"] = now + Math.Min(Ttl + 1, Math.Max(delay, retryAfter));
        }

        internal string Reject(Dictionary<string, object> view)
        {
            var job = Resolve(view);
            if (job == null) return null;
            foreach (Dictionary<string, object> entry in _jobs)
                if (Equals(entry["run_id"], job["run_id"])) entry["blocked"] = true;
            return Str(job, "run_id");
        }

        internal bool Split(Dictionary<string, object> view, Func<string, bool> isRejected)
        {
            var job = Resolve(view);
            if (job == null || Flag(job, "blocked") || isRejected(Str(job, "run_id"))) return false;
            var body = Body(job);
            var events = Arr(body, "events");
            if (events.Count < 2) return false;
            int middle = events.Count / 2;
            var second = Clone(body);
            body["batch_id"] = _newId();
            body["events"] = events.GetRange(0, middle);
            body.Remove("comment");
            second["batch_id"] = _newId();
            second["events"] = events.GetRange(middle, events.Count - middle);
            var left = Job(body, Str(job, "endpoint"), Num(job, "queued_at"));
            var right = Job(second, Str(job, "endpoint"), Num(job, "queued_at"));
            int leftSize = BodyBytes(left), rightSize = BodyBytes(right);
            int extra = leftSize + rightSize - BodyBytes(job);
            if (leftSize > MaxBodyBytes || rightSize > MaxBodyBytes || !HasRoom(0, extra)) return false;
            int index = _jobs.IndexOf(job);
            _jobs[index] = left;
            _jobs.Insert(index + 1, right);
            _bytes += extra;
            return true;
        }

        internal Dictionary<string, object> Confirm(Dictionary<string, object> view, Dictionary<string, object> receipt)
        {
            if (ReceiptPending) return Map();
            var job = Resolve(view);
            if (job == null) return Map();
            int count = Arr(Body(job), "events").Count;
            if (!PlaytestStoreContract.MatchesReceipt(receipt, Str(job, "id"), count)) return Map();
            _pendingJob = job;
            _previousReceipt = _receipt;
            _pendingCount = count;
            Count -= count;
            _jobs.Remove(job);
            _receipt = Clone(receipt);
            _undoToken = Map("batch_id", job["id"]);
            return _undoToken;
        }

        internal void ReceiptSaved()
        {
            _bytes -= BodyBytes(_pendingJob);
            ResetReceipt();
        }

        internal bool Undo(Dictionary<string, object> token)
        {
            if (!ReceiptPending || token != _undoToken) return false;
            _jobs.Insert(0, _pendingJob);
            _receipt = _previousReceipt;
            Count += _pendingCount;
            ResetReceipt();
            return true;
        }
        internal bool UndoPending() => Undo(_undoToken);
        void ResetReceipt()
        {
            _pendingJob = _previousReceipt = _undoToken = null;
            _pendingCount = 0;
        }

        internal HashSet<string> Expire(double now)
        {
            HashSet<string> expired = null;
            bool Expired(Dictionary<string, object> entry, bool sealedBatch)
            {
                if (now - Num(entry, sealedBatch ? "queued_at" : "created_at") <= Ttl) return false;
                (expired ??= new HashSet<string>()).Add(Str(entry, "run_id"));
                _bytes -= sealedBatch ? BodyBytes(entry) : Bytes(entry["event"]);
                Count -= sealedBatch ? Arr(Body(entry), "events").Count : 1;
                return true;
            }
            _jobs.RemoveAll(j => Expired((Dictionary<string, object>)j, true));
            _staging.RemoveAll(e => Expired((Dictionary<string, object>)e, false));
            return expired;
        }

        internal HashSet<string> PendingRunIds()
        {
            var used = new HashSet<string>();
            if (ReceiptPending) used.Add(Str(_pendingJob, "run_id"));
            foreach (Dictionary<string, object> entry in _staging) used.Add(Str(entry, "run_id"));
            foreach (Dictionary<string, object> job in _jobs) used.Add(Str(job, "run_id"));
            return used;
        }
    }
}
