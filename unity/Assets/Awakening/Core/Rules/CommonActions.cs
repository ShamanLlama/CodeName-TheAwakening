using System;
using System.Linq;
using static Awakening.Core.Rules.GameEngine;
using static Awakening.Core.Rules.CthulhuRite;

namespace Awakening.Core.Rules
{
    /// <summary>Regional orders, including site orders for the final rite. Powers and page choices supply their own handlers.</summary>
    internal static class CommonActions
    {
        /// <summary>During the rite, whether this region's site is one the rite cannot spare: without it fewer than three sites stand.</summary>
        static bool CarriesRite(GameState s, string regionId) => s.Status == "awakening" && SiteReady(s, s.Regions[regionId]) && Derived.ReadySites(s) - 1 < Balance.RequiredSites;
        /// <summary>Whether a conceal now would also lower world awareness.</summary>
        static bool ConcealsWorld(GameState state) => ConcealWorldCooldown(state) == 0 && state.Awareness > 0;
        internal static ActionPreview Preview(GameState state, string id, string regionId)
        {
            var a = state.God.Actions[id];
            var r = state.Regions[regionId];
            var p = r.Population;
            int costInfluence = id == "counter" ? CounterCost(state, r) : id == "conceal" ? ConcealCost(state)
                : id == "expand" ? ExpandCost(state, regionId) : id == "bury" ? BuryCost(state) : id == "restore" ? RestoreCost(state, regionId) : a.Influence;
            int costDread = id == "manifest" && HasTalent(state, "red_altars") ? Balance.RedAltarsManifestDread : id == "prepare" ? SiteDreadCost(state) : id == "silence" ? SilenceCost(state, r) : a.Dread;
            double costAwareness = AwarenessCost(state, id, regionId);
            int costFollowers = a.Followers;
            string reason = IsActive(state) ? "" : "Start a run before acting; completed runs cannot change.";
            int cooldown = Cooldown(r, id) - state.ElapsedMonths;
            if (reason.Length == 0 && cooldown > 0) reason = F("Available in {0} months.", cooldown);
            if (reason.Length == 0 && state.Influence < costInfluence) reason = F("Need {0} Influence.", costInfluence);
            if (reason.Length == 0 && state.Dread < costDread) reason = F("Need {0} Dread.", costDread);
            if (reason.Length == 0 && p.Followers < costFollowers) reason = F("Need {0} local followers.", costFollowers);
            if (reason.Length == 0 && id != "expand" && p.Followers <= 0) reason = "Establish a cult here first.";
            if (reason.Length == 0 && id == "bury" && state.Awareness <= 0) reason = "Nothing to bury: the world has not noticed you.";
            if (reason.Length == 0 && id == "restore" && (!r.Site.Invested || r.Site.Recoverable <= 0)) reason = "No lost preparation to restore here.";
            if (reason.Length == 0 && id == "restore" && RestoreMonths(state, regionId) <= 0) reason = "This site is already prepared.";
            if (reason.Length == 0 && r.Scattered && new[] { "recruit", "reveal", "prepare", "reveal_figure" }.Contains(id))
                reason = F("The flock is scattered for {0} more months.", r.ScatteredUntil - state.ElapsedMonths);
            if (reason.Length == 0 && (id == "recruit" || id == "expand") && Derived.Recruitable(r) < 1) reason = "No recruits available. Use a manifestation to change disbelief.";
            if (reason.Length == 0 && id == "expand" && p.Followers > 0) reason = "This region already has a cell.";
            if (reason.Length == 0 && id == "expand" && Derived.TotalFollowers(state) > 0 && !HasAdjacentCell(state, regionId)) reason = "Requires a cult in an adjacent region.";
            if (reason.Length == 0 && id == "reveal" && r.Public) reason = "Worship is already public.";
            if (reason.Length == 0 && id == "hide" && !r.Public) reason = "This cult is already underground.";
            if (reason.Length == 0 && id == "hide" && InProcession(state)) reason = "The Great Procession does not turn back underground.";
            if (reason.Length == 0 && id == "conceal" && r.Exposure <= EvidenceFloor(r) && !ConcealsWorld(state))
                reason = state.Awareness <= 0 ? "Nothing to conceal. Public rites remain visible."
                    : F("Nothing to conceal here. The world effect returns in {0} months.", ConcealWorldCooldown(state));
            if (reason.Length == 0 && id == "manifest" && p.Deniers + p.Unaware < 1) reason = "Everyone here already believes.";
            if (reason.Length == 0 && id == "prepare" && r.Site.Invested) reason = "This site's preparation is already funded.";
            if (reason.Length == 0 && id == "prepare" && !Derived.Supported(r)) reason = "Maintain at least " + Js.Num(Derived.SiteRequirement(r)) + " local followers.";
            int preparation = id == "prepare" ? Forecast.NewSiteMonths(state, r) : 0;
            int siteMonths = SiteMonths(state);
            if (reason.Length == 0 && id == "prepare" && state.ElapsedMonths + preparation > LatestStart(state))
                reason = F("Too late: preparation needs {0} more months and the final rite needs {1}, but only {2} remain.", preparation, MonthsToHold(state), Math.Max(0, Balance.Deadline - state.ElapsedMonths));
            if (reason.Length == 0 && Threats.Responses.Contains(id) && r.Threat == null) reason = "No approaching threat in this region.";
            if (reason.Length == 0 && id == "exploit" && (r.Opportunity == null || !new[] { "nightmare", "eclipse" }.Contains(r.Opportunity.Kind))) reason = state.God.Victory.UsesRite ? "Requires an active nightmare or eclipse." : "Requires an active nightmare.";
            if (reason.Length == 0 && id == "exploit" && r.Opportunity != null && r.Opportunity.Kind == "eclipse" && (!r.Site.Invested || r.Site.Progress >= siteMonths)) reason = "An eclipse needs an unfinished ritual site.";
            if (reason.Length == 0 && id == "convert" && (r.Figure != null || r.Opportunity == null || !new[] { "celebrity", "politician" }.Contains(r.Opportunity.Kind))) reason = "Requires an unconverted prominent-person opportunity.";
            if (reason.Length == 0 && id == "reveal_figure" && (r.Figure == null || r.Figure.Revealed)) reason = "Requires a secretly converted figure.";
            if (reason.Length == 0 && id == "reveal_figure" && !r.Site.Invested) reason = "Prepare a local ritual site to receive their awakening contribution.";
            int grace = id == "counter" || id == "silence" ? Math.Max(Balance.ThreatGraceMonths, ThreatGraceLeft(state, regionId)) : 0;
            string effect = a.Description;
            string risk = "", riteWarning = "";
            switch (id)
            {
                case "sacrifice":
                    int gain = SacrificeDread(state);
                    bool dream = DreamAdvances(state, regionId);
                    int dreamt = DreamMonths(state, regionId);
                    double net = Derived.NetIncomeAfterLoss(state, r, costFollowers, costAwareness);
                    effect = (state.God.Victory.UsesRite ? Derived.SupportAfterLoss(r, costFollowers) + " " : "")
                        + "Net Influence/mo now " + Js.Fixed(Derived.NetInfluencePerMonth(state), 2) + " → " + Js.Fixed(net, 2) + ". "
                        + "+" + Js.Num(Math.Round(Math.Min(gain, Balance.DreadCap - state.Dread), 2)) + " Dread."
                        + F(" Madness here +{0} ({1}).", Js.Num(Math.Min(100 - r.Madness, SacrificeMadness(state))), Js.Num(Js.RoundHalfUp(Math.Min(100.0, r.Madness + SacrificeMadness(state)))))
                        + (dream ? F(" The dream carries the final rite {0} forward ({1}/{2}).", dreamt == 1 ? "one month" : dreamt + " months", state.Cthulhu().FinalProgress + dreamt, state.Cthulhu().RiteMonthsRequired) : "");
                    risk = (dream ? "+" + Js.Num(costAwareness) + " world awareness, " : "") + "+" + Js.Num(Math.Round(Math.Min(12, 100 - r.Exposure), 2)) + " Exposure."
                        + (p.Followers > costFollowers && r.Madness < Balance.MadnessHigh && r.Madness + SacrificeMadness(state) >= Balance.MadnessHigh
                            ? " High Madness adds world awareness each month." : "");
                    if (CarriesRite(state, regionId) && p.Followers - costFollowers < Derived.SiteRequirement(r))
                        riteWarning = "The final rite halts until this site again holds " + Js.Num(Derived.SiteRequirement(r)) + " followers.";
                    else if (state.Status == "awakening" && HasTalent(state, "dreams_of_rlyeh") && !dream && state.Cthulhu().FinalProgress < state.Cthulhu().RiteMonthsRequired)
                        risk += " The dream does not carry: three supported sites must stand after the knife.";
                    break;
                case "reveal":
                    risk = "+18 Exposure" + (r.Revealed ? "" : ", +" + Js.Num(costAwareness) + " world awareness") + "; recruitment backlash for 6 months, then full public growth.";
                    break;
                case "scatter":
                    effect = "The threat finds nobody. −" + Js.Fixed(Math.Min(Balance.ScatterExposure, Math.Max(0.0, r.Exposure - (r.Site.Invested ? 40.0 : 0.0))), 0) + " Exposure.";
                    risk = F("For {0} months this cell recruits nobody and earns nothing (−{1} Influence/month).", ScatterMonths(state), Js.Fixed(Derived.RegionIncome(r), 2))
                        + (r.Site.Invested ? " Its ritual site stalls and cannot carry the final rite." : "") + (r.Public ? " Public worship ends." : "");
                    if (CarriesRite(state, regionId)) riteWarning = F("The final rite halts while this site hides: {0} months.", ScatterMonths(state));
                    break;
                case "silence":
                    effect = F("The threat ends tonight. No new threat here for {0} months.", grace);
                    risk = "+" + Js.Num(costAwareness) + " world awareness, +" + Js.Num(Balance.SilenceExposure) + " Exposure. The disappearances are noticed.";
                    break;
                case "counter": risk = F("No further obstruction here for {0} months. No new threat here for {1} months.", a.Cooldown, grace); break;
                case "conceal":
                    string local = "−" + Js.Fixed(Math.Min(state.God.Concealment(regionId), Math.Max(0.0, r.Exposure - EvidenceFloor(r))), 0) + " Exposure";
                    if (ConcealsWorld(state))
                    {
                        effect = local + ", −" + Js.Fixed(Math.Min(Balance.ConcealAwareness, state.Awareness), 0) + " world awareness. The price rises with awareness.";
                        risk = F("The world effect then rests for {0} months in every region.", ConcealWorldMonths(state));
                    }
                    else if (state.Awareness > 0) effect = local + F(" only. The world effect returns in {0} months.", ConcealWorldCooldown(state));
                    else effect = local + ".";
                    break;
                case "manifest":
                    effect = F("Up to {0} deniers and {1} unaware people become believers. Madness here +{2} ({3}): each month it yields Madness/{4} Dread"
                        + (state.God.Victory.UsesRite ? " and quickens a preparing site by Madness%." : "."),
                        Derived.ManifestDeniers(regionId), Derived.ManifestUnaware(regionId), Js.Num(Balance.ManifestMadness),
                        Js.Num(Js.RoundHalfUp(Math.Min(100.0, r.Madness + Balance.ManifestMadness))), Js.Num(Balance.MadnessDreadDivisor));
                    risk = "+15 Exposure and +" + Js.Num(costAwareness) + " awareness. New believers can strengthen resistance. Madness draws occultists.";
                    break;
                case "bury":
                    effect = "−" + Js.Fixed(Math.Min(state.God.Burial(regionId), state.Awareness), 0) + " world awareness. Concealment's own world effect is not spent.";
                    risk = "+" + Js.Num(Balance.BuryExposure) + F(" Exposure. The next burial costs {0} Influence.", costInfluence + BuryStep(state));
                    break;
                case "restore":
                    effect = F("+{0} preparation months recovered.", RestoreMonths(state, regionId));
                    risk = HasTalent(state, "contingency") ? "" : "+" + Js.Num(Balance.RestoreExposure) + " Exposure.";
                    break;
                case "prepare":
                    effect = F("Commit {0} Dread and {1} Influence, then pay {2} Influence/month and keep local support for {3} months. Each further site costs more.",
                        costDread, costInfluence, Js.Num(Balance.SiteUpkeep), siteMonths);
                    risk = "Upkeep " + Js.Num(Balance.SiteUpkeep) + " Influence/month while funded; unpaid months stall the site. Site remains exposed, even underground. An occult response is scheduled.";
                    if (state.ElapsedMonths > LatestSiteStart(state)) risk += F(" Keep up the acceleration: at least {0} preparation months, then a {1}-month final rite.", preparation, MonthsToHold(state));
                    break;
                case "reveal_figure": risk = "+25 Exposure, +8 awareness; 12 months of recruitment backlash. Secret benefits end."; break;
                case "recruit":
                    effect = "+" + Js.Fixed(Math.Min(state.God.Gathering(r, regionId), Derived.Recruitable(r)), 0) + " followers; +" + Js.Num(Balance.RecruitExposure) + " Exposure."; break;
                case "exploit": effect = !state.God.Victory.UsesRite || r.Opportunity?.Kind == "nightmare" ? "+30 Dread once, up to the resource cap." : "+8 months of site preparation once."; break;
            }
            return new ActionPreview { Ok = reason.Length == 0, Reason = reason, Influence = costInfluence, Dread = costDread, Followers = costFollowers, GraceMonths = grace, Awareness = costAwareness, Effect = effect, OtherRisk = risk, RiteWarning = riteWarning };
        }
        static bool HasAdjacentCell(GameState state, string regionId)
        {
            foreach (string other in GameData.Regions[regionId].Adjacent) if (state.Regions[other].Population.Followers > 0) return true;
            return false;
        }

        internal static void Apply(GameState state, GameState next, string id, string regionId, ActionPreview preview)
        {
            var r = next.Regions[regionId];
            var t = next.Telemetry;
            switch (id)
            {
                case "recruit": case "expand":
                    Derived.Recruit(r, id == "recruit" ? state.God.Gathering(r, regionId) : Balance.ExpandAmount);
                    r.Exposure = Derived.ClampPct(r.Exposure + (id == "recruit" ? Balance.RecruitExposure : 3));
                    break;
                case "sacrifice":
                    t.Sacrificed += Derived.LoseFollowers(r, preview.Followers);
                    double dreadBefore = next.Dread;
                    GrantDread(next, SacrificeDread(next));
                    AddYield(next, "red_altars", next.Dread - dreadBefore - Math.Min(Balance.SacrificeDread, Balance.DreadCap - dreadBefore));
                    r.Exposure = Derived.ClampPct(r.Exposure + 12);
                    double madBefore = r.Madness;
                    AddMadness(r, SacrificeMadness(next));
                    AddYield(next, "dreams_of_rlyeh", r.Madness - madBefore - Math.Min(Balance.SacrificeMadness, 100.0 - madBefore));
                    next.God.OnSacrifice(state, next, regionId);
                    break;
                case "reveal":
                    if (!r.Revealed && HasTalent(next, "open_worship")) AddYield(next, "open_worship", Balance.RevealAwareness);
                    r.Public = true; r.Revealed = true;
                    r.Exposure = Derived.ClampPct(r.Exposure + 18);
                    r.BacklashUntil = Math.Max(r.BacklashUntil, next.ElapsedMonths + 6);
                    if (!t.Revelations.ContainsKey(regionId)) t.Revelations[regionId] = next.ElapsedMonths;
                    break;
                case "hide": r.Public = false; break;
                case "conceal":
                    r.Exposure = Math.Max(EvidenceFloor(r), r.Exposure - state.God.Concealment(regionId));
                    if (ConcealsWorld(state))
                    {
                        next.Awareness = Derived.ClampPct(next.Awareness - Balance.ConcealAwareness);
                        next.WorldConcealReadyAt = next.ElapsedMonths + ConcealWorldMonths(next);
                    }
                    break;
                case "manifest":
                    AddYield(next, "red_altars", GameData.Actions["manifest"].Dread - preview.Dread);
                    var p = r.Population;
                    double denied = Math.Min(p.Deniers, Derived.ManifestDeniers(regionId));
                    double unaware = Math.Min(p.Unaware, Derived.ManifestUnaware(regionId));
                    p.Deniers -= denied; p.Unaware -= unaware; p.Believers += denied + unaware;
                    AddMadness(r, Balance.ManifestMadness);
                    GrantDread(next, next.God.ManifestDread(regionId));
                    Inspector.Follow(next, regionId);
                    r.Exposure = Derived.ClampPct(r.Exposure + 15);
                    break;
                case "prepare":
                    r.Site.Invested = true; r.Site.Dormant = false;
                    r.Exposure = Math.Max(40.0, r.Exposure);
                    Director.ScheduleThreat(next, regionId, true);
                    break;
                case "counter":
                    AddYield(next, "quiet_friends", BaseCounterCost(state.Regions[regionId]) - preview.Influence);
                    r.Threat = null; t.ThreatsCountered++;
                    r.ThreatGraceUntil = next.ElapsedMonths + preview.GraceMonths;
                    break;
                case "scatter":
                    AddYield(next, "sleeper_cells", Balance.ScatterMonths - ScatterMonths(next));
                    r.Threat = null; r.Public = false; r.Scattered = true;
                    r.ScatteredUntil = next.ElapsedMonths + ScatterMonths(next);
                    r.Exposure = Math.Max(EvidenceFloor(r), r.Exposure - Balance.ScatterExposure);
                    break;
                case "silence":
                    int severity = r.Threat.Severity;
                    AddYield(next, "red_altars", Balance.SilenceSeverityDread * severity - preview.Dread);
                    AddYield(next, "mute_witnesses", Balance.SilenceSeverityAwareness * severity - preview.Awareness);
                    r.Threat = null; r.Exposure = Derived.ClampPct(r.Exposure + Balance.SilenceExposure);
                    r.ThreatGraceUntil = next.ElapsedMonths + preview.GraceMonths;
                    break;
                case "exploit":
                    if (r.Opportunity.Kind == "nightmare") GrantDread(next, 30);
                    else r.Site.Progress = Math.Min(SiteMonths(next), r.Site.Progress + 8);
                    r.Opportunity = null;
                    break;
                case "convert":
                    r.Figure = new Figure { Kind = r.Opportunity.Kind, Revealed = false };
                    r.Opportunity = null;
                    r.Exposure = Derived.ClampPct(r.Exposure + 5);
                    break;
                case "bury":
                    next.Awareness = Derived.ClampPct(next.Awareness - state.God.Burial(regionId));
                    next.BuryUses++;
                    r.Exposure = Derived.ClampPct(r.Exposure + Balance.BuryExposure);
                    break;
                case "restore":
                    int restored = RestoreMonths(state, regionId);
                    AddYield(next, "contingency", restored - Math.Min(restored, (r.Site.Recoverable + 1) / 2));
                    r.Site.Progress = Math.Min(SiteMonths(next), r.Site.Progress + restored);
                    r.Site.Recoverable = 0;
                    if (!HasTalent(state, "contingency")) r.Exposure = Derived.ClampPct(r.Exposure + Balance.RestoreExposure);
                    break;
                case "reveal_figure":
                    r.Figure.Revealed = true;
                    Derived.Recruit(r, 60);
                    r.Site.Progress = Math.Min(SiteMonths(next), r.Site.Progress + Balance.FigureSiteProgress);
                    r.Exposure = Derived.ClampPct(r.Exposure + 25);
                    r.BacklashUntil = next.ElapsedMonths + 12;
                    break;
                default: throw new InvalidOperationException("Missing common action effect: " + id);
            }
        }
    }
}
