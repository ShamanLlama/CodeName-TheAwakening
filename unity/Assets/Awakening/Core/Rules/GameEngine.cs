using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Awakening.Core.Rules
{
    /// <summary>Monthly simulation. Commands clone accepted input and preserve refused input.</summary>
    public static class GameEngine
    {
        internal static string F(string text, params object[] args) => string.Format(CultureInfo.InvariantCulture, text, args);
        public static bool IsActive(GameState s) => s.Status == "playing" || s.Status == "alignment" || s.Status == "awakening";
        public static bool IsOver(GameState s) => s.Status == "won" || s.Status == "lost";
        internal static CommandResult Fail(GameState state, string message) => new CommandResult { Ok = false, Message = message, State = state };
        internal static CommandResult Success(GameState state)
        {
            if (state.God.Victory.CheckAfterCommands && state.God.Victory.IsSatisfied(state))
                Finish(state, "awakened", state.God.Victory.VictoryReason);
            return new CommandResult { Ok = true, State = state };
        }

        static void Finish(GameState state, string code, string reason)
        {
            state.Status = code == "awakened" ? "won" : "lost";
            state.Speed = 0;
            state.ResultCode = code;
            state.ResultReason = reason;
            Derived.AddLog(state, reason);
        }

        public static GameState CreateGameState(string difficulty, string seed, OldGod god = null)
        {
            var regions = new RegionMap();
            foreach (string id in GameData.RegionIds)
            {
                int capacity = GameData.Regions[id].PopulationWeight * Balance.PopulationScale;
                double deniers = Js.RoundHalfUp(capacity * GameData.Regions[id].Skepticism / 200.0);
                regions[id] = new RegionState { Population = new Population { Unaware = capacity - deniers, Deniers = deniers } };
            }
            god ??= OldGods.Cthulhu;
            return new GameState(god, god.CreateProgress())
            {
                Ruleset = Balance.Ruleset, Status = "placing", Difficulty = difficulty, Seed = seed,
                RngState = Rng.SeedToState(seed), Speed = 1, Regions = regions, NextLogId = 1,
                Influence = Balance.StartingInfluence, Dread = Balance.StartingDread,
            };
        }
        public static CommandResult PlaceStartingFoothold(GameState state, string id)
        {
            if (state.Status != "placing" || !GameData.RegionIds.Contains(id)) return Fail(state, "Choose a region before the run begins.");
            var next = state.Clone();
            Derived.Recruit(next.Regions[id], Balance.StartingFollowers);
            next.Regions[id].Exposure = 5.0;
            next.Status = "playing";
            Derived.AddLog(next, "A hidden congregation gathers in " + GameData.Regions[id].Name + ". " + next.God.Victory.Goal(next));
            next.God.OnFounded(next, id);
            return Success(next);
        }
        internal static int BaseCounterCost(RegionState r) => Balance.CounterSeverityCost * (r.Threat != null ? r.Threat.Severity : 1);
        public static int CounterCost(GameState state, RegionState r)
        {
            int cost = BaseCounterCost(r);
            return HasTalent(state, "quiet_friends") ? (int)Js.RoundHalfUp(cost * 2 / 3.0) : cost;
        }
        /// <summary>Price of a new cell: dearer for a time where the refused steamer was bound.</summary>
        public static int ExpandCost(GameState state, string regionId) => state.God.ExpansionCost(state, regionId);
        public static int SilenceCost(GameState state, RegionState r)
        {
            int each = HasTalent(state, "red_altars") ? Balance.SilenceSeverityDreadTerror : Balance.SilenceSeverityDread;
            return each * (r.Threat != null ? r.Threat.Severity : 1);
        }
        public static int SacrificeDread(GameState state) => HasTalent(state, "red_altars") ? Balance.RedAltarsSacrificeDread : Balance.SacrificeDread;
        /// <summary>World awareness an action adds when performed (bury and conceal lower it in their effect instead).</summary>
        public static double AwarenessCost(GameState state, string id, string regionId)
        {
            var r = state.Regions[regionId];
            switch (id)
            {
                case "expand": return Balance.CellAwareness * Math.Max(0, GameData.RegionIds.Count(c => state.Regions[c].Population.Followers > 0) + 1 - Balance.QuietCells);
                case "reveal": return r.Revealed || HasTalent(state, "open_worship") ? 0.0 : Balance.RevealAwareness;
                case "manifest": return Derived.ManifestAwareness(regionId);
                case "prepare": return Balance.SiteAwareness;
                case "reveal_figure": return Balance.FigureAwareness;
                case "silence": return (HasTalent(state, "mute_witnesses") ? Balance.MuteWitnessesSeverityAwareness : Balance.SilenceSeverityAwareness) * (r.Threat != null ? r.Threat.Severity : 1);
                case "sacrifice": return state.God.SacrificeAwareness(state, regionId);
                default: return 0.0;
            }
        }
        /// <summary>Months a scattered flock stays hidden (Sleeper cells shortens it).</summary>
        public static int ScatterMonths(GameState state) => HasTalent(state, "sleeper_cells") ? Balance.SleeperScatterMonths : Balance.ScatterMonths;
        /// <summary>Months concealment's world effect rests after use, by difficulty.</summary>
        public static int ConcealWorldMonths(GameState state) => GameData.Difficulties[state.Difficulty].ConcealWorldMonths;
        /// <summary>Preparation months an ignored occult threat takes, by difficulty.</summary>
        public static int OccultPreparationLoss(GameState state) => GameData.Difficulties[state.Difficulty].OccultPreparationLoss;
        /// <summary>Months a funded site needs to be prepared, by difficulty (alignment-7: 20 on Easy, 24 otherwise).</summary>
        public static int SiteMonths(GameState state) => GameData.Difficulties[state.Difficulty].SiteMonths;
        /// <summary>The last month a new site can be funded and still finish, unaccelerated, given the current rite length.</summary>
        public static int LatestSiteStart(GameState state) => CthulhuRite.LatestStart(state) - SiteMonths(state);
        /// <summary>Months the threat rolls still pass this region over after an obstruction or a silencing (alignment-7); 0 when none.</summary>
        public static int ThreatGraceLeft(GameState s, string regionId) => Math.Max(0, s.Regions[regionId].ThreatGraceUntil - s.ElapsedMonths);

        // ---- Madness (alignment-7) ----
        /// <summary>Dread this region's Madness yields every month: Madness / 20 where the cult has a cell.</summary>
        public static double MadnessDread(RegionState r) => r.Population.Followers > 0 ? r.Madness / Balance.MadnessDreadDivisor : 0.0;
        /// <summary>Dread all Madness yields every month, before the Dread cap.</summary>
        public static double MadnessDreadTotal(GameState s) => GameData.RegionIds.Sum(id => MadnessDread(s.Regions[id]));
        /// <summary>Madness is high here (Balance.MadnessHigh, with a cell): new threats against a hidden cell are occult and the world notices.</summary>
        public static bool MadnessHigh(RegionState r) => r.Population.Followers > 0 && r.Madness >= Balance.MadnessHigh;
        /// <summary>A funded site here progresses and Madness quickens it (whether it is already prepared is not checked).</summary>
        public static bool MadnessQuickens(RegionState r) => r.Population.Followers > 0 && r.Madness > 0 && r.Site.Invested && !r.Site.Dormant && Derived.Supported(r);
        /// <summary>The region's site is unfinished and Madness quickens it.</summary>
        public static bool MadnessQuickens(GameState s, string regionId) => MadnessQuickens(s.Regions[regionId]) && s.Regions[regionId].Site.Progress < SiteMonths(s);
        /// <summary>Extra preparation months a quickened site gains a month: Madness / Balance.MadnessQuickenFull (0.5 at 50).</summary>
        public static double MadnessHaste(RegionState r) => MadnessQuickens(r) ? r.Madness / Balance.MadnessQuickenFull : 0.0;
        internal static bool EarnBonusMonth(ref double credit, double haste)
        {
            credit += haste;
            if (credit < 1.0) return false;
            credit -= 1.0;
            return true;
        }
        /// <summary>One English line for the region panel: what this region's Madness does now; "" when there is none or no cell.</summary>
        public static string MadnessText(GameState s, string regionId)
        {
            var r = s.Regions[regionId];
            if (r.Population.Followers <= 0 || r.Madness <= 0) return "";
            var parts = new List<string> { "+" + Js.Num(Js.RoundHalfUp(MadnessDread(r) * 10) / 10) + " Dread/month" };
            if (MadnessQuickens(s, regionId)) parts.Add("site prepares " + Js.Num(Js.RoundHalfUp(MadnessHaste(r) * 100)) + "% faster");
            parts.Add("draws occultists");
            if (MadnessHigh(r)) parts.Add("+" + Js.Num(Balance.MadnessAwareness) + " world awareness/month");
            return string.Join(" · ", parts);
        }
        /// <summary>Madness a sacrifice leaves in its region: Balance.SacrificeMadness, more with Dreams of R'lyeh.</summary>
        public static double SacrificeMadness(GameState s) => Balance.SacrificeMadness * (HasTalent(s, "dreams_of_rlyeh") ? Balance.DreamsSacrificeMadness : 1.0);
        internal static void AddMadness(RegionState r, double amount) => r.Madness = Derived.ClampPct(r.Madness + amount);

        // ---- Talent tree (alignment-5) ----
        public static bool HasTalent(GameState s, string id) => s.Talents != null && s.Talents.Contains(id);
        static int[] SealMonths(GameState s) => GameData.Difficulties[s.Difficulty].TalentSlotMonths;
        /// <summary>Seals opened so far, used or not.</summary>
        public static int TalentSlotsOpen(GameState s) => SealMonths(s).Count(month => month <= s.ElapsedMonths);
        /// <summary>Seals opened and not yet spent.</summary>
        public static int TalentSlotsUnused(GameState s) => Math.Max(0, TalentSlotsOpen(s) - s.Talents.Count);
        /// <summary>Month the next seal opens; -1 when every seal of the run is open.</summary>
        public static int NextTalentSlotMonth(GameState s)
        {
            foreach (int month in SealMonths(s)) if (month > s.ElapsedMonths) return month;
            return -1;
        }
        /// <summary>Influence the next talent costs; it rises with every talent taken.</summary>
        public static int TalentCost(GameState s) => TalentCost(s, 0);
        static int TalentCost(GameState s, int additionalTaken) => GameData.Difficulties[s.Difficulty].TalentBaseCost
            + GameData.Difficulties[s.Difficulty].TalentCostStep * (s.Talents.Count + additionalTaken);
        /// <summary>Total cost including prerequisites, or null if there are not enough seals.</summary>
        internal static int? CapstoneCost(GameState s, string id)
        {
            int purchases = s.God.Tree.CapstonePurchases(s.Talents, id);
            if (purchases > TalentSlotsUnused(s)) return null;
            int cost = 0;
            for (int i = 0; i < purchases; i++) cost += TalentCost(s, i);
            return cost;
        }
        /// <summary>"" when the talent can be taken now; otherwise why not.</summary>
        public static string TalentReason(GameState s, string id)
        {
            if (id == null || !s.God.Tree.Talents.ContainsKey(id)) return "Unknown talent.";
            if (!IsActive(s)) return "Start a run before taking talents; completed runs cannot change.";
            string reason = s.God.Tree.RequirementReason(s.Talents, id);
            if (reason.Length != 0) return reason;
            if (TalentSlotsUnused(s) == 0)
            {
                int next = NextTalentSlotMonth(s);
                return next < 0 ? "Every seal of this run is spent." : F("The next seal opens in {0} months.", next - s.ElapsedMonths);
            }
            int cost = TalentCost(s);
            if (s.Influence < cost) return F("Need {0} Influence.", cost);
            return "";
        }
        public static CommandResult TakeTalent(GameState s, string id)
        {
            string reason = TalentReason(s, id);
            if (reason.Length != 0) return Fail(s, reason);
            var t = s.God.Tree.Talents[id];
            int cost = TalentCost(s);
            var next = s.Clone();
            next.Influence -= cost;
            next.Telemetry.InfluenceSpent += cost;
            next.Talents.Add(id);
            next.TalentYield[id] = 0.0;
            Derived.AddLog(next, "The cult takes up " + t.Name + " (" + s.God.Tree.Branches[t.Branch].Name + "). "
                + (t.Excludes != null ? s.God.Tree.Talents[t.Excludes].Name + " is closed for this run." : "No talent is undone."));
            return Success(next);
        }

        // ---- What each talent gave (alignment-6) ----
        /// <summary>Adds to a taken talent's yield; nothing happens for a talent the cult does not hold.</summary>
        internal static void AddYield(GameState s, string id, double amount)
        {
            if (!HasTalent(s, id) || !(amount > 0)) return;
            s.TalentYield[id] = (s.TalentYield.TryGetValue(id, out double value) ? value : 0.0) + amount;
        }
        public static double TalentYieldOf(GameState s, string id) => s.TalentYield != null && s.TalentYield.TryGetValue(id, out double value) ? value : 0.0;
        /// <summary>One English line: what the talent has given this run. "" when the talent was not taken.</summary>
        public static string TalentYieldText(GameState s, string id)
        {
            if (s == null || id == null || !HasTalent(s, id)) return "";
            return s.God.TalentYieldText(s, id);
        }

        // ---- Capstones (alignment-6) ----
        /// <summary>"" when the capstone can be invoked now; otherwise why not.</summary>
        public static string InvokeReason(GameState s, string talentId)
        {
            if (s != null && !s.God.Tree.IsInvokable(talentId)) return "This talent is not invoked; it works on its own.";
            if (s == null || !IsActive(s)) return "Start a run before invoking; completed runs cannot change.";
            if (!HasTalent(s, talentId)) return "Take " + s.God.Tree.Talents[talentId].Name + " first.";
            if (s.CapstonesUsed.Contains(talentId)) return "Already invoked this run.";
            return s.God.Tree.Invocations[talentId].Reason(s);
        }
        public static string InvokeRisk(GameState s, string talentId) =>
            s != null && s.God.Tree.IsInvokable(talentId) ? s.God.Tree.Invocations[talentId].Risk(s) : "";
        public static CommandResult InvokeCapstone(GameState s, string talentId)
        {
            string reason = InvokeReason(s, talentId);
            if (reason.Length != 0) return Fail(s, reason);
            var next = s.Clone();
            next.CapstonesUsed.Add(talentId);
            next.God.Tree.Invocations[talentId].Apply(next);
            return Success(next);
        }

        internal static bool SiteReady(GameState s, RegionState r) => r.Site.Invested && !r.Site.Dormant && r.Site.Progress >= SiteMonths(s) && Derived.Supported(r);

        // ---- Bury the record and Restore the site (alignment-5) ----
        public static int BuryStep(GameState s) => GameData.Difficulties[s.Difficulty].BuryStep;
        public static int BuryCost(GameState s) => Balance.BuryBaseCost + BuryStep(s) * s.BuryUses;
        /// <summary>Preparation months Restore the site would return in this region now.</summary>
        public static int RestoreMonths(GameState s, string regionId)
        {
            var site = s.Regions[regionId].Site;
            if (!site.Invested || site.Recoverable <= 0) return 0;
            int months = HasTalent(s, "contingency") ? site.Recoverable : (site.Recoverable + 1) / 2;
            return Math.Max(0, Math.Min(months, SiteMonths(s) - site.Progress));
        }
        public static int RestoreCost(GameState s, string regionId) => Balance.RestoreMonthCost * RestoreMonths(s, regionId);
        /// <summary>Months until concealment lowers world awareness again; 0 when it is available.</summary>
        public static int ConcealWorldCooldown(GameState state) => Math.Max(0, state.WorldConcealReadyAt - state.ElapsedMonths);
        public static int ConcealCost(GameState state) => GameData.Actions["conceal"].Influence
            + (ConcealWorldCooldown(state) > 0 ? 0 : (int)Js.RoundHalfUp(state.Awareness * Balance.ConcealAwarenessPrice));
        public static int SiteDreadCost(GameState state)
        {
            int funded = 0;
            foreach (string id in GameData.RegionIds) if (state.Regions[id].Site.Invested) funded++;
            return Balance.SiteDreadCosts[Math.Min(funded, Balance.SiteDreadCosts.Length - 1)];
        }
        /// <summary>Preparation months the region's current eclipse and secret figure could still add to a site.</summary>
        public static int Acceleration(RegionState r) => (r.Opportunity != null && r.Opportunity.Kind == "eclipse" ? 8 : 0) + (r.Figure != null && !r.Figure.Revealed ? Balance.FigureSiteProgress : 0);
        internal static int Cooldown(RegionState r, string id) => r.Cooldowns.TryGetValue(id, out int value) ? value : 0;
        public static ActionPreview PreviewAction(GameState state, string id, string regionId)
        {
            if (id == null || !state.God.Actions.TryGetValue(id, out var action) || !state.Regions.ContainsKey(regionId))
                return new ActionPreview { Ok = false, Reason = "Unknown action or region.", Effect = "" };
            var preview = action.Rules.Preview(state, id, regionId);
            if (preview.Ok && !IsActive(state))
                return new ActionPreview { Ok = false, Reason = "This run is not active.", Effect = "" };
            return preview;
        }
        public static double EvidenceFloor(RegionState r) => r.Site.Invested ? 40.0 : r.Public ? 20.0 : 0.0;
        public static CommandResult PerformAction(GameState state, string id, string regionId)
        {
            var preview = PreviewAction(state, id, regionId);
            if (!preview.Ok) return Fail(state, preview.Reason);
            var next = state.Clone();
            var r = next.Regions[regionId];
            var t = next.Telemetry;
            next.Influence -= preview.Influence;
            next.Dread -= preview.Dread;
            t.InfluenceSpent += preview.Influence;
            t.DreadSpent += preview.Dread;
            next.ActionCounts[id] = (next.ActionCounts.TryGetValue(id, out int count) ? count : 0) + 1;
            var action = next.God.Actions[id];
            r.Cooldowns[id] = next.ElapsedMonths + action.Cooldown;
            next.Awareness = Derived.ClampPct(next.Awareness + preview.Awareness);
            action.Rules.Apply(state, next, id, regionId, preview);
            if (next.God.Victory.UsesRite && !next.Cthulhu().Legacy) Investigation.CheckAltar(next, state);
            Derived.AddLog(next, action.Name + " · " + GameData.Regions[regionId].Name + ". " + preview.Effect);
            return Success(next);
        }

        static void PayUpkeep(GameState s)
        {
            foreach (string id in GameData.RegionIds)
            {
                var site = s.Regions[id].Site;
                if (!site.Invested) continue;
                bool wasDormant = site.Dormant;
                site.Dormant = s.Influence < Balance.SiteUpkeep;
                if (!site.Dormant) { s.Influence -= Balance.SiteUpkeep; s.Telemetry.UpkeepPaid += Balance.SiteUpkeep; }
                if (site.Dormant && !wasDormant)
                    Derived.AddLog(s, "The ritual site in " + GameData.Regions[id].Name + " lies dormant: upkeep of " + Js.Num(Balance.SiteUpkeep) + " Influence is unpaid.");
            }
        }
        static void GatherScattered(GameState s)
        {
            foreach (string id in GameData.RegionIds)
            {
                var r = s.Regions[id];
                if (r.Scattered && s.ElapsedMonths >= r.ScatteredUntil)
                {
                    r.Scattered = false;
                    Derived.AddLog(s, "The flock in " + GameData.Regions[id].Name + " gathers again.");
                }
            }
        }
        internal static void GrantDread(GameState s, double amount)
        {
            double gain = Math.Min(amount, Balance.DreadCap - s.Dread);
            s.Dread += gain;
            s.Telemetry.DreadEarned += gain;
        }
        public static GameState SetGameSpeed(GameState state, int speed)
        {
            if (IsOver(state) || speed < 0 || speed > 2) return state;
            var next = state.Clone();
            next.Speed = speed;
            return next;
        }
        public static bool CanConcede(GameState state) => IsActive(state) && state.God.Victory.CanConcede(state);
        public static GameState Concede(GameState state)
        {
            if (!CanConcede(state)) return state;
            var next = state.Clone();
            Finish(next, "conceded", next.God.Victory.ConcededReason);
            return next;
        }
        public static GameState AdvanceSimulation(GameState state, double months)
        {
            if (!IsActive(state) || double.IsNaN(months) || double.IsInfinity(months) || months < 1) return state;
            var next = state.Clone();
            for (int month = 0; month < Math.Min(Math.Floor(months), Balance.Deadline); month++)
            {
                if (!IsActive(next)) break;
                next.ElapsedMonths++;
                GatherScattered(next);
                Director.ResolveWorld(next);
                double income = Math.Min(Derived.InfluencePerMonth(next), Math.Max(0.0, Balance.InfluenceCap - next.Influence));
                next.Influence += income;
                next.Telemetry.InfluenceEarned += income;
                PayUpkeep(next);
                int siteMonths = SiteMonths(next);
                foreach (string id in GameData.RegionIds)
                {
                    var r = next.Regions[id];
                    double recruitable = Derived.Recruitable(r);
                    double withoutFlock = HasTalent(next, "swelling_flock") ? Math.Min(recruitable, Derived.RecruitmentPerMonth(next, r, "swelling_flock")) : 0.0;
                    double recruited = Derived.Recruit(r, Derived.RecruitmentPerMonth(next, r));
                    AddYield(next, "swelling_flock", recruited - withoutFlock);
                    if (r.Population.Followers > 0)
                    {
                        r.Exposure = Derived.ClampPct(Math.Max(EvidenceFloor(r), r.Exposure + (r.Public ? 0.6 : -0.36)));
                        if (r.Public && !HasTalent(next, "open_worship") || r.Site.Invested) next.Awareness = Derived.ClampPct(next.Awareness + 0.075);
                        else if (r.Public) AddYield(next, "open_worship", 0.075);
                    }
                    double madnessDread = Math.Min(MadnessDread(r), Math.Max(0.0, Balance.DreadCap - next.Dread));
                    if (madnessDread > 0) { GrantDread(next, madnessDread); next.Telemetry.MadnessDread += madnessDread; }
                    if (MadnessHigh(r)) next.Awareness = Derived.ClampPct(next.Awareness + Balance.MadnessAwareness);
                    if (r.Site.Invested && !r.Site.Dormant && Derived.Supported(r) && r.Site.Progress < siteMonths)
                    {
                        r.Site.Progress++;
                        if (EarnBonusMonth(ref r.Site.Quickening, MadnessHaste(r)) && r.Site.Progress < siteMonths)
                        {
                            r.Site.Progress++;
                            next.Telemetry.QuickenedMonths++;
                        }
                        if (r.Site.Progress == siteMonths) Derived.AddLog(next, "The ritual site in " + GameData.Regions[id].Name + " is prepared.");
                    }
                    r.Madness = Math.Max(0.0, r.Madness - Balance.MadnessDecay);
                }
                next.God.OnMonth(next);
                double sizeAwareness = Derived.CultShare(next) * Balance.AwarenessPerCapita;
                double faithShare = Derived.OpenWorshipShare(next) * Balance.AwarenessPerCapita;
                AddYield(next, "open_worship", faithShare);
                next.Awareness = Derived.ClampPct(next.Awareness + sizeAwareness - faithShare);
                var victory = next.God.Victory;
                victory.AdvanceMonth(next);
                // A completed objective wins ties with discovery or the last month.
                if (victory.IsSatisfied(next)) Finish(next, "awakened", victory.VictoryReason);
                else if (victory.UsesRite && next.Cthulhu().Containment >= Containment.Goal)
                    Finish(next, "contained", "The lodges completed the Elder Sign. The seal holds and Cthulhu sleeps.");
                else if (next.Awareness >= 100) Finish(next, "world_awareness", victory.AwarenessReason);
                else if (next.ElapsedMonths >= Balance.Deadline) Finish(next, "deadline", victory.DeadlineReason(next));
                if (IsOver(next)) break;

                Director.Tick(next);
                string phase = next.Status;
                victory.AfterWorldTick(next);
                if (next.Status != phase) break;
            }
            return next;
        }
    }
}
