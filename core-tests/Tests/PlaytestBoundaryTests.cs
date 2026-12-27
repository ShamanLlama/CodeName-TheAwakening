using System.Collections.Generic;
using Awakening.Core.Json;
using Awakening.Core.Playtest;
using Xunit;
using static Awakening.Core.Tests.PlaytestTestSupport;

namespace Awakening.Core.Tests
{
    public class PlaytestBoundaryTests
    {
        [Fact]
        public void QueueSnapshotsKeepOriginalKeyOrderAndIsolateEveryBranch()
        {
            var r = new Rig(); r.Start();
            var job = r.Capture.SealBatch();
            r.Capture.EmitEvent("time_checkpoint", M("reason", "periodic"), r.State);
            var prior = Receipt(job);
            prior["batch_id"] = PlaytestCapture.Identifier();
            var record = M("receipt", prior, "local", "keep", "jobs", null);
            foreach (var pair in Saved(r.Capture, r.State))
                if (pair.Key != "receipt") record[pair.Key] = pair.Value;
            string original = JsonWriter.Write(record);

            r.Capture.Configure(Configuration(), record);
            Assert.True(r.Capture.Restore());
            Assert.Equal(original, JsonWriter.Write(record));
            Assert.Equal(original, JsonWriter.Write(r.Capture.Snapshot()));
            A(record, "jobs").Clear();
            A(record, "staging").Clear();
            prior.Clear();
            var snapshot = r.Capture.Data;
            Item(snapshot, "jobs", 0)["body"] = "{}";
            O(Item(snapshot, "staging", 0), "event").Clear();
            O(snapshot, "receipt").Clear();
            var undo = r.Capture.ConfirmJob(job, Receipt(job));
            Assert.NotEmpty(undo);
            Assert.Equal(job["id"], O(r.Capture.Data, "receipt")["batch_id"]);
            r.Capture.UndoConfirmation(undo);
            Assert.Equal(original, JsonWriter.Write(r.Capture.Snapshot()));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void SealingOlderStagingUsesItsOwnRoundAndConsent(bool accepted)
        {
            var r = new Rig(); r.Start();
            var previous = Saved(r.Capture, r.State);
            string round = (string)Configuration()["round_id"];
            O(previous, "choices")[round] = accepted;
            var options = Configuration();
            options["round_id"] = PlaytestCapture.Identifier();
            r.Capture.Configure(options, previous);
            Assert.True(r.Capture.Accept());
            r.Start();
            var old = r.Capture.SealBatch();
            var current = r.Capture.SealBatch();
            Assert.Equal(round, Body(old)["round_id"]);
            Assert.Equal(options["round_id"], Body(current)["round_id"]);
            Assert.Equal((accepted ? old : current)["body"], r.Capture.NextJob()["body"]);
            Assert.True(PlaytestCapture.ValidStore(r.Capture.Snapshot()));
        }

        [Fact]
        public void PublicViewsCannotChangeConsentOrTheBodyThatWillBeSent()
        {
            var r = new Rig(); r.Start();
            var job = r.Capture.SealBatch();
            string id = (string)job["id"], body = (string)job["body"];
            job["body"] = "{}";
            r.Capture.FindJob(id)["endpoint"] = "changed";
            r.Capture.NextJob()["blocked"] = true;
            r.Capture.Config["enabled"] = false;
            O(r.Capture.Data, "choices").Clear();
            O(r.Capture.Active(), "context")["round_id"] = "changed";
            r.Send();
            Assert.Equal(body, Assert.Single(r.Transport.Sent).Body);
            Assert.True(PlaytestCapture.ValidStore(Saved(r.Capture, r.State)));
        }

        [Fact]
        public void InspectingASnapshotWithoutStateDoesNotEraseResumeSignature()
        {
            var r = new Rig(); r.Start();
            var saved = (Dictionary<string, object>)r.Capture.Snapshot();
            r.Capture.Configure(Configuration(), saved);
            Assert.True(r.Capture.Restore());
            r.Capture.Resume(r.State);
            Assert.Equal(saved["active"], r.Capture.Data["active"]);
        }

        [Fact]
        public void AnOldJobHandleCannotChangeOrSplitANewerQueue()
        {
            var r = new Rig(); r.Start(); var old = r.Capture.SealBatch();
            r.Capture.Withdraw(); r.Capture.Accept(); r.Start();
            Assert.False(r.Capture.SplitJob(old));
            r.Capture.Reject(old, "stale");
            Assert.True(r.Capture.Capturing());
            Assert.Equal(2, r.Capture.PendingEvents());
        }

        [Fact]
        public void UndoRestoresOnlyTheOriginalStoredJobEvenWhenTheCallerChangesTheToken()
        {
            var r = new Rig(); r.Start(); var job = r.Capture.SealBatch();
            string body = (string)job["body"];
            var undo = r.Capture.ConfirmJob(job, Receipt(job));
            undo["job"] = M("body", "{}");
            undo["receipt"] = M("forged", true);
            r.Capture.UndoConfirmation(undo);
            Assert.Equal(body, r.Capture.NextJob()["body"]);
            Assert.Empty(O(r.Capture.Data, "receipt"));
        }

        [Fact]
        public void LocalContextExtensionsStayInTheSaveAndOutOfNewPosts()
        {
            var r = new Rig(); r.Start();
            r.Capture.EmitEvent("run_abandoned", M("reason", "explicit_abandon"), r.State, "ended");
            var saved = Saved(r.Capture, r.State);
            O(SavedRun(saved), "context")["local_note"] = "device only";
            r.Capture.Configure(Configuration(), saved);
            Assert.True(r.Capture.Restore());
            var job = r.Capture.SealBatch();
            Assert.False(Body(job).ContainsKey("local_note"));
            Assert.True(r.Capture.QueueComment("hello"));
            Assert.False(Body(Item(r.Capture.Data, "jobs", 1)).ContainsKey("local_note"));
            Assert.Equal("device only", O(SavedRun(r.Capture.Data), "context")["local_note"]);
        }

        [Fact]
        public void ACommentCannotSubstituteAnotherEndOrSessionOnReload()
        {
            var r = new Rig(); r.Start();
            r.Capture.EmitEvent("run_abandoned", M("reason", "explicit_abandon"), r.State, "ended");
            Assert.True(r.Capture.QueueComment("hello"));
            var saved = Saved(r.Capture, r.State);
            var job = Item(saved, "jobs", 0);
            var body = Body(job);
            body["session_id"] = PlaytestCapture.Identifier();
            job["body"] = JsonWriter.Write(body);
            Assert.False(PlaytestCapture.ValidStore(saved));
            body["session_id"] = SavedRun(saved)["last_session_id"];
            Item(body, "events", 0)["event_id"] = PlaytestCapture.Identifier();
            job["body"] = JsonWriter.Write(body);
            Assert.False(PlaytestCapture.ValidStore(saved));
        }

        [Fact]
        public void QueueAccountingSurvivesSplitRollbackExpiryAndReload()
        {
            var r = new Rig(); r.Start();
            Assert.True(r.Capture.SplitJob(r.Capture.SealBatch()));
            r.Unix += PlaytestCapture.Ttl;
            r.Start();
            r.Capture.EmitEvent("run_abandoned", M("reason", "explicit_abandon"), r.State, "ended");
            Assert.True(r.Capture.QueueComment("hello"));
            r.Capture.SealBatch();
            var old = r.Capture.NextJob();
            var undo = r.Capture.ConfirmJob(old, Receipt(old));
            Assert.Equal(5, r.Capture.PendingEvents());
            r.Capture.UndoConfirmation(undo);
            Assert.Equal(6, r.Capture.PendingEvents());
            r.Unix++;
            Assert.True(r.Capture.Expire());
            Assert.Equal(4, r.Capture.PendingEvents());
            var saved = Saved(r.Capture, r.State);
            r.Capture.Configure(Configuration(), saved);
            Assert.True(r.Capture.Restore());
            Assert.Equal(4, r.Capture.PendingEvents());
            Assert.Equal(JsonWriter.Write(saved), JsonWriter.Write(r.Capture.Snapshot()));
        }

        [Fact]
        public void PriorReceiptExtensionsSurviveReloadButANewReceiptStillHasFiveFields()
        {
            var r = new Rig(); r.Start(); var job = r.Capture.SealBatch();
            var saved = Saved(r.Capture, r.State);
            var prior = Receipt(job);
            prior["batch_id"] = PlaytestCapture.Identifier();
            prior["extra"] = "legacy";
            saved["receipt"] = prior;
            r.Capture.Configure(Configuration(), saved);
            Assert.True(r.Capture.Restore());
            Assert.Equal("legacy", O(r.Capture.Data, "receipt")["extra"]);
            prior["batch_id"] = job["id"];
            Assert.Empty(r.Capture.ConfirmJob(job, prior));
        }

        [Fact]
        public void TimeOnlyReceiptCannotAcknowledgeAPlaytest()
        {
            var r = new Rig(); r.Start(); var job = r.Capture.SealBatch();
            var receipt = Receipt(job);
            receipt["run_expires_at"] = "12:00:00Z";
            Assert.Empty(r.Capture.ConfirmJob(job, receipt));
            Assert.Equal(2, r.Capture.PendingEvents());
        }

        [Fact]
        public void AnUnknownClockPartitionCannotChangeTheSavedTime()
        {
            var r = new Rig(); r.Start();
            r.Capture.Tick(300, "planning");
            r.Capture.Tick(100, "elapsed");
            r.Capture.Tick(100, "unknown");
            Assert.Equal(300, N(O(r.Capture.Active(), "clock"), "elapsed_ms"));
            Assert.True(PlaytestCapture.ValidStore(Saved(r.Capture, r.State)));
        }

        [Fact]
        public void AStoredReceiptMustBeRecognizableBeforeItCanConfirmDelivery()
        {
            var r = new Rig(); r.Start(); var job = r.Capture.SealBatch();
            var stored = Saved(r.Capture, r.State);
            stored["receipt"] = M("batch_id", job["id"]);
            Assert.False(PlaytestCapture.ValidStore(stored));
            r.Capture.Configure(Configuration(), stored);
            Assert.False(r.Capture.Restore());
            Assert.Same(stored, r.Capture.Snapshot());
        }

        [Fact]
        public void StoredCommentsRequireAnIdentifierAndCompleteBoundedText()
        {
            var r = new Rig(); r.Start();
            r.Capture.EmitEvent("run_abandoned", M("reason", "explicit_abandon"), r.State, "ended");
            Assert.True(r.Capture.QueueComment("Valid 🐙"));
            var saved = Saved(r.Capture, r.State);
            Assert.True(PlaytestCapture.ValidStore(saved));
            var job = Item(saved, "jobs", 0);
            var body = Body(job);
            foreach (var invalid in new object[] { null, "bad", M("text", "missing id"),
                M("comment_id", PlaytestCapture.Identifier(), "text", "  "),
                M("comment_id", PlaytestCapture.Identifier(), "text", "cut\ud83d"),
                M("comment_id", PlaytestCapture.Identifier(), "text", new string('x', 1001)) })
            {
                body["comment"] = invalid;
                job["body"] = JsonWriter.Write(body);
                Assert.False(PlaytestCapture.ValidStore(saved));
            }
        }

        [Fact]
        public void ResumeAtSequenceLimitNeverCreatesAnUnreadableSave()
        {
            var r = new Rig(); r.Start();
            var saved = Saved(r.Capture, r.State);
            var run = SavedRun(saved);
            run["sequence"] = PlaytestCapture.MaxSequence;
            O(run, "last_event")["sequence"] = PlaytestCapture.MaxSequence;
            A(saved, "staging").Clear();
            r.Capture.Configure(Configuration(), saved);
            Assert.True(r.Capture.Restore());
            r.Capture.Resume(r.State);
            Assert.True(PlaytestCapture.ValidStore(Saved(r.Capture, r.State)));
            Assert.NotEqual(saved["active"], r.Capture.Data["active"]);
        }

        [Fact]
        public void StoredRunCannotResumeWithASequenceBehindItsLastEvent()
        {
            var r = new Rig(); r.Start();
            var saved = Saved(r.Capture, r.State);
            SavedRun(saved)["sequence"] = 1;
            Assert.False(PlaytestCapture.ValidStore(saved));
        }
    }
}
