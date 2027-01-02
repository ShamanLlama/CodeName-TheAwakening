using System;
using System.Collections.Generic;
using System.IO;
using Awakening.Core.Dev;
using Awakening.Core.Json;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Xunit;

namespace Awakening.Core.Tests
{
    public class SaveTests
    {
        static string Envelope(GameState state)
        {
            var save = SaveData.DefaultSave(); save.State = state;
            return SaveData.EncodeSave(save);
        }
        [Theory]
        [InlineData("null")]
        [InlineData("7")]
        [InlineData("[]")]
        [InlineData("{\"endings\":{},\"talents\":\"martyrs\"}")]
        public void ADamagedRecordNeverCostsTheSave(string annals)
        {
            string raw = Envelope(GameEngine.CreateGameState("normal", "annals"));
            Assert.Equal(0, SaveData.DecodeSave(raw).Annals.EndingCount);
            var save = SaveData.DecodeSave(raw.Insert(1, "\"annals\":" + annals + ","));
            Assert.Equal("annals", save.State.Seed);
            Assert.Equal(0, save.Annals.EndingCount);
        }
        [Fact]
        public void ARecordKeepsItsValidEntriesAndIgnoresRepeats()
        {
            string raw = Envelope(null).Insert(1, "\"annals\":{\"endings\":[\"deadline\",3,\"deadline\",null,\"a_future_ending\"],\"talents\":[\"martyrs\",{}]},");
            var save = SaveData.DecodeSave(SaveData.EncodeSave(SaveData.DecodeSave(raw)));
            Assert.Equal(1, save.Annals.EndingCount);
            Assert.True(save.Annals.HasEnding("deadline") && save.Annals.HasEnding("a_future_ending") && save.Annals.HasTalent("martyrs"));
        }
        [Fact]
        public void RetiringAnOldRunKeepsTheRecord()
        {
            string raw = Envelope(EngineTests.Start()).Replace(Balance.Ruleset, "alignment-5").Insert(1, "\"annals\":{\"endings\":[\"deadline\"]},");
            var save = SaveData.DecodeSave(raw);
            Assert.Null(save.State);
            Assert.True(save.Annals.HasEnding("deadline"));
        }
        [Fact]
        public void AwarenessLossSurvivesReload()
        {
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "x"), "africa").State; s.Awareness = 99.99;
            var lost = GameEngine.AdvanceSimulation(s, 1);
            Assert.Equal("lost", lost.Status); Assert.True(lost.ElapsedMonths < Balance.Deadline);
            var decoded = SaveData.DecodeSave(Envelope(lost)); Assert.NotNull(decoded);
            GoldenTraces.RequireEqual(GameStateJson.ToJson(lost), GameStateJson.ToJson(decoded.State));
        }
        [Fact]
        public void RejectsCorruptAndImpossibleSaves()
        {
            Assert.Null(SaveData.DecodeSave("{not json")); Assert.Null(SaveData.DecodeSave("[]"));
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "x"), "africa").State;
            var created = s.Clone(); created.Regions["africa"].Population.Followers++;
            Assert.Null(SaveData.DecodeSave(Envelope(created)));
            var earlyLoss = s.Clone(); earlyLoss.Status = "lost"; earlyLoss.Speed = 0;
            Assert.Null(SaveData.DecodeSave(Envelope(earlyLoss)));
        }
        [Fact]
        public void ARecordedLossMustMatchItsCause()
        {
            var loss = EngineTests.Start();
            loss.Status = "lost";
            loss.Speed = 0;
            loss.ElapsedMonths = Balance.Deadline;
            loss.ResultCode = "world_awareness";
            Assert.Null(SaveData.DecodeSave(Envelope(loss)));
            loss.ResultCode = "deadline";
            Assert.NotNull(SaveData.DecodeSave(Envelope(loss)));

            // Discovery takes precedence even on the final month.
            loss.Awareness = 100;
            Assert.Null(SaveData.DecodeSave(Envelope(loss)));
            loss.ResultCode = "world_awareness";
            Assert.NotNull(SaveData.DecodeSave(Envelope(loss)));
            loss.ResultCode = null;
            Assert.NotNull(SaveData.DecodeSave(Envelope(loss)));
        }

        [Fact]
        public void BonusMonthsCannotExceedTheTimeAlreadyPlayedAcrossAllRegions()
        {
            var state = EngineTests.Start();
            var region = state.Regions["africa"];
            Derived.Recruit(region, 400);
            region.Site.Invested = true;
            region.Madness = 100;
            state.Telemetry.QuickenedMonths = Balance.Deadline * GameData.RegionIds.Length;
            Assert.Null(SaveData.DecodeSave(Envelope(state)));

            state.Telemetry.QuickenedMonths = 0;
            var next = GameEngine.AdvanceSimulation(state, 1);
            Assert.Equal(1, SaveData.DecodeSave(Envelope(next)).State.Telemetry.QuickenedMonths);
        }

        [Theory]
        [InlineData("alignment-10")]
        [InlineData("alignment-11")]
        [InlineData("alignment-12")]
        [InlineData("alignment-13")]
        public void PreviousLocalRulesResumeWithoutLosingProgress(string previous)
        {
            var state = EngineTests.Start();
            state.Cthulhu().Legacy = true;
            state = GameEngine.AdvanceSimulation(state, 97);
            var original = GameStateJson.ToJson(state);
            state.Ruleset = previous;
            // Before D29 these records had no legacy marker or investigation fields.
            var raw = Envelope(state).Replace(",\"legacy\":true", "");
            Assert.DoesNotContain("\"legacy\"", raw);
            var loaded = SaveData.DecodeSave(raw);
            Assert.Null(loaded.RetiredRuleset);
            GoldenTraces.RequireEqual(original, GameStateJson.ToJson(loaded.State));
            var again = SaveData.DecodeSave(SaveData.EncodeSave(loaded)).State;
            Assert.True(again.Cthulhu().Legacy);
            Assert.False(EngineTests.Start().Cthulhu().Legacy);
        }

        [Fact]
        public void RejectsOutOfRangeCountersButKeepsUnsignedRandomState()
        {
            var state = EngineTests.Start();
            state.RngState = uint.MaxValue;
            var data = GameStateJson.ToJson(state);
            Assert.Equal(uint.MaxValue, GameStateJson.FromJson(data).RngState);
            data["nextLogId"] = 2147483648d;
            Assert.Null(GameStateJson.FromJson(data));
            data["nextLogId"] = state.NextLogId;
            var telemetry = (Dictionary<string, object>)data["telemetry"];
            telemetry["threatsCountered"] = 1.5;
            Assert.Null(GameStateJson.FromJson(data));
            telemetry["threatsCountered"] = 0;
            ((Dictionary<string, object>)telemetry["actions"])["recruit"] = 2147483648d;
            Assert.Null(GameStateJson.FromJson(data));
        }

        [Fact]
        public void TheChronicleMustBeTheContiguousTailOfTheRun()
        {
            var state = EngineTests.Start();
            for (int i = 0; i < 105; i++) Derived.AddLog(state, "entry");
            var loaded = SaveData.DecodeSave(Envelope(state)).State;
            Assert.Equal(100, loaded.Log.Count);
            Derived.AddLog(loaded, "continued");
            Assert.NotNull(SaveData.DecodeSave(Envelope(loaded)));

            loaded.NextLogId++;
            Assert.Null(SaveData.DecodeSave(Envelope(loaded)));
            loaded.NextLogId = 1_000_001;
            for (int i = 0; i < loaded.Log.Count; i++) loaded.Log[i].Id = loaded.NextLogId - loaded.Log.Count + i;
            loaded = SaveData.DecodeSave(Envelope(loaded)).State;
            Derived.AddLog(loaded, "latest");
            Assert.Equal("latest", SaveData.DecodeSave(Envelope(loaded)).State.Log[99].Message);

            loaded.NextLogId = int.MaxValue - 1;
            for (int i = 0; i < loaded.Log.Count; i++) loaded.Log[i].Id = loaded.NextLogId - loaded.Log.Count + i;
            Assert.Null(SaveData.DecodeSave(Envelope(loaded)));
        }

        [Fact]
        public void ImpossibleCountersCannotOverflowOnTheNextActionOrMonth()
        {
            var state = EngineTests.Start();
            state.ActionCounts["recruit"] = int.MaxValue;
            Assert.Null(SaveData.DecodeSave(Envelope(state)));
            state.ActionCounts.Clear();
            state.Telemetry.ThreatsCountered = int.MaxValue;
            Assert.Null(SaveData.DecodeSave(Envelope(state)));
            state.Telemetry.ThreatsCountered = 0;
            state.Telemetry.QuickenedMonths = int.MaxValue;
            Assert.Null(SaveData.DecodeSave(Envelope(state)));
        }

        [Fact]
        public void DecodedIntegersSupportMonthArithmetic()
        {
            var s = GameEngine.AdvanceSimulation(GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("hard", "ints"), "europe").State, 30);
            var decoded = SaveData.DecodeSave(Envelope(s)); Assert.NotNull(decoded);
            Assert.IsType<int>(decoded.State.ElapsedMonths);
            GoldenTraces.RequireEqual(GameStateJson.ToJson(GameEngine.AdvanceSimulation(s, 40)), GameStateJson.ToJson(GameEngine.AdvanceSimulation(decoded.State, 40)));
        }
        [Fact]
        public void FilePayloadRoundTripsAndKeepsARecoveryCopy()
        {
            // File replacement/recovery belongs to Platform. Exercise its codec boundary with
            // real bytes here; Core must neither discard nor rewrite an unreadable payload.
            string path = Path.Combine(Path.GetTempPath(), "awakening-save-" + Guid.NewGuid().ToString("N") + ".json");
            string recovery = path + ".recovery";
            try
            {
                var save = SaveData.DefaultSave(); save.State = GameEngine.CreateGameState("easy", "file");
                File.WriteAllText(path, SaveData.EncodeSave(save));
                var loaded = SaveData.DecodeSave(File.ReadAllText(path)); Assert.NotNull(loaded);
                GoldenTraces.RequireEqual(GameStateJson.ToJson(save.State), GameStateJson.ToJson(loaded.State));
                File.WriteAllText(path, "{broken");
                Assert.Null(SaveData.DecodeSave(File.ReadAllText(path)));
                File.Copy(path, recovery); Assert.Equal("{broken", File.ReadAllText(recovery));
                File.Delete(path); Assert.False(File.Exists(path)); Assert.Null(SaveData.DefaultSave().State);
            }
            finally { File.Delete(path); File.Delete(recovery); }
        }
        [Fact]
        public void RetiredRulesetRunIsDroppedButTheSaveIsKept()
        {
            var s = GameEngine.PlaceStartingFoothold(GameEngine.CreateGameState("normal", "old"), "africa").State;
            s.Ruleset = "alignment-1";
            var save = SaveData.DefaultSave(); save.State = s; save.Settings.Volume = 70; save.TutorialComplete = true;
            var decoded = SaveData.DecodeSave(SaveData.EncodeSave(save)); Assert.NotNull(decoded); Assert.Null(decoded.State);
            Assert.Equal(70, decoded.Settings.Volume); Assert.True(decoded.TutorialComplete);
            string notice = SaveData.TakeRetiredNotice(decoded);
            Assert.Contains("alignment-1", notice); Assert.Contains(Balance.Ruleset, notice);
            Assert.Null(decoded.RetiredRuleset); Assert.Equal("", SaveData.TakeRetiredNotice(decoded));
            Assert.DoesNotContain("retiredRuleset", SaveData.EncodeSave(decoded));
            foreach (string older in new[] { "alignment-2", "alignment-3", "alignment-4" })
            {
                s.Ruleset = older;
                var previous = SaveData.DecodeSave(SaveData.EncodeSave(save)); Assert.NotNull(previous); Assert.Null(previous.State);
                Assert.Contains(older, SaveData.TakeRetiredNotice(previous));
            }
            s.Ruleset = "unknown-9";
            Assert.Null(SaveData.DecodeSave(SaveData.EncodeSave(save)));
        }
        [Fact]
        public void RealGodotAlignment3SaveRetiresItsRunAndKeepsSettings()
        {
            // Emitted by Godot 4.7.2 under alignment-3: Playthrough.play("early", "resume", 60), saved with
            // JSON.stringify(SaveData.default_save()). alignment-5 cannot continue it, like alignment-2 runs before it.
            string path = Path.Combine(GoldenTests.RepoRoot, "core-tests", "Tests", "Fixtures", "godot-save-continuation.json");
            var fixture = (Dictionary<string, object>)JsonReader.Parse(File.ReadAllText(path));
            var decoded = SaveData.DecodeSave((string)fixture["save"]);
            Assert.NotNull(decoded);
            Assert.Null(decoded.State);
            Assert.Equal(33.5, decoded.Settings.Volume);
            Assert.Equal(1.3, decoded.Settings.UiScale);
            Assert.True(decoded.Settings.ReducedMotion);
            Assert.Equal(new[] { "first-site" }, decoded.Settings.Hints);
            Assert.Equal("Your unfinished run used older rules (alignment-3) and cannot continue under alignment-14. Settings and playtest records are kept; start a new run.",
                SaveData.TakeRetiredNotice(decoded));
        }
        [Fact]
        public void NewPlayersStartWithSoundOnAndSavedChoiceIsKept()
        {
            Assert.False(SaveData.DefaultSave().Settings.Muted);
            const string muted = "{\"version\":2,\"state\":null,\"settings\":{\"muted\":true,\"volume\":40},\"tutorialComplete\":false,\"lastResult\":null}";
            Assert.True(SaveData.DecodeSave(muted).Settings.Muted);
        }
        [Fact]
        public void OlderSettingsGainIndependentInterfaceDefaults()
        {
            const string old = "{\"version\":2,\"state\":null,\"settings\":{\"muted\":true,\"volume\":40},\"tutorialComplete\":false,\"lastResult\":null}";
            var save = SaveData.DecodeSave(old); Assert.NotNull(save);
            Assert.Equal(1.0, save.Settings.UiScale); Assert.False(save.Settings.ReducedMotion); Assert.Empty(save.Settings.Hints);
            var copy = SaveData.WithDefaultSettings(save.Settings); copy.Hints.Add("first-site"); Assert.Empty(save.Settings.Hints);
            Assert.NotNull(SaveData.DecodeSave(SaveData.EncodeSave(save)));
        }
        [Fact]
        public void CaptureObjectRemainsVerbatimThroughRetirementAndResaving()
        {
            const string capture = "{ \"adapter\": \"awakening-2\",\"events\": [1.00, 2e-4, {\"text\":\"ñ \\u0061\"}],\"future\":true }";
            string raw = "{\"version\":2,\"state\":{\"ruleset\":\"alignment-2\"},\"settings\":{\"muted\":false,\"volume\":70},\"tutorialComplete\":true,\"playtest\":" + capture + "}";
            var save = SaveData.DecodeSave(raw); Assert.NotNull(save); Assert.IsType<Dictionary<string, object>>(save.Playtest);
            SaveData.TakeRetiredNotice(save); save.Settings.Volume = 25;
            string encoded = SaveData.EncodeSave(save); Assert.Contains("\"playtest\":" + capture, encoded);
            var restored = SaveData.DecodeSave(encoded); Assert.NotNull(restored);
            GoldenTraces.RequireEqual(save.Playtest, restored.Playtest);
            ((Dictionary<string, object>)save.Playtest)["future"] = false;
            Assert.False((bool)((Dictionary<string, object>)SaveData.DecodeSave(SaveData.EncodeSave(save)).Playtest)["future"]);
        }
    }
}
