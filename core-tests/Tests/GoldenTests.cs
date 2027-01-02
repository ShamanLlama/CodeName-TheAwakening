using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Awakening.Core.Dev;
using Awakening.Core.Rules;
using Awakening.Core.Save;
using Xunit;

namespace Awakening.Core.Tests
{
    public class GoldenTests
    {
        public static string RepoRoot
        {
            get
            {
                var directory = new DirectoryInfo(AppContext.BaseDirectory);
                while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "core-tests", "golden"))) directory = directory.Parent;
                return directory == null ? throw new DirectoryNotFoundException("Golden fixtures not found") : directory.FullName;
            }
        }
        /// <summary>Traces of the current ruleset, regenerated from the Godot command scripts with GoldenTraces.Regenerate.</summary>
        public static string GoldenDirectory => Path.Combine(RepoRoot, "core-tests", "golden");
        /// <summary>The original Godot oracle, recorded with alignment-3. Kept unchanged as the reference for the port.</summary>
        public static string GodotGoldenDirectory => Path.Combine(RepoRoot, "godot", "tests", "golden");
        public static IEnumerable<object[]> GodotTraces() => Directory.GetFiles(GodotGoldenDirectory, "*.json.gz")
            .Where(p => Path.GetFileName(p) != "policy-endings.json.gz").OrderBy(p => p, StringComparer.Ordinal).Select(p => new object[] { Path.GetFileName(p) });
        public static IEnumerable<object[]> Traces() => Directory.GetFiles(GoldenDirectory, "*.json.gz")
            .Where(p => Path.GetFileName(p) != "policy-endings.json.gz").OrderBy(p => p, StringComparer.Ordinal).Select(p => new object[] { Path.GetFileName(p) });
        [Theory]
        [MemberData(nameof(Traces))]
        public void EveryTraceMatchesTheRecordedEngine(string file) => GoldenTraces.Replay(GoldenTraces.LoadTrace(Path.Combine(GoldenDirectory, file)));
        [Fact]
        public void GoldenCorpusIncludesNineTraces() => Assert.True(Traces().Count() >= 9);
        [Fact]
        public void GoldenCorpusReplaysTheGodotCommandScripts()
        {
            Assert.Equal(GodotTraces().Select(t => (string)t[0]), Traces().Select(t => (string)t[0]));
            foreach (object[] t in Traces())
            {
                var current = GoldenTraces.LoadTrace(Path.Combine(GoldenDirectory, (string)t[0]));
                var godot = GoldenTraces.LoadTrace(Path.Combine(GodotGoldenDirectory, (string)t[0]));
                Assert.Equal(Balance.Ruleset, current["ruleset"]);
                Assert.Equal("alignment-3", godot["ruleset"]);
                Assert.Equal(Commands(godot), Commands(current));
            }
        }
        static List<string> Commands(Dictionary<string, object> trace) => ((List<object>)trace["steps"]).Cast<Dictionary<string, object>>()
            .Select(step => string.Join(";", ((List<object>)step["commands"]).Cast<Dictionary<string, object>>()
                .Select(c => string.Join(",", new[] { "op", "region", "id", "choice" }.Where(c.ContainsKey).Select(k => (string)c[k])))) + "|" + Convert.ToString(step["months"], CultureInfo.InvariantCulture)).ToList();

        // Rules moved away from the Godot oracle one ruleset at a time. Since alignment-10 placing the first cell also draws
        // and announces the pact, so only the state before it still matches: seed, regions, prices of unchanged actions
        // and derived values. Later behaviour is held by this ruleset's own traces above.
        [Theory]
        [MemberData(nameof(GodotTraces))]
        public void GodotTracesStillMatchBeforeTheFirstCell(string file)
        {
            var trace = GoldenTraces.LoadTrace(Path.Combine(GodotGoldenDirectory, file));
            var state = GameEngine.CreateGameState((string)trace["difficulty"], (string)trace["seed"]);
            RequireGodot((Dictionary<string, object>)trace["initial"], state, 1, file + " initial");
        }
        static readonly string[] ChangedPreviews = { "conceal", "manifest", "bury", "restore", "sacrifice", "prepare", "counter", "silence", "recruit" };
        static void RequireGodot(Dictionary<string, object> expected, GameState state, int logFrom, string where)
        {
            var actual = GoldenTraces.Snapshot(state, logFrom, expected.ContainsKey("previews"));
            var plain = (Dictionary<string, object>)actual["state"];
            plain.Remove("worldConcealReadyAt");
            plain.Remove("resultCode");
            plain.Remove("talents");
            plain.Remove("buryUses");
            // alignment-14 adds empty lodge records before the first cell.
            Assert.False((bool)plain["legacy"]);
            Assert.Empty((Dictionary<string, object>)plain["circles"]);
            Assert.Equal(0, plain["containment"]);
            plain.Remove("legacy");
            plain.Remove("circles");
            plain.Remove("containment");
            foreach (string key in new[] { "talentYield", "capstonesUsed", "riteMonthsRequired", "riteSites", "dreamRiteMonths", "ward", "inspectorDue", "inspectorRegion", "painterRegion", "painterReturn", "pactRegion", "patron", "agendaMonth" }) plain.Remove(key);
            var telemetry = (Dictionary<string, object>)plain["telemetry"];
            telemetry.Remove("madnessDread"); telemetry.Remove("quickenedMonths");
            plain["specialization"] = null;
            foreach (Dictionary<string, object> region in ((Dictionary<string, object>)plain["regions"]).Values)
            {
                ((Dictionary<string, object>)region["site"]).Remove("recoverable");
                ((Dictionary<string, object>)region["site"]).Remove("quickening");
                region.Remove("threatGraceUntil");
            }
            plain["ruleset"] = "alignment-3";
            var godot = new Dictionary<string, object>(expected);
            // The Godot oracle retains the region's historical display name.
            godot["newLog"] = ((List<object>)expected["newLog"]).Cast<Dictionary<string, object>>().Select(entry =>
            {
                var renamed = new Dictionary<string, object>(entry);
                renamed["message"] = ((string)entry["message"]).Replace("Latin America", "South America");
                return (object)renamed;
            }).ToList();
            if (state.Difficulty == "easy")
            {
                // alignment-7: Easy's forecast counts 20-month sites from the first month.
                godot["derived"] = new Dictionary<string, object>((Dictionary<string, object>)expected["derived"]);
                ((Dictionary<string, object>)godot["derived"]).Remove("forecast");
                ((Dictionary<string, object>)actual["derived"]).Remove("forecast");
            }
            if (expected.ContainsKey("previews"))
            {
                godot["previews"] = WithoutChanged(expected["previews"]);
                actual["previews"] = WithoutChanged(actual["previews"]);
            }
            GoldenTraces.RequireEqual(godot, actual, where);
        }
        static Dictionary<string, object> WithoutChanged(object previews) => ((Dictionary<string, object>)previews).ToDictionary(
            region => region.Key, region => (object)((Dictionary<string, object>)region.Value).Where(a => !ChangedPreviews.Contains(a.Key) && OldGods.Cthulhu.Actions.TryGetValue(a.Key, out var action) && action.Rules.Kind == ActionKind.Common).ToDictionary(a => a.Key, a => a.Value));
        public static IEnumerable<object[]> PolicyRuns()
        {
            var endings = GoldenTraces.LoadTrace(Path.Combine(GoldenDirectory, "policy-endings.json.gz"));
            Assert.Equal(Balance.Ruleset, endings["ruleset"]);
            foreach (Dictionary<string, object> run in (List<object>)endings["runs"]) yield return new[] { run["strategy"], run["seed"], run["state"] };
        }
        [Theory]
        [MemberData(nameof(PolicyRuns))]
        public void PlaythroughPolicyReachesRecordedEndings(string strategy, string seed, object expected)
        {
            var state = Playthrough.Play(strategy, seed);
            GoldenTraces.RequireEqual(expected, GoldenTraces.PlainState(state), strategy + "/" + seed);
            var save = SaveData.DefaultSave();
            save.State = state;
            var loaded = SaveData.DecodeSave(SaveData.EncodeSave(save));
            Assert.NotNull(loaded);
            GoldenTraces.RequireEqual(expected, GoldenTraces.PlainState(loaded.State), strategy + "/" + seed + " reloaded");
        }

        [Fact]
        public void PairedPoliciesReachBothSidesOfTheSealRace()
        {
            const string seed = "measure-4566";
            var secrecy = Playthrough.Play("secrecy", seed);
            Assert.Equal("awakened", secrecy.ResultCode);
            Assert.True(secrecy.ActionCounts["intercept"] > 0);
            Assert.DoesNotContain("reveal", secrecy.ActionCounts.Keys);
            Assert.All(secrecy.Cthulhu().CircleProgress, progress => Assert.Equal(-1, progress));

            var race = Playthrough.Play("race", seed);
            Assert.Equal("contained", race.ResultCode);
            Assert.Equal(Containment.Goal, race.Cthulhu().Containment);
            Assert.DoesNotContain("sabotage", race.ActionCounts.Keys);
            var sabotage = Playthrough.Play("sabotage", seed);
            Assert.Equal("awakened", sabotage.ResultCode);
            Assert.Equal(1, sabotage.ActionCounts["sabotage"]);
            Assert.Equal(Balance.Deadline, sabotage.ElapsedMonths);
            Assert.True(sabotage.Cthulhu().Containment < Containment.Goal);
        }

        [Fact]
        public void MeasureAddsPairedPoliciesOnlyOnRequest()
        {
            var output = new StringWriter(CultureInfo.InvariantCulture);
            Measure.Run(1, output);
            Assert.DoesNotContain("paired with race", output.ToString());
            Assert.EndsWith("/3", output.ToString().TrimEnd());
            output.GetStringBuilder().Clear();
            Measure.Run(1, output, includeD29: true);
            Assert.Contains("first active circle", output.ToString());
            Assert.Contains("paired with race", output.ToString());
            Assert.EndsWith("/6", output.ToString().TrimEnd());
        }
        [Fact]
        public void GoldenReplayIgnoresChileCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            var previousUi = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es-CL");
                GoldenTraces.Replay(GoldenTraces.LoadTrace(Path.Combine(GoldenDirectory, "strategy-early-resume.json.gz")));
            }
            finally { CultureInfo.CurrentCulture = previous; CultureInfo.CurrentUICulture = previousUi; }
        }
        [Fact]
        public void RegeneratorReplaysAndRewritesTheSameOracle()
        {
            string directory = Path.Combine(Path.GetTempPath(), "awakening-goldens-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                const string file = "greedy-easy-unicode-seed.json.gz";
                File.Copy(Path.Combine(GoldenDirectory, file), Path.Combine(directory, file));
                GoldenTraces.Regenerate(directory);
                GoldenTraces.RequireEqual(GoldenTraces.LoadTrace(Path.Combine(GoldenDirectory, file)), GoldenTraces.LoadTrace(Path.Combine(directory, file)), "regenerated trace");
                GoldenTraces.RequireEqual(GoldenTraces.LoadTrace(Path.Combine(GoldenDirectory, "policy-endings.json.gz")), GoldenTraces.LoadTrace(Path.Combine(directory, "policy-endings.json.gz")), "regenerated policies");
                GoldenTraces.Replay(GoldenTraces.LoadTrace(Path.Combine(directory, file)));
            }
            finally { Directory.Delete(directory, true); }
        }
    }
}
