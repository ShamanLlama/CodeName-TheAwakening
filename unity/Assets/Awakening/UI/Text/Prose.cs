using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Awakening.Core.Rules;

namespace Awakening.UI
{
    /// <summary>
    /// Presentation-layer Lovecraftian prose (1908–1926 archive voice). Keeps Awakening.Core's
    /// rules, serialized logs, saves and playtest contracts untouched while rendering every
    /// player-facing string in period cosmic-horror voice.
    /// </summary>
    public static class Prose
    {
        static string F(string text, params object[] args) => string.Format(CultureInfo.InvariantCulture, text, args);
        static string Pct(double share) => Js.Num(Math.Round(share * 100.0)) + "%";

        public static string DifficultyPace(string id)
        {
            switch (id)
            {
                case "easy": return "SWIFTER CONVERTS · SLOWER SCRUTINY";
                case "hard": return "SKEPTICAL WORLD · RELENTLESS HUNTERS";
                default: return "MEASURED GROWTH · WATCHFUL WORLD";
            }
        }

        public static string DifficultyRule(string id, OldGod god = null)
        {
            DifficultyDefinition d = GameData.Difficulties[id];
            if (god != null && !god.Victory.UsesRite)
                return $"{d.TalentSlots} seals open. Talents begin at {d.TalentBaseCost} Influence (+{d.TalentCostStep} each). Each buried dossier adds {d.BuryStep} Influence. World concealment rests {d.ConcealWorldMonths} months.";
            return F("Sites consecrate in {4} months. {0} seals open; talents begin at {5} Influence (+{6} each). Unchecked occultists strip {1} months from a site. Each buried dossier adds {2} Influence. World concealment rests {3} months.",
                d.TalentSlots, d.OccultPreparationLoss, d.BuryStep, d.ConcealWorldMonths, d.SiteMonths, d.TalentBaseCost, d.TalentCostStep);
        }

        static readonly Dictionary<string, string> ActionNames = new Dictionary<string, string>
        {
            ["recruit"] = "Clandestine gathering",
            ["expand"] = "Seed a hidden cell",
            ["sacrifice"] = "Sacrifice followers",
            ["reveal"] = "Preach in the open",
            ["hide"] = "Retreat into shadow",
            ["conceal"] = "Efface the traces",
            ["manifest"] = "Impossible manifestation",
            ["prepare"] = "Fund an altar",
            ["counter"] = "Obstruct",
            ["scatter"] = "Scatter",
            ["silence"] = "Silence",
            ["exploit"] = "Seize the omen",
            ["convert"] = "Claim a person of note",
            ["reveal_figure"] = "Unmask their allegiance",
            ["bury"] = "Bury the dossier",
            ["restore"] = "Mend the defaced altar",
        };

        public static string ActionName(OldGod god, string id) => ActionNames.TryGetValue(id, out string name) ? name : god.Actions[id].Name;

        /// <summary>An order's name where it is given: evidence is intercepted at its source and faked in any other cell.</summary>
        public static string OrderName(GameState s, string id, string regionId) =>
            id == "intercept" && Investigation.CanDivert(s, regionId) ? "Lay a false trail" : ActionName(s.God, id);

        static string ActionDescription(OldGod god, string id)
        {
            switch (id)
            {
                case "recruit": return F("Draw up to {0} of the unaware or the credulous into the nocturnal fold. So great a gathering leaves +{1} Exposure.", Balance.RecruitAmount, Js.Num(Balance.RecruitExposure));
                case "expand": return "Carry the dream into a bordering realm. Should every cell perish, begin anew on any shore.";
                case "sacrifice": return "Give 40 devotees to the altar for 25 Dread and +10 Madness here. Their monthly tribute ceases forever.";
                case "reveal": return "The faithful preach openly. Recruitment slows at first, then gathers strength.";
                case "hide": return "Withdraw from the streets. Yet paper trails and consecrated altars do not vanish with the chant.";
                case "conceal": return F("Strip away up to 25 Exposure. Once every {0} months ({1} on Hard) it also dims 3 world awareness, adding half that awareness to the 20 Influence cost.", Balance.ConcealWorldMonths, GameData.Difficulties["hard"].ConcealWorldMonths);
                case "manifest": return "Shatter disbelief in deniers and the unaware alike, leaving +20 Madness. Yet terrified witness breeds resistance as readily as faith.";
                case "prepare": return F("Commit Dread and 40 Influence, sustain 1 Influence/month in tribute, and hold local support for {0} months ({1} on Easy). Each further altar demands a steeper toll.", Balance.SiteMonths, GameData.Difficulties["easy"].SiteMonths);
                case "counter": return "Spend your local patrons and bribed clerks to choke this region's threat. Those ties take 12 months to mend.";
                case "scatter": return "The faithful melt into cellars and back lanes; the hunters find only dust. For 8 months the cell neither recruits nor earns, and cannot sustain an altar.";
                case "silence": return "Spend Dread to end this threat before dawn. Empty beds and hushed harbors never go unremarked.";
                case "exploit": return "Distill Dread from a plague of shared dreams, or hasten an altar beneath a lightless eclipse.";
                case "convert": return "Bind a celebrated artist for monthly Influence, or a quiet minister to delay approaching inquiries.";
                case "reveal_figure": return "Draw up to 60 souls into the fold and drive the local altar up to 8 months forward. Their quiet service ends.";
                case "bury": return F("Editors, coroners, and museum archivists mislay the papers. Erase {0} world awareness for {1} Influence, dearer with every dossier buried. Bribed ink leaves stains here: +{2} Exposure.", Balance.BuryAwareness, Balance.BuryBaseCost, Js.Num(Balance.BuryExposure));
                case "restore": return F("Carve anew the sigils the occultists scarred. Recover half the stolen months, rounded up, at {0} Influence each. +{1} Exposure.", Balance.RestoreMonthCost, Js.Num(Balance.RestoreExposure));
                default: return god.Actions.TryGetValue(id, out ActionDefinition a) ? a.Description : "";
            }
        }

        internal static (string effect, string loss) ScatterTerms(RegionState r)
        {
            // Scatter ends public worship before the evidence floor is applied.
            double floor = r.Site.Invested ? GameEngine.EvidenceFloor(r) : 0;
            double after = Math.Max(floor, r.Exposure - Balance.ScatterExposure);
            string exposure = $"Exposure {Js.Fixed(r.Exposure, 0)} → {Js.Fixed(after, 0)}.";
            const string effect = "Hunters find no one.";
            return after > r.Exposure ? (effect, exposure + " ") : (effect + " " + exposure, "");
        }

        internal static string Gain(double before, double amount, double cap = 100) =>
            Js.Num(Math.Round(Math.Min(cap - before, amount), 2));

        // Awareness is already printed beside the price in the file. Detached confirmations need it too.
        public static string ActionEffect(GameState s, string id, string regionId, ActionPreview preview) =>
            OrderTerms(s, id, regionId, preview).effect;

        public static string RiteWarning(ActionPreview preview) =>
            preview.RiteWarning.Replace("this site", "this altar").Replace(" months.", " mo.");

        public static string ActionRisk(GameState s, string id, string regionId, ActionPreview preview)
        {
            string risk = OtherRisk(s, id, regionId, preview);
            return preview.HaltsRite ? (risk + " " + RiteWarning(preview)).TrimStart() : risk;
        }

        internal static string ReturnTime(GameState s, string id) =>
            $"{ActionName(s.God, id)} rests here for {s.God.Actions[id].Cooldown} mo.";

        public static string OtherRisk(GameState s, string id, string regionId, ActionPreview preview)
        {
            string loss = OrderTerms(s, id, regionId, preview).loss + BrokenWatch(s, id, regionId);
            return WithAwareness(s, preview, loss);
        }

        // Dropping below three ready altars before the alignment throws away the unfinished stretch of the watch.
        static string BrokenWatch(GameState s, string id, string regionId)
        {
            if (!(id == "scatter" || id == "sacrifice") || !(s.Progress is CthulhuProgress p) || s.ElapsedMonths >= Balance.PreparationMonths) return "";
            int kept = p.Watch >= CthulhuRite.FullWatch ? 0 : p.Watch % CthulhuRite.WatchMonths;
            return kept > 0 && Derived.ReadySites(s) == Balance.RequiredSites
                && Derived.ReadySites(GameEngine.PerformAction(s, id, regionId).State) < Balance.RequiredSites
                ? $" The watch of three altars breaks: {kept} mo. lost." : "";
        }

        internal static string WithAwareness(GameState s, ActionPreview preview, string loss) =>
            preview.Awareness > 0 && (preview.Ok || !loss.Contains("awareness"))
                ? $"+{Gain(s.Awareness, preview.Awareness)} world awareness. {loss}".TrimEnd() : loss;

        internal static (string brief, string effect, string loss) OrderTerms(GameState s, string id, string regionId, ActionPreview preview)
        {
            var r = s.Regions[regionId];
            // Read consequences absent from ActionPreview on Core's copy, including redirected threats and caps.
            GameState next = null;
            GameState After() => next ??= GameEngine.PerformAction(s, id, regionId).State;
            RegionState Cell() => After().Regions[regionId];
            string Change(double delta) => Js.Num(Math.Round(delta, 2));
            string Exposure() => $"+{Change(Cell().Exposure - r.Exposure)} Exposure";
            string Vale() => After().InspectorRegion == regionId ? $" Vale in {After().InspectorDue - s.ElapsedMonths} mo." : "";
            string Recruits() => $"+{Format.Count(Math.Round(Cell().Population.Followers - r.Population.Followers, 2))} faithful";
            string Delay() => $"{Cell().BacklashUntil - s.ElapsedMonths} mo of slower recruitment.";
            string LostSupport()
            {
                if (r.Population.Followers == preview.Followers) return r.Site.Invested ? " Cell and altar lost." : " Cell lost.";
                return r.Site.Invested && r.Population.Followers - preview.Followers < Derived.SiteRequirement(r)
                    ? " Altar loses support." : "";
            }

            switch (id)
            {
                case "reveal":
                    bool open = GameEngine.HasTalent(s, "open_worship");
                    string multiplier = Js.Num(open ? Balance.OpenWorshipRecruitment : Balance.PublicRecruitment);
                    string growth = $"Recruits ×{multiplier}";
                    string backlash = preview.Ok ? $"{Exposure()}. {Delay()}" : "Recruitment slows at first.";
                    if (s.God == OldGods.Cthulhu && CthulhuRite.InProcession(s))
                        backlash += $" +{Js.Num(Balance.ProcessionAwareness)} Awareness/mo.";
                    else if (!open && !r.Site.Invested) backlash += " Public worship adds Awareness each mo.";
                    return (growth + (preview.Ok ? " · " + Exposure() : ""), $"Public recruitment ×{multiplier} after the backlash."
                        + (open ? " Open worship shields recruitment from world awareness." : ""), backlash);
                case "hide":
                    return ("End public worship", "The congregation goes underground. Existing traces remain.",
                        s.God == OldGods.Cthulhu && preview.Ok && CthulhuRite.RiteMonthsFor(After()) > CthulhuRite.RiteMonthsFor(s)
                            ? $"The final rite will need {CthulhuRite.RiteMonthsFor(After())} mo." : "");
                case "recruit":
                case "expand":
                    string faithful = "+" + Format.Count(Math.Min(id == "expand" ? Balance.ExpandAmount : s.God.Gathering(r, regionId), Derived.Recruitable(r))) + " faithful";
                    string trace = id == "recruit" ? $"+{Gain(r.Exposure, Balance.RecruitExposure)} Exposure" : preview.Ok ? Exposure() : "";
                    string shore = id == "expand" && s.Progress is CthulhuProgress && Stories.ShoreClosed(s, regionId)
                        ? $" The passage costs {preview.Influence} Influence until {Format.Date(Balance.ClosedShoreMonths)}." : "";
                    if (id == "expand" && preview.Awareness > 0)
                        shore += $" Past {Balance.QuietCells} cells the world notices each new one, by {Js.Num(Balance.CellAwareness)} more every time.";
                    else if (id == "expand" && GameData.RegionIds.Count(c => s.Regions[c].Population.Followers > 0) + 1 == Balance.QuietCells)
                        shore += $" This is the last cell the world will not notice: the next adds {Js.Num(Balance.CellAwareness)} world awareness.";
                    return (faithful + " · " + trace, faithful + (id == "expand" ? " in a hidden cell." : ".") + shore, trace == "" ? "" : trace + ".");
                case "counter":
                case "silence":
                    string hush = $"Threat ends · hushed for {preview.GraceMonths} mo";
                    return (hush, hush + ".", (id == "silence" ? $"+{Gain(r.Exposure, Balance.SilenceExposure)} Exposure. " : "") + ReturnTime(s, id));
                case "scatter":
                    var terms = ScatterTerms(r);
                    string loss = terms.loss + $"No recruits · −{Js.Fixed(Derived.RegionIncome(r), 2)} INF/mo."
                        + (r.Site.Invested && !preview.HaltsRite ? " Altar stalls." : "") + (r.Public ? " Open worship ends." : "");
                    return ("Threat ends · no recruits or income", terms.effect, loss + " " + ReturnTime(s, id));
                case "conceal":
                    int cd = GameEngine.ConcealWorldCooldown(s);
                    double removed = r.Exposure - Math.Max(GameEngine.EvidenceFloor(r), r.Exposure - s.God.Concealment(regionId));
                    string local = removed <= 0 ? "" : $"−{Change(removed)} Exposure";
                    bool world = cd == 0 && s.Awareness > 0;
                    string veil = world ? $"−{Change(Math.Min(Balance.ConcealAwareness, s.Awareness))} Awareness" : "";
                    string relief = local == "" ? veil : world ? local + " · " + veil : local;
                    string rest = world ? $"World concealment rests for {GameEngine.ConcealWorldMonths(s)} mo." : "";
                    if (removed < 0 && preview.Ok) rest = $"+{Change(-removed)} Exposure. " + rest;
                    return (relief, relief == "" ? "No removable traces here." : relief + ".", rest);
                case "sacrifice":
                    string dread = $"+{Gain(s.Dread, GameEngine.SacrificeDread(s), Balance.DreadCap)} Dread";
                    string madness = $"+{Gain(r.Madness, GameEngine.SacrificeMadness(s))} Madness";
                    string risk = preview.Ok ? Exposure() + "." + LostSupport() : preview.OtherRisk;
                    if (preview.Ok && r.Population.Followers > preview.Followers && r.Madness < Balance.MadnessHigh && Cell().Madness >= Balance.MadnessHigh)
                        risk += $" +{Js.Num(Balance.MadnessAwareness)} Awareness/mo from Madness.";
                    return (dread + " · " + madness, dread + " and " + madness + ". "
                        + $"Net income becomes {Js.Fixed(Derived.NetIncomeAfterLoss(s, r, preview.Followers, preview.Awareness), 2)} Influence/mo.", risk);
                case "manifest":
                    string fever = $"+{Gain(r.Madness, Balance.ManifestMadness)} Madness";
                    string believers = "+" + Format.Count(Math.Min(r.Population.Deniers, Derived.ManifestDeniers(regionId))
                        + Math.Min(r.Population.Unaware, Derived.ManifestUnaware(regionId))) + " believers";
                    string refund = s.God.ManifestDread(regionId) > 0
                        ? $" +{Gain(s.Dread - preview.Dread, s.God.ManifestDread(regionId), Balance.DreadCap)} Dread from the stones." : "";
                    string danger = preview.Ok ? Exposure() + "." + Vale() : "";
                    if (r.Madness + Balance.ManifestMadness >= Balance.MadnessHigh)
                        danger += $" +{Js.Num(Balance.MadnessAwareness)} Awareness/mo from Madness.";
                    return (believers + " · " + fever, believers + "." + refund, $"{danger} {fever}. Belief can fuel resistance.".TrimStart());
                case "bury":
                    string drop = $"−{Change(Math.Min(s.God.Burial(regionId), s.Awareness))} world awareness";
                    string bribe = $"+{Gain(r.Exposure, Balance.BuryExposure)} Exposure";
                    return (bribe, drop + ". Concealment remains unspent.", $"{bribe}. The next buried dossier costs {preview.Influence + GameEngine.BuryStep(s)} Influence.");
                case "restore":
                    int months = GameEngine.RestoreMonths(s, regionId);
                    bool contingency = GameEngine.HasTalent(s, "contingency");
                    string scar = contingency ? "" : $"+{Gain(r.Exposure, Balance.RestoreExposure)} Exposure.";
                    int lost = Math.Min(r.Site.Recoverable, GameEngine.SiteMonths(s) - r.Site.Progress) - months;
                    if (preview.Ok && lost > 0) scar += $" {lost} mo remain lost.";
                    return (contingency ? "No new Exposure" : scar,
                        months > 0 ? $"+{months} mo of altar preparation." : contingency ? "Recover every lost month." : "Recover half the lost months, rounded up.",
                        scar);
                case "prepare":
                    string tribute = $"{Js.Num(Balance.SiteUpkeep)} INF/mo while funded";
                    string lodge = preview.Ok && r.Threat == null && Cell().Threat != null ? $" Lodge in {Cell().Threat.DueMonth - s.ElapsedMonths} mo." : "";
                    string floor = preview.Ok ? $" Exposure stays at least {Js.Num(GameEngine.EvidenceFloor(Cell()))}%." : "";
                    string timing = s.ElapsedMonths > GameEngine.LatestSiteStart(s)
                        ? $"Allow {Forecast.NewSiteMonths(s, r)} mo with acceleration, then {CthulhuRite.MonthsToHold(s)} mo for the rite."
                        : $"Keep local support for {GameEngine.SiteMonths(s)} mo of preparation. Madness can hasten the work.";
                    if (s.Progress is CthulhuProgress cult && !cult.Legacy)
                        timing += $" An altar ready before alignment holds back 1 point of the lodges’ seal every {Containment.VigilMonths} mo. Three ready together put the rite 1 mo ahead every {CthulhuRite.WatchMonths} unbroken mo.";
                    return ($"Prepare site · {tribute}", timing, tribute + "." + floor + lodge + " Missed upkeep stalls the altar.");
                case "exploit" when preview.Ok:
                    string omen = r.Opportunity.Kind == "nightmare" ? $"+{Change(After().Dread - s.Dread)} Dread"
                        : $"+{Cell().Site.Progress - r.Site.Progress} mo of altar preparation";
                    return (omen, omen + " once.", "");
                case "convert" when preview.Ok:
                    string patron = r.Opportunity.Kind == "celebrity" ? $"+{Js.Num(Balance.PatronInfluence)} INF/mo" : "Delay new inquiries";
                    return (patron + " · " + Exposure(), patron + " while their allegiance stays hidden.", Exposure() + ".");
                case "reveal_figure" when preview.Ok:
                    int progress = Cell().Site.Progress - r.Site.Progress;
                    string unmasked = Recruits() + (progress > 0 ? $" · +{progress} mo of altar preparation" : "");
                    return (unmasked, unmasked + ".", $"{Exposure()}. {Delay()}");
                case "devour":
                    string end = r.Threat == null ? "" : r.Threat.Kind == "occult" ? "Stop the lodge. "
                        : $"End the {Notes.ThreatTag[r.Threat.Kind].ToLowerInvariant()}. ";
                    return (end + "Erase traces", end + "Erase removable Exposure.", LostSupport().Trim());
                case "prophecy" when preview.Ok:
                    string target = Deep.Decoy(s, regionId);
                    string name = GameData.Regions[target].Name;
                    string site = s.Regions[target].Site.Invested ? $" ({Notes.SiteState(s, s.Regions[target])} site)" : "";
                    string move = r.Threat == null ? "Vale" : Notes.ThreatTag[r.Threat.Kind].ToLowerInvariant()
                        + (s.InspectorRegion == regionId ? " and Vale" : "");
                    string deadline = r.Threat != null && s.InspectorRegion == regionId
                        ? $"{Notes.ThreatTag[r.Threat.Kind]} in {r.Threat.DueMonth - s.ElapsedMonths} mo, Vale in {s.InspectorDue - s.ElapsedMonths} mo."
                        : $"Due in {(r.Threat?.DueMonth ?? s.InspectorDue) - s.ElapsedMonths} mo.";
                    string diverted = Change(After().Regions[target].Exposure - s.Regions[target].Exposure);
                    string cold = s.InspectorRegion == regionId && Notes.HasTrail(s) ? " The clue goes cold." : "";
                    return ($"Divert to {name}", $"Divert {move} to {name}{site}." + cold, $"{deadline} +{diverted} Exposure in {name}.");
                case "intercept" when preview.Ok && Investigation.CanDivert(s, regionId):
                    return ("Vale comes here · " + Exposure(), preview.Effect, preview.OtherRisk);
                case "corrupt" when preview.Ok:
                    string bought = $"Vale stays away for {After().InspectorDue - s.ElapsedMonths} mo";
                    return (bought, bought + (Notes.HasTrail(s) ? ". The clue goes cold." : "."), r.Threat == null ? "" : "The inquiry remains.");
                case "consume" when preview.Ok:
                    string rite = $"+{After().Cthulhu().FinalProgress - s.Cthulhu().FinalProgress} mo of the rite";
                    return (rite, rite + ". The last beat still needs three standing altars.",
                        $"{Format.Count(Math.Ceiling(r.Population.Followers))} faithful lost." + (r.Site.Invested ? " Altar destroyed." : ""));
                case "whisper" when preview.Ok:
                    var source = GameData.RegionIds.FirstOrDefault(n => n != regionId && After().Regions[n].Madness > s.Regions[n].Madness);
                    string sender = source == null ? "" : $" +{Change(After().Regions[source].Madness - s.Regions[source].Madness)} Madness in {GameData.Regions[source].Name}.";
                    return (Recruits(), preview.Effect,
                        $"+{Change(Cell().Madness - r.Madness)} Madness here." + sender);
                case "vision" when preview.Ok:
                    string vision = $"+{Cell().Site.Progress - r.Site.Progress} mo of altar preparation";
                    return (vision, vision + ".", $"Lodge · severity {Cell().Threat.Severity} · due in {Cell().Threat.DueMonth - s.ElapsedMonths} mo.");
                case "link" when preview.Ok:
                    var linked = GameData.Regions[regionId].Adjacent.Where(n => Derived.Present(s.Regions[n])).ToArray();
                    string joined = $"+{Format.Count(linked.Sum(n => After().Regions[n].Population.Followers - s.Regions[n].Population.Followers))} faithful across {linked.Length} {(linked.Length == 1 ? "cell" : "cells")}";
                    string bonus = After().Dread > s.Dread - preview.Dread ? $" +{Change(After().Dread + preview.Dread - s.Dread)} Dread." : "";
                    return (joined, joined + " · " + string.Join(", ", linked.Select(n => GameData.Regions[n].Name)) + "." + bonus,
                        $"Up to +{Change(linked.Max(n => After().Regions[n].Exposure - s.Regions[n].Exposure))} Exposure and +{Change(linked.Max(n => After().Regions[n].Madness - s.Regions[n].Madness))} Madness per linked cell." + (Notes.HasTrail(s) ? " " + Investigation.DecoyRisk(s, regionId) : Vale()));
                default:
                    return ("", preview.Effect, preview.OtherRisk);
            }
        }

        public static string BlockerLong(string canonical)
        {
            if (string.IsNullOrEmpty(canonical)) return "";
            if (canonical == "Establish a cult here first.") return "Seed a hidden cell in this realm first.";
            if (canonical == "This region already has a cell.") return "The faithful already gather in this realm.";
            if (canonical == "Requires a cult in an adjacent region.") return "The whisper can only cross from a bordering cell.";
            if (canonical == "No approaching threat in this region.") return "No hunter moves against this realm as yet.";
            if (canonical == "Requires an active nightmare or eclipse.") return "Awaits a plague of dreams or a lightless eclipse here.";
            if (canonical == "An eclipse needs an unfinished ritual site.") return "An eclipse can only hasten an unfinished altar.";
            if (canonical == "Requires an unconverted prominent-person opportunity.") return "Awaits an unclaimed person of note in this realm.";
            if (canonical == "Requires a secretly converted figure.") return "Requires a hidden servant already sworn to the cult.";
            if (canonical == "Prepare a local ritual site to receive their awakening contribution.") return "Consecrate a local altar first to receive their tribute.";
            if (canonical == "This site's preparation is already funded.") return "An altar is already under consecration here.";
            if (canonical == "Everyone here already believes.") return "No skeptic remains in this realm to break.";
            if (canonical == "No recruits available. Use a manifestation to change disbelief.") return "No willing souls remain. Unleash a manifestation to shatter disbelief.";
            if (canonical == "Nothing to bury: the world has not noticed you.") return "Nothing to bury: the waking world remains blind to you.";
            if (canonical == "Nothing to conceal. Public rites remain visible.") return "No fresh traces remain to efface; open altars stay in plain sight.";
            if (canonical.StartsWith("Nothing to conceal here. The world effect returns in ", StringComparison.Ordinal))
                return canonical.Replace("Nothing to conceal here. The world effect returns in ", "No local traces remain. World concealment returns in ");
            if (canonical == "No lost preparation to restore here.") return "No occultist scarring mars this altar.";
            if (canonical == "This site is already prepared.") return "This altar already stands fully consecrated.";
            if (canonical == "Worship is already public.") return "The faithful already chant in the open.";
            if (canonical == "This cult is already underground.") return "This cell already keeps to the shadows.";
            if (canonical == "The Great Procession does not turn back underground.") return "The Great Procession never retreats into shadow.";
            if (canonical.StartsWith("The flock is scattered for ", StringComparison.Ordinal))
                return canonical.Replace("The flock is scattered for ", "The flock remains dispersed in hiding for ");
            if (canonical.StartsWith("Too late: preparation needs ", StringComparison.Ordinal))
                return canonical.Replace("Too late: preparation needs ", "Too late: consecration demands ").Replace("remain.", "remain before the stars part.");
            return canonical;
        }

        static readonly Dictionary<string, string> ThreatDisplayNames = new Dictionary<string, string>
        {
            ["investigation"] = "Inquirers trace the queer dreams",
            ["raid"] = "Constables prepare a nocturnal raid",
            ["occult"] = "A rival lodge hunts the ritual site",
        };

        static readonly Dictionary<string, string> OpportunityDisplayNames = new Dictionary<string, string>
        {
            ["nightmare"] = "A plague of sunken dreams",
            ["eclipse"] = "A sickly, lightless eclipse",
            ["celebrity"] = "A fevered artist dreams of sunken stone",
            ["politician"] = "A minister pores over forbidden folios",
        };

        public static string ThreatName(string kind) => ThreatDisplayNames.TryGetValue(kind, out string v) ? v : GameData.ThreatNames[kind];
        public static string OpportunityName(string kind) => OpportunityDisplayNames.TryGetValue(kind, out string v) ? v : GameData.OpportunityNames[kind];

        public static string ValeRisk(GameState s) => s.God.Victory.UsesRite
            ? "Vale adds up to 12 Exposure and can seize up to 3 months of site preparation or trigger a local threat."
            : "Vale adds up to 12 Exposure and can trigger a local threat.";

        public static string ThreatDescribe(GameState s, RegionState r)
        {
            ThreatConsequences c = Threats.Consequences(s, r);
            if (r.Threat == null) return "No hunter approaches.";
            var effects = new List<string>
            {
                "Lose " + Js.Num(Math.Ceiling(c.Followers)) + " faithful",
                "tribute −" + Js.Fixed(c.IncomeLost, 2) + " Influence/month",
            };
            if (c.PreparationLost != 0) effects.Add("altar loses " + Format.Months(c.PreparationLost));
            if (c.DestroysCell) effects.Add(r.Site.Invested ? "cell and altar razed" : "cell razed");
            else if (c.InterruptsSite) effects.Add("altar silenced for the final rite");
            if (c.ExposureAdded != 0) effects.Add("Exposure +" + Js.Num(c.ExposureAdded));
            if (c.AwarenessAdded != 0) effects.Add("world awareness +" + Js.Num(Math.Round(c.AwarenessAdded, 2)));
            return string.Join(" · ", effects) + ".";
        }

        public static string TalentDescription(TalentDefinition talent)
        {
            switch (talent.Id)
            {
                case "swelling_flock":
                    return "The whisper passes from tenement to harbor, from sleeper to sleeper. Automatic recruitment +" + Pct(Balance.SwellingFlockRecruitment) + ".";
                case "open_worship":
                    return F("Let them chant in the thoroughfares — merely one queer sect among a hundred. Public cells recruit ×{0} instead of ×{1}, world awareness no longer slows them, and waking eyes cease to count their numbers toward monthly awareness.",
                        Js.Num(Balance.OpenWorshipRecruitment), Js.Num(Balance.PublicRecruitment));
                case "martyrs":
                    return F("Every devotee the constables drag away goes smiling into the black. Followers lost to a threat yield 1 Dread for every {0}, and the sated hunters bring no new threat to bordering cells for {1} months.",
                        Js.Num(Math.Round(1.0 / Balance.MartyrDreadPerFollower)), Balance.MartyrGraceMonths);
                case "great_procession":
                    return F("Let the whole waking earth watch them march. If {0} or more realms worship in the open when the final rite begins, it requires {1} months, not {2}. While it endures, each open realm adds +{3} world awareness a month, and no procession retreats into shadow.",
                        Balance.ProcessionPublicRegions, Balance.ProcessionRiteMonths, Balance.FinalMonths, Js.Num(Balance.ProcessionAwareness));
                case "quiet_friends":
                    return F("Magistrates, clerks, and harbor-masters owe favours they dare not name. Threats arrive {0} months later; Obstruct costs a third less.",
                        Balance.QuietFriendsWarning);
                case "sleeper_cells":
                    return F("The faithful know the cellars and the silent signs that call them back. A dispersed cell gathers anew after {0} months, not {1}.",
                        Balance.SleeperScatterMonths, Balance.ScatterMonths);
                case "contingency":
                    return "Rubbings and ciphered notebooks of every rite lie locked in distant vaults. Mending a site recovers every stolen month, not half, and leaves no fresh trace.";
                case "world_forgets":
                    return F("Invoke once per chronicle. Archives turn to ash, witnesses distrust their own waking minds: −{0} world awareness and every active threat dissolves. Every cell vanishes into hiding for {1} months: no recruits, no tribute, no site progress, and any final rite under way halts.",
                        Balance.WorldForgetsAwareness, Balance.WorldForgetsScatterMonths);
                case "red_altars":
                    return F("Terror is a harvest reaped in blood. Sacrifices yield {0} Dread; manifestations cost {1} Dread; Silence costs {2} Dread per severity.",
                        Balance.RedAltarsSacrificeDread, Balance.RedAltarsManifestDread, Balance.SilenceSeverityDreadTerror);
                case "mute_witnesses":
                    return F("Those who glimpsed too much leave neither word nor grave behind. Silencing adds {0} world awareness per severity, not {1}.",
                        Js.Num(Balance.MuteWitnessesSeverityAwareness), Js.Num(Balance.SilenceSeverityAwareness));
                case "scapegoats":
                    return F("Leave the constables a lesser madman to hang. A threat that strikes lowers world awareness by {0} per severity.",
                        Js.Num(Balance.ScapegoatSeverityAwareness));
                case "dreams_of_rlyeh":
                    return F("The dead priest speaks through fractured minds. Sacrifices leave twice the Madness, and each month any realm at {1}+ Madness bleeds +{2} Madness into bordering cells. During the final rite, each sacrifice that leaves three supported sites draws the rite 1 month closer — {4} where Madness is {3}+ — at +{0} world awareness.",
                        Js.Num(Balance.DreamsAwareness), Js.Num(Balance.DreamsSpreadFrom), Js.Num(Balance.DreamsSpread), Js.Num(Balance.DreamsRiteMadness), Balance.DreamsMadRiteMonths);
                default:
                    return talent.Description;
            }
        }

        public static string TalentYield(GameState s, string id)
        {
            if (s == null || id == null || !GameEngine.HasTalent(s, id)) return "";
            if (s.God != OldGods.Cthulhu) return GameEngine.TalentYieldText(s, id);
            string n = Js.Fixed(GameEngine.TalentYieldOf(s, id), 0);
            switch (id)
            {
                case "swelling_flock": return "+" + n + " souls drawn so far";
                case "open_worship": return n + " world awareness averted";
                case "martyrs": return n + " Dread reaped so far";
                case "quiet_friends": return n + " Influence spared so far";
                case "sleeper_cells": return n + " months of hiding spared";
                case "contingency": return n + " altar months recovered";
                case "red_altars": return n + " Dread reaped or spared";
                case "mute_witnesses": return n + " world awareness averted";
                case "scapegoats": return n + " awareness deflected";
                case "great_procession":
                    if (s.Status == "awakening" || GameEngine.IsOver(s) && s.Cthulhu().RiteSites.Count > 0)
                        return s.Cthulhu().RiteMonthsRequired < Balance.FinalMonths
                            ? F("The chant demands {0} months, not {1}", s.Cthulhu().RiteMonthsRequired, Balance.FinalMonths)
                            : F("Too few marched: the chant demands {0} months", s.Cthulhu().RiteMonthsRequired);
                    return F("{0} of {1} realms march in the open; the rite would need {2} months",
                        CthulhuRite.ProcessionRegions(s), Balance.ProcessionPublicRegions, CthulhuRite.RiteMonthsFor(s));
                case "world_forgets":
                    return s.CapstonesUsed.Contains(id) ? "Invoked: −" + n + " awareness erased" : "Unspent";
                case "dreams_of_rlyeh":
                    return s.Status == "awakening" || s.Cthulhu().DreamRiteMonths > 0
                        ? F("+{0} Madness bled · {1} rite months dreamed forward", n, s.Cthulhu().DreamRiteMonths)
                        : "+" + n + " Madness bled so far";
                default: return GameEngine.TalentYieldText(s, id);
            }
        }

        public static string TalentReason(string canonical)
        {
            if (string.IsNullOrEmpty(canonical)) return "";
            if (canonical.StartsWith("Closed for this run: the cult chose ", StringComparison.Ordinal))
                return canonical.Replace("Closed for this run: the cult chose ", "Sealed shut: the cult swore ");
            if (canonical == "Every seal of this run is spent.") return "Every seal of this chronicle is broken.";
            return canonical;
        }

        public static string InvokeReason(string canonical)
        {
            if (canonical == "The world has nothing to forget yet.") return "The waking world holds nothing to forget as yet.";
            if (canonical == "Already invoked this run.") return "Already invoked in this chronicle.";
            return canonical ?? "";
        }

        public static string InvokeRisk(GameState s, string talentId)
        {
            if (talentId != "world_forgets") return GameEngine.InvokeRisk(s, talentId);
            string risk = F("Every cell vanishes into hiding for {0} months: no recruits, no tribute, no altar progress. Open worship ceases.", Balance.WorldForgetsScatterMonths);
            if (s != null && s.Status == "awakening") risk += F(" The final rite halts for {0} months.", Balance.WorldForgetsScatterMonths);
            return risk;
        }

        public static string InvokeEffect(GameState s, TalentDefinition talent)
        {
            if (talent.Id != "world_forgets") return TalentDescription(talent);
            int beforeAware = (int)Math.Floor(s.Awareness);
            int drop = (int)Math.Floor(Math.Min(Balance.WorldForgetsAwareness, s.Awareness));
            int afterAware = (int)Math.Floor(Math.Max(0.0, s.Awareness - Balance.WorldForgetsAwareness));
            int activeThreats = GameData.RegionIds.Count(id => s.Regions[id].Threat != null);
            return $"Strips {drop} world awareness ({beforeAware}% → {afterAware}%) and unravels {activeThreats} approaching {(activeThreats == 1 ? "threat" : "threats")}.";
        }

        public static string SiteLabel(GameState s, RegionState r)
        {
            int siteMonths = GameEngine.SiteMonths(s);
            if (!r.Site.Invested) return "No altar funded";
            if (r.Site.Dormant) return "Dormant · tribute unpaid";
            if (r.Scattered) return "Stalled · flock dispersed";
            if (!Derived.Supported(r)) return $"Broken · {Format.Count(r.Population.Followers)}/{Js.Num(Derived.SiteRequirement(r))} faithful";
            return r.Site.Progress >= siteMonths ? "Site ready" : F("Preparing · {0}/{1} months", r.Site.Progress, siteMonths);
        }

        public static string MysticismNote(string regionId)
        {
            int mysticism = GameData.Regions[regionId].Mysticism;
            string label = mysticism > Balance.MysticismPivot ? "Superstitious" : mysticism < Balance.MysticismPivot ? "Skeptical" : "Wavering";
            double awareness = Derived.ManifestAwareness(regionId);
            return F("{0}: an unnatural manifestation here stirs {1} world awareness{2} and breaks up to {3} deniers and {4} unaware into belief.",
                label, Js.Num(awareness), awareness != Balance.ManifestAwareness ? ", not " + Js.Num(Balance.ManifestAwareness) + "," : "",
                Derived.ManifestDeniers(regionId), Derived.ManifestUnaware(regionId));
        }

        public static string MadnessText(GameState s, string regionId)
        {
            RegionState r = s.Regions[regionId];
            if (r.Population.Followers <= 0 || r.Madness <= 0) return "";
            var parts = new List<string> { "+" + Js.Num(Js.RoundHalfUp(GameEngine.MadnessDread(r) * 10) / 10) + " Dread/month" };
            if (GameEngine.MadnessQuickens(s, regionId))
                parts.Add("altar hastens +" + Js.Num(Js.RoundHalfUp(GameEngine.MadnessHaste(r) * 100)) + "%");
            parts.Add(GameEngine.MadnessHigh(r) && !r.Public && !r.Site.Invested ? "draws occultists" : "raises threat pressure");
            if (GameEngine.MadnessHigh(r)) parts.Add("+" + Js.Num(Balance.MadnessAwareness) + " world awareness/month");
            return string.Join(" · ", parts);
        }

        public static string AwakeningReason(GameState s)
        {
            string raw = CthulhuRite.AwakeningReason(s);
            if (string.IsNullOrEmpty(raw)) return "";
            if (s.Status != "alignment")
                return s.Status == "playing" ? F("The stars align in {0} months.", Balance.PreparationMonths - s.ElapsedMonths) : "The final rite cannot be spoken now.";
            int missing = Balance.RequiredSites - Derived.ReadySites(s);
            var needs = new List<string>();
            if (missing > 0)
            {
                foreach (var site in Forecast.Margin(s).Sites)
                {
                    var r = s.Regions[site.Region];
                    if (site.MonthsLeft == 0 || !site.Supported || r.Site.Dormant || site.Scattered) continue;
                    needs.Add($"{GameData.Regions[site.Region].Name} is ready in {Format.Months(site.MonthsLeft)}.");
                    if (--missing == 0) break;
                }
                if (missing > 0) needs.Add($"Need {missing} more ready {(missing == 1 ? "site" : "sites")} with local support.");
            }
            if (s.Dread < Balance.FinalDread)
                needs.Add($"Gather {Balance.FinalDread - (int)Math.Floor(s.Dread)} more Dread.");
            if (needs.Count > 0) return string.Join(" ", needs);
            return raw;
        }

        public static string ForecastText(string message)
        {
            if (string.IsNullOrEmpty(message)) return "";
            string text = Format.ForecastCopy(message);
            text = text.Replace("The world hunts ritual sites; keep Influence and Dread to answer it.",
                "Hunters now scour the earth for your altars; hold Influence and Dread.");
            text = Regex.Replace(text, @"Threats against ritual sites intensify in (\d+) months\.",
                "In $1 months hunters will close upon your altars.");
            text = text.Replace("Site upkeep exceeds income.", "Altar tribute exceeds income.");
            text = text.Replace("Restore three supported sites now.", "Sustain three ready sites now.");
            text = Regex.Replace(text, @"Preparation is too late: these sites need (\d+) months, then the final rite needs (\d+)\. Accelerate preparation or the window closes (\d+) months too soon\.",
                "Too late unhastened: these altars need $1 months, then the rite $2; hasten them or the stars part $3 months too soon.");
            text = text.Replace("The stars are right — begin the final rite. ", "The stars are right — unseal the final rite. ");
            text = Regex.Replace(text, @"Funded sites need up to (\d+) more preparation months\. ", m => $"Consecrating altars need up to {m.Groups[1].Value} more month{(m.Groups[1].Value == "1" ? "" : "s")}. ");
            text = Regex.Replace(text, @"Fund (\d+) more ritual site(s?)\. ", "Fund $1 more altar$2. ");
            text = Regex.Replace(text, @"months left to start new sites without acceleration\. ", "months left to fund new altars without haste. ");
            text = text.Replace("New sites now need acceleration to finish in time. ", "Fresh altars now require Madness, an eclipse, or an unmasked servant to finish in time. ");
            text = Regex.Replace(text, @"Allow (\d+) months of preparation plus (\d+) for the final rite\.", "Allow $1 months of consecration plus $2 for the final rite.");
            return text;
        }

        /// <summary>Renders canonical Awakening.Core chronicle entries in period Lovecraftian prose.</summary>
        public static string Chronicle(OldGod god, string message)
        {
            if (string.IsNullOrEmpty(message)) return "";
            if (god != OldGods.Cthulhu) return message;
            if (message == god.Victory.ConcededReason)
                return "The cult yields the stars to silence. Its cells dissolve into coastal rumor, and in sunken R'lyeh the dead priest dreams on.";
            if (message == god.Victory.VictoryReason)
                return "Three unbroken altars unsealed the abyss. Beneath the black Pacific, R'lyeh rises and Cthulhu wakes.";
            if (message == god.Victory.AwarenessReason)
                return "The world knows. Constables and scholars hunt every cell to ash, and the drowned rite dies unspoken.";

            Match m;
            m = Regex.Match(message, @"^A hidden congregation gathers in (.+)\. The alignment is (\d+) months away\.$");
            if (m.Success) return F("A clandestine congregation gathers in {0}. The stars align in {1} months.", m.Groups[1].Value, m.Groups[2].Value);

            m = Regex.Match(message, @"^The cult takes up (.+) \((.+)\)\. (.+)$");
            if (m.Success)
            {
                string tail = m.Groups[3].Value == "No talent is undone."
                    ? "No vow is undone."
                    : m.Groups[3].Value.Replace(" is closed for this run.", " is sealed shut forever.");
                return F("The cult breaks the seal of {0} ({1}). {2}", m.Groups[1].Value, m.Groups[2].Value, tail);
            }

            m = Regex.Match(message, @"^The world forgets: −(\d+) world awareness, (\d+) threat\(s\) dissolve\. Every cell goes to ground for (\d+) months\.$");
            if (m.Success)
            {
                int t = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                return F("The world forgets: −{0} awareness slips from memory and {1} {2} unravel. Every cell vanishes into shadow for {3} months.",
                    m.Groups[1].Value, t, t == 1 ? "threat" : "threats", m.Groups[3].Value);
            }

            m = Regex.Match(message, @"^The ritual site in (.+) lies dormant: upkeep of (.+) Influence is unpaid\.$");
            if (m.Success) return F("The altar in {0} lies dormant: its monthly tribute of {1} Influence went unpaid.", m.Groups[1].Value, m.Groups[2].Value);

            m = Regex.Match(message, @"^The flock in (.+) gathers again\.$");
            if (m.Success) return F("From cellars and quiet lanes, the flock in {0} gathers once more.", m.Groups[1].Value);

            m = Regex.Match(message, @"^The ritual site in (.+) is prepared\.$");
            if (m.Success) return F("The stones are set: the site in {0} is ready.", m.Groups[1].Value);

            m = Regex.Match(message, @"^The world senses the coming alignment\. In (\d+) months threats against ritual sites will intensify; keep Influence in reserve\.$");
            if (m.Success) return F("An uneasy dread ripples through waking minds. In {0} months hunters will redouble their search for your altars; keep Influence in reserve.", m.Groups[1].Value);

            m = Regex.Match(message, @"^The stars align\. Time is paused\. You have (\d+) months to complete the awakening\.$");
            if (m.Success) return F("The stars are right. Time stands still. {0} months remain to unseal sunken R'lyeh.", m.Groups[1].Value);

            m = Regex.Match(message, @"^The Great Procession begins: (\d+) regions walk in the open\. Maintain three supported sites for (\d+) months\.$");
            if (m.Success) return F("The Great Procession begins: {0} realms march beneath the open sky. Sustain three ready sites for {1} months.", m.Groups[1].Value, m.Groups[2].Value);

            m = Regex.Match(message, @"^The final rite begins\. Maintain three supported sites for (\d+) months\.$");
            if (m.Success) return F("The final rite begins across the darkened sea. Sustain three ready sites for {0} months.", m.Groups[1].Value);

            m = Regex.Match(message, @"^The alignment has passed\. (\d+)/3 sites supported; final rite (\d+)/(\d+) months\.$");
            if (m.Success) return F("The alignment has passed and the heavens drift apart. {0}/3 sites stood supported; the final rite reached {1}/{2} months.", m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value);

            foreach (var pair in GameData.ThreatNames)
            {
                if (message.StartsWith(pair.Value + " in ", StringComparison.Ordinal))
                {
                    string rest = message.Substring(pair.Value.Length);
                    rest = rest.Replace(". Respond within ", ". Answer within ").Replace(". If ignored: ", ", lest: ");
                    rest = rest.Replace("followers", "faithful").Replace("income −", "tribute −").Replace("ritual −", "altar −");
                    return ThreatName(pair.Key) + rest;
                }
            }

            foreach (var pair in GameData.OpportunityNames)
            {
                if (message.StartsWith(pair.Value + " in ", StringComparison.Ordinal))
                {
                    string rest = message.Substring(pair.Value.Length);
                    return OpportunityName(pair.Key) + rest.Replace(". Opportunity lasts 8 months.", ". The sign endures 8 months.");
                }
                if (message.StartsWith(pair.Value + " passes in ", StringComparison.Ordinal))
                {
                    string region = message.Substring((pair.Value + " passes in ").Length).TrimEnd('.');
                    if (pair.Key == "celebrity") return $"In {region}, the artist wakes. The vision of sunken stone is lost.";
                    if (pair.Key == "politician") return $"In {region}, the minister closes the forbidden folios and slips away.";
                    return F("{0} fades from {1} unclaimed.", OpportunityName(pair.Key), region);
                }
            }

            m = Regex.Match(message, @"^(.+) loses (\d+) followers to (investigation|raid|occult); income −([0-9.]+)/month\.(.*)$");
            if (m.Success)
            {
                string kind = m.Groups[3].Value == "investigation" ? "inquiry" : m.Groups[3].Value == "raid" ? "nocturnal raid" : "rival occultists";
                string detail = m.Groups[5].Value
                    .Replace(" The cell and any ritual site are destroyed.", " Both cell and altar are razed to ash.")
                    .Replace(" Ritual support is interrupted.", " Support for the altar breaks.")
                    .Replace(" The martyrs feed the dark:", " Martyrs go smiling into the black:")
                    .Replace(" The hunters are sated: neighbouring cells draw no new threat", " The hunters are sated: bordering cells stay hushed")
                    .Replace(" Scapegoats take the blame:", " Scapegoats bear the charge:");
                detail = Regex.Replace(detail, @" Ritual loses (\d+) preparation months\.", " The defaced rite loses $1 months.");
                return F("The {0} strikes {1}: {2} faithful are lost; tribute falls −{3}/month.{4}",
                    kind, m.Groups[1].Value, m.Groups[2].Value, m.Groups[4].Value, detail);
            }

            foreach (var pair in god.Actions)
            {
                string prefix = pair.Value.Name + " · ";
                if (message.StartsWith(prefix, StringComparison.Ordinal))
                {
                    string rest = message.Substring(prefix.Length);
                    int dot = rest.IndexOf(". ", StringComparison.Ordinal);
                    if (dot > 0)
                    {
                        string region = rest.Substring(0, dot);
                        string tail = rest.Substring(dot + 2);
                        if (tail == pair.Value.Description) tail = ActionDescription(god, pair.Key);
                        else
                        {
                            if (pair.Key == "sacrifice")
                            {
                                tail = Regex.Replace(tail, @"(\d+) → (\d+)/(\d+) faithful\. Target for an altar\.",
                                    "$2 of $1 faithful remain. An altar here needs $3.");
                                tail = Regex.Replace(tail, @"Madness here \+([\d.]+) \((\d+)\)\.", "Madness rises by $1 to $2.");
                                tail = tail.Replace("Net Influence/mo now ", "Monthly net income in Influence · ");
                            }
                            tail = tail.Replace("The threat finds nobody.", "The hunters find empty rooms.")
                                .Replace("The threat ends tonight. No new threat here for ", "The threat dies tonight. No fresh inquiry rises here for ")
                                .Replace("preparation months recovered.", "altar months mended.")
                                .Replace("followers remain; income falls by ", "faithful remain; tribute falls by ")
                                .Replace("followers; +", "faithful; +")
                                .Replace("Concealment's own world effect is not spent.", "Concealment's own veil remains unspent.");
                        }
                        return ActionName(god, pair.Key) + " · " + region + ". " + tail;
                    }
                    return ActionName(god, pair.Key) + " · " + rest;
                }
            }

            return message;
        }
    }
}
