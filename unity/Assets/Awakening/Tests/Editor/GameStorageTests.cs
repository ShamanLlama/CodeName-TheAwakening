using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Awakening.Core.Json;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Awakening.Core.Session;
using Awakening.Platform;
using NUnit.Framework;

namespace Awakening.Tests.Editor
{
    public class GameStorageTests
    {
        [Test]
        public void UnavailableSaveDirectoryAllowsInMemoryPlay()
        {
            string path = Path.GetTempFileName();
            var storage = new GameStorage();
            try
            {
                storage.Initialize(path);
                Assert.That(storage.Ready, Is.True);
                Assert.That(storage.Writable, Is.False);
                Assert.That(storage.Persist("blocked"), Is.EqualTo(-1));
                Assert.That(storage.Download("export", "run.json"), Is.Null);
                Assert.That(File.ReadAllBytes(path), Is.Empty);
            }
            finally
            {
                storage.Dispose();
                File.Delete(path);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TitleScaleProtectsUnreadableSaveBeforeBegin(bool preventBackup)
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-recovery-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            try
            {
                storage.Initialize(directory);
                byte[] original = { 123, 34, 255, 0 };
                File.WriteAllBytes(storage.FilePath, original);
                string recovery = storage.FilePath + ".recovery";
                if (preventBackup) Directory.CreateDirectory(recovery);
                var (save, blocked, notice) = storage.LoadSave(() => SaveData.DefaultSave());
                Assert.That(blocked, Is.EqualTo(preventBackup));
                Assert.That(notice, Is.Not.Empty);
                var session = new GameSession(save, null, storage.Now,
                    data => storage.Persist(SaveData.EncodeSave(data)), blocked: blocked);
                session.SetUiScale(1.6);
                Assert.That(File.ReadAllBytes(preventBackup ? storage.FilePath : recovery), Is.EqualTo(original));
                if (preventBackup)
                {
                    Assert.That(storage.Persist("overwrite"), Is.EqualTo(-1));
                    Assert.That(storage.Generation, Is.Zero);
                    Assert.That(File.ReadAllBytes(storage.FilePath), Is.EqualTo(original));
                }
                else Assert.That(SaveData.DecodeSave(storage.LoadRaw()).Settings.UiScale, Is.EqualTo(1.6));
            }
            finally
            {
                storage.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void InaccessibleSavePathIsNotANewGame()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-path-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            try
            {
                storage.Initialize(directory);
                Assert.That(storage.LoadRaw(), Is.Null);
                Directory.CreateDirectory(storage.FilePath);
                var (_, blocked, notice) = storage.LoadSave(SaveData.DefaultSave);
                Assert.That(blocked, Is.True);
                Assert.That(notice, Is.Not.Empty);
                Directory.Delete(storage.FilePath);
                Assert.That(storage.Persist("overwrite"), Is.EqualTo(-1));
                Assert.That(File.Exists(storage.FilePath), Is.False);
            }
            finally
            {
                storage.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void InvalidUtf8InsideAJsonStringStillRequiresRecovery()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-encoding-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            try
            {
                storage.Initialize(directory);
                var old = SaveData.DefaultSave();
                old.Settings.Hints.Add("~");
                byte[] bytes = Encoding.UTF8.GetBytes(SaveData.EncodeSave(old));
                bytes[Array.IndexOf(bytes, (byte)'~')] = 0xff;
                File.WriteAllBytes(storage.FilePath, bytes);
                var (_, blocked, notice) = storage.LoadSave(SaveData.DefaultSave);
                Assert.That(blocked, Is.False);
                Assert.That(notice, Is.Not.Empty);
                Assert.That(storage.Persist(SaveData.EncodeSave(SaveData.DefaultSave())), Is.Positive);
                Assert.That(File.ReadAllBytes(storage.FilePath + ".recovery"), Is.EqualTo(bytes));
            }
            finally
            {
                storage.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void SavePreservesEscapedSurrogatesAndValidUnicode()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-unicode-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            try
            {
                storage.Initialize(directory);
                var original = SaveData.DefaultSave();
                original.Settings.Hints.Add("ñ\U0001F30A\uFFFD");
                string raw = SaveData.EncodeSave(original);
                File.WriteAllText(storage.FilePath, raw, new UTF8Encoding(true));
                Assert.That(storage.LoadRaw(), Is.EqualTo(raw));
                original.Settings.Hints.Add("\uD800x\uDC00");
                int generation = storage.Persist(SaveData.EncodeSave(original));
                Assert.That(generation, Is.Positive);
                Assert.That(storage.SavedGeneration, Is.EqualTo(generation));
                Assert.That(SaveData.DecodeSave(storage.LoadRaw()).Settings.Hints, Is.EqualTo(original.Settings.Hints));
            }
            finally
            {
                storage.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void ReturningToTitleKeepsTheLastDurableRunAfterAWriteFailure()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-return-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            var reopened = new GameStorage();
            try
            {
                storage.Initialize(directory);
                var session = new GameSession(SaveData.DefaultSave(), null, storage.Now,
                    save => storage.Persist(SaveData.EncodeSave(save)));
                session.Begin("normal", "archive");
                session.Place("africa");
                session.ShowStart();
                string original = storage.LoadRaw();
                var saved = SaveData.DecodeSave(original);
                Assert.That(saved.State.Seed, Is.EqualTo("archive"));
                Assert.That(saved.State.Regions["africa"].Population.Followers, Is.GreaterThan(0));
                session.ShowGame();
                // Block only the next temporary write. The previous save must survive.
                Directory.CreateDirectory(TemporaryPath(storage.FilePath));
                session.SetUiScale(1.6);
                Assert.That(storage.Failed && session.Blocked, Is.True);
                Assert.That(session.StorageNotice, Is.Not.Empty);
                session.ShowStart();
                Assert.That(session.State.Seed, Is.EqualTo("archive"));
                storage.Dispose();
                reopened.Initialize(directory);
                Assert.That(reopened.LoadRaw(), Is.EqualTo(original));
            }
            finally
            {
                storage.Dispose();
                reopened.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RetiredBackupPreservesTheOriginalRunWithoutPlaytestRecords(bool preventBackup)
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-retire-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            try
            {
                storage.Initialize(directory);
                var original = SaveData.DefaultSave();
                original.State = GameEngine.CreateGameState("normal", "retired-seed");
                original.State.Ruleset = "alignment-9";
                original.Settings.Hints.Add("\uD800");
                original.Playtest = new System.Collections.Generic.Dictionary<string, object> { ["private"] = "unsent" };
                string raw = SaveData.EncodeSave(original);
                Assert.That(storage.Persist(raw), Is.Positive);
                string backup = storage.FilePath + ".retired.json";
                if (preventBackup) Directory.CreateDirectory(backup);
                var (save, blocked, notice) = storage.LoadSave(SaveData.DefaultSave);
                Assert.That(blocked, Is.EqualTo(preventBackup));
                Assert.That(notice, Is.Not.Empty);
                Assert.That(save.Playtest, Is.Not.Null, "only the backup is redacted");
                if (preventBackup)
                {
                    Assert.That(storage.Persist("overwrite"), Is.EqualTo(-1));
                    Assert.That(storage.LoadRaw(), Is.EqualTo(raw));
                    return;
                }
                Assert.That(storage.LoadRaw(), Is.EqualTo(raw));
                string copy = File.ReadAllText(backup);
                original.Playtest = null;
                Assert.That(JsonReader.Parse(copy), Is.EqualTo(JsonReader.Parse(SaveData.EncodeSave(original))));
            }
            finally
            {
                storage.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        static string TemporaryPath(string path)
        {
            string marker = Path.Combine(path + ".lock", "owner.json");
            var owner = (Dictionary<string, object>)JsonReader.Parse(File.ReadAllText(marker));
            return path + "." + owner["token"] + ".tmp";
        }

#if UNITY_EDITOR_LINUX || UNITY_EDITOR_WIN
        [Test]
        public void InterruptedWriterWithRecycledPidKeepsOnlyTheCommittedSaveAndLegacyFiles()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-crash-" + Guid.NewGuid().ToString("N"));
            var first = new GameStorage();
            var reopened = new GameStorage();
            try
            {
                first.Initialize(directory);
                string file = first.FilePath;
                string legacy = file + ".tmp";
                File.WriteAllText(legacy, "legacy");
                Assert.That(first.Persist("committed"), Is.Positive);
                Assert.That(File.ReadAllText(legacy), Is.EqualTo("legacy"));
                string owner = Path.Combine(file + ".lock", "owner.json");
                string marker = File.ReadAllText(owner);
                string temporary = TemporaryPath(file);
                first.Dispose();

                // Recreate the files left by a kill before replacement, with our live PID.
                Directory.CreateDirectory(file + ".lock");
                File.WriteAllText(owner, marker);
                File.WriteAllText(temporary, "uncommitted");
                reopened.Initialize(directory);
                Assert.That(reopened.Writable, Is.True);
                Assert.That(reopened.LoadRaw(), Is.EqualTo("committed"));
                Assert.That(File.Exists(temporary), Is.False);
                Assert.That(reopened.Persist("next"), Is.Positive);
                Assert.That(File.ReadAllText(legacy), Is.EqualTo("legacy"));
            }
            finally
            {
                first.Dispose();
                reopened.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

#endif
        [TestCase("live")]
        [TestCase("incomplete")]
        [TestCase("unreadable")]
        [TestCase("unknown")]
        public void NeverReclaimAnUnverifiedOwner(string kind)
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-marker-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            try
            {
                using var process = Process.GetCurrentProcess();
                string marker = Directory.CreateDirectory(Path.Combine(directory, "save-v2.json.lock")).FullName;
                string owner = Path.Combine(marker, "owner.json");
                string raw = kind switch
                {
                    "live" => "{\"token\":\"legacy\",\"pid\":" + process.Id + "}",
                    "incomplete" => "{\"pid\":2147483647}",
                    "unknown" => "{\"pid\":2147483647,\"token\":\"old\",\"writer\":2}",
                    _ => "{",
                };
                File.WriteAllText(owner, raw);
                storage.Initialize(directory);
                Assert.That(storage.Writable, Is.False);
                Assert.That(storage.Persist("overwrite"), Is.EqualTo(-1));
                storage.Dispose();
                Assert.That(File.ReadAllText(owner), Is.EqualTo(raw));
            }
            finally
            {
                storage.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

#if UNITY_EDITOR_LINUX
        [Test]
        public void ReplacingTheLockedFileDoesNotEvictALiveWriter()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-inode-" + Guid.NewGuid().ToString("N"));
            var first = new GameStorage();
            var other = new GameStorage();
            try
            {
                first.Initialize(directory);
                File.Delete(first.FilePath + ".writer");
                other.Initialize(directory);
                Assert.That(other.Writable, Is.False);
                Assert.That(first.Persist("original"), Is.Positive);
                Assert.That(first.LoadRaw(), Is.EqualTo("original"));
            }
            finally
            {
                first.Dispose();
                other.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
#endif

        [Test]
        public void ConcurrentNativeOpensGrantExactlyOneLease()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-race-" + Guid.NewGuid().ToString("N"));
            var first = new GameStorage();
            var second = new GameStorage();
            using var start = new Barrier(2);
            try
            {
#if UNITY_EDITOR_LINUX || UNITY_EDITOR_WIN
                // Race while reclaiming an abandoned lease from an older version.
                string marker = Directory.CreateDirectory(Path.Combine(directory, "save-v2.json.lock")).FullName;
                File.WriteAllText(Path.Combine(marker, "owner.json"), "{\"pid\":2147483647,\"token\":\"old\"}");
#endif
                void Open(GameStorage storage)
                {
                    if (!start.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException();
                    storage.Initialize(directory);
                }
                var worker = Task.Run(() => Open(first));
                Open(second);
                worker.GetAwaiter().GetResult();
                Assert.That(first.Writable, Is.Not.EqualTo(second.Writable));
                var owner = first.Writable ? first : second;
                var other = first.Writable ? second : first;
                Assert.That(owner.Persist("owner"), Is.Positive);
                Assert.That(other.Persist("other"), Is.EqualTo(-1));
                Assert.That(owner.LoadRaw(), Is.EqualTo("owner"));
            }
            finally
            {
                first.Dispose();
                second.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void LegacyOwnerChangeStopsWritesAndPreservesTheOtherMarker()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-owner-" + Guid.NewGuid().ToString("N"));
            var storage = new GameStorage();
            try
            {
                storage.Initialize(directory);
                Assert.That(storage.Persist("original"), Is.Positive);
                string marker = Path.Combine(storage.FilePath + ".lock", "owner.json");
                File.WriteAllText(marker, "{\"token\":\"legacy\"}");
                Assert.That(storage.Persist("replacement"), Is.EqualTo(-1));
                Assert.That(storage.Failed, Is.True);
                Assert.That(storage.LoadRaw(), Is.EqualTo("original"));
                storage.Dispose();
                Assert.That(File.Exists(marker), Is.True);
            }
            finally
            {
                storage.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void SecondNativeWindowCannotWriteTheSameSave()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-lock-" + Guid.NewGuid().ToString("N"));
            var first = new GameStorage();
            var second = new GameStorage();
            var recovered = new GameStorage();
            try
            {
                first.Initialize(directory);
                second.Initialize(directory);
                Assert.That(first.Ready && second.Ready, Is.True);
                Assert.That(first.Writable, Is.True, "one writer per save");
                Assert.That(second.Writable, Is.False);
                string envelope = SaveData.EncodeSave(SaveData.DefaultSave());
                Assert.That(second.Persist(envelope), Is.EqualTo(-1), "second window cannot save");
                int generation = first.Persist(envelope);
                Assert.That(generation, Is.GreaterThan(0), "owner can save");
                Assert.That(first.SavedGeneration, Is.EqualTo(generation), "native save is durable before acknowledgement");
                Assert.That(File.ReadAllText(first.FilePath), Is.EqualTo(envelope));
                Assert.That(first.Persist(null), Is.EqualTo(-1));
                Assert.That(first.Persist(""), Is.EqualTo(-1));
                Assert.That(first.Generation, Is.EqualTo(generation));
                Assert.That(first.LoadRaw(), Is.EqualTo(envelope));
                second.Dispose();
                Assert.That(Directory.Exists(first.FilePath + ".lock"), Is.True, "non-owner cannot release the owner's lease");
                Assert.That(first.Persist(envelope), Is.GreaterThan(generation));
                first.Dispose();
                recovered.Initialize(directory);
                Assert.That(recovered.Writable, Is.True, "closing the owner releases the save");
                Assert.That(recovered.LoadRaw(), Is.EqualTo(envelope));
                Assert.That(recovered.Persist(envelope), Is.GreaterThan(0));
            }
            finally
            {
                first.Dispose();
                second.Dispose();
                recovered.Dispose();
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }
    }
}
