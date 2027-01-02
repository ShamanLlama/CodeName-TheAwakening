using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Awakening.Core.Json;
using static Awakening.Core.Playtest.PlaytestCapture;
using static Awakening.Core.Playtest.PlaytestJson;

namespace Awakening.Core.Playtest
{
    /// <summary>Read-only checks for a v1 save. Never normalizes a stored batch or alters consent.
    /// Queue totals are usable only when the entire record passes validation.</summary>
    internal static class PlaytestStoreContract
    {
        static readonly string[] StoredAdapters = { "awakening-1", "awakening-2", "awakening-3", "awakening-4", "awakening-5", "awakening-6", "awakening-7", "awakening-8", Adapter };
        static readonly string[] ExpiryFormats =
        {
            "yyyy-MM-dd'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", "yyyy-MM-dd HH:mm:ss.FFFFFFF'Z'"
        };
        static readonly string[] ContextIds = { "run_id", "round_id", "tester_id", "build_id", "collection_id" };
        static readonly string[] ContextFields = { "adapter", "schema_version", "participation_version", "coverage" };

        // A save may carry local extensions. Only the agreed context travels in a new batch.
        internal static Dictionary<string, object> BatchContext(Dictionary<string, object> run)
        {
            var context = Obj(run, "context");
            var body = Map();
            foreach (string key in ContextIds) body[key] = context[key];
            foreach (string key in ContextFields) body[key] = context[key];
            return body;
        }

        internal static bool Validate(object value, bool debugBuild, out int count, out int bytes)
        {
            count = bytes = 0;
            if (!(value is Dictionary<string, object> store)) return false;
            if (store.Count == 0) return true;
            if (!Integer(Get(store, "version"), 1) || Num(store, "version") != 1) return false;
            foreach (string key in new[] { "choices", "testers", "runs", "receipt" })
                if (!(Get(store, key) is Dictionary<string, object> map) || map.Count > 64) return false;
            var runs = Obj(store, "runs");
            var testers = Obj(store, "testers");
            var receipt = Obj(store, "receipt");
            // Older builds saved the entire receipt, including any extra metadata.
            if (receipt.Count != 0 && !ValidReceipt(receipt, 64)) return false;
            if (!(Get(store, "active") is string active) || (active != "" && !runs.ContainsKey(active))
                || !(Get(store, "signature") is string) || !Integer(Get(store, "losses"))) return false;
            foreach (var tester in testers) if (!ValidId(tester.Key) || !ValidId(tester.Value)) return false;
            foreach (var choice in Obj(store, "choices")) if (!ValidId(choice.Key) || !(choice.Value is bool)) return false;
            foreach (var pair in runs)
                if (!(pair.Value is Dictionary<string, object> run) || !ValidRun(pair.Key, run, testers, debugBuild)) return false;

            if (!(Get(store, "staging") is List<object> staging) || !(Get(store, "jobs") is List<object> jobs)
                || staging.Count > MaxEvents || jobs.Count > MaxEvents - staging.Count) return false;
            count = staging.Count;
            foreach (object item in staging)
            {
                if (!(item is Dictionary<string, object> entry) || !(Get(entry, "run_id") is string id)
                    || !runs.ContainsKey(id) || !ValidId(Get(entry, "session_id")) || !Number(Get(entry, "created_at"))) return false;
                var run = Obj(runs, id);
                if (!ValidQueuedEvent(Get(entry, "event"), run)) return false;
                bytes += Bytes(entry["event"]);
                if (bytes > MaxBytes) return false;
            }
            var batchIds = new HashSet<string>();
            foreach (object item in jobs)
            {
                if (!(item is Dictionary<string, object> job) || !(Get(job, "run_id") is string id)
                    || !runs.ContainsKey(id) || !ValidJob(job, Obj(runs, id), out int events, out int length)
                    || !batchIds.Add(Str(job, "id"))) return false;
                count += events;
                bytes += length;
                if (count > MaxEvents || bytes > MaxBytes) return false;
            }
            return true;
        }

        static bool ValidRun(string id, Dictionary<string, object> run, Dictionary<string, object> testers, bool debugBuild)
        {
            if (!(Get(run, "context") is Dictionary<string, object> context)
                || !(Get(run, "clock") is Dictionary<string, object> clock) || !PlaytestEventContract.ValidClock(clock)
                || !ValidId(Get(run, "session_id")) || !Integer(Get(run, "sequence"), MaxSequence)
                || !Integer(Get(run, "sessions"), MaxSessions) || Num(run, "sessions") < 1
                || !Integer(Get(run, "comments"), 10) || !ValidEndpoint(Get(run, "endpoint"), debugBuild)) return false;
            if (!(Get(run, "closed") is bool closed) || !(Get(run, "stopped") is bool)
                || (run.TryGetValue("rejected", out object rejected) && !(rejected is bool))
                || !(Get(run, "seen") is Dictionary<string, object>) || !(Get(run, "last_event") is Dictionary<string, object> last)
                || !(Get(run, "last_session_id") is string session)) return false;
            foreach (string key in ContextIds) if (!ValidId(Get(context, key))) return false;
            if (!Equals(Get(testers, Str(context, "round_id")), context["tester_id"]) || !Equals(context["run_id"], id)
                || !Equals(Get(context, "schema_version"), "1.0") || !JsonFields.OneOf(Get(context, "adapter"), StoredAdapters)
                || !Equals(Get(context, "participation_version"), "playtests-v1")
                || !(Equals(Get(context, "coverage"), "from_start") || Equals(Get(context, "coverage"), "partial"))) return false;

            if (last.Count == 0) return !closed && Num(run, "sequence") == 0 && session.Length == 0;
            if (!ValidId(session) || !PlaytestEventContract.ValidEvent(last, Str(context, "adapter"))
                || Num(last, "sequence") != Num(run, "sequence")) return false;
            return closed == (Equals(last["type"], "run_finished") || Equals(last["type"], "run_abandoned"));
        }

        static bool ValidQueuedEvent(object entry, Dictionary<string, object> run)
        {
            return PlaytestEventContract.ValidEvent(entry, Str(Obj(run, "context"), "adapter"))
                && Num((Dictionary<string, object>)entry, "sequence") <= Num(run, "sequence");
        }

        static bool ValidJob(Dictionary<string, object> job, Dictionary<string, object> run, out int count, out int bytes)
        {
            count = bytes = 0;
            var context = Obj(run, "context");
            if (!ValidId(Get(job, "id")) || !Equals(Get(job, "endpoint"), run["endpoint"])
                || !Equals(Get(job, "round_id"), context["round_id"]) || !Number(Get(job, "queued_at"))
                || !Integer(Get(job, "attempts")) || !Number(Get(job, "next_retry")) || !(Get(job, "blocked") is bool)
                || !(Get(job, "body") is string text)) return false;
            bytes = Encoding.UTF8.GetByteCount(text);
            if (bytes > MaxBodyBytes || !JsonReader.TryParse(text, out object parsed) || !(parsed is Dictionary<string, object> body)
                || !(Get(body, "events") is List<object> events) || events.Count == 0 || events.Count > 64
                || !Equals(Get(body, "batch_id"), job["id"]) || !ValidId(Get(body, "session_id"))) return false;
            // Routing uses the job metadata. The transport sends the original body verbatim.
            foreach (string key in ContextIds) if (!Equals(Get(body, key), context[key])) return false;
            foreach (string key in ContextFields) if (!Equals(Get(body, key), context[key])) return false;
            foreach (object entry in events) if (!ValidQueuedEvent(entry, run)) return false;
            count = events.Count;
            if (!body.TryGetValue("comment", out object value)) return true;
            var terminal = (Dictionary<string, object>)events[events.Count - 1];
            var last = Obj(run, "last_event");
            return Flag(run, "closed") && Equals(body["session_id"], run["last_session_id"])
                && Equals(terminal["event_id"], last["event_id"]) && Equals(terminal["type"], last["type"])
                && Num(terminal, "sequence") == Num(last, "sequence")
                && value is Dictionary<string, object> comment && ValidId(Get(comment, "comment_id"))
                && Get(comment, "text") is string message && ValidText(message, 1000) && StripEdges(message).Length != 0;
        }

        internal static bool MatchesReceipt(Dictionary<string, object> receipt, string batchId, int eventLimit) =>
            receipt != null && receipt.Count == 5 && Equals(Get(receipt, "batch_id"), batchId) && ValidReceipt(receipt, eventLimit);

        static bool ValidReceipt(Dictionary<string, object> receipt, int eventLimit)
        {
            if (!ValidId(Get(receipt, "batch_id")) || !ValidId(Get(receipt, "receipt_id"))
                || !(Get(receipt, "accepted_comment") is bool) || !Integer(Get(receipt, "accepted_events"), eventLimit)
                || !(Get(receipt, "run_expires_at") is string expires)) return false;
            return DateTimeOffset.TryParseExact(expires, ExpiryFormats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
                && date.ToUnixTimeSeconds() > 0;
        }
    }
}
