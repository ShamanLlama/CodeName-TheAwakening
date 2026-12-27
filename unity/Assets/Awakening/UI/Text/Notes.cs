using System;
using System.Collections.Generic;
using System.Linq;
using Awakening.Core.Rules;

namespace Awakening.UI
{
    /// <summary>How a finished run ended.</summary>
    public sealed class Ending
    {
        public string Cause = "";
        public string Fact = "";
        public readonly List<(bool ok, string name, string detail)> Checks = new List<(bool, string, string)>();
        public readonly List<string> Advice = new List<string>();
    }

    /// <summary>One dated milestone for a player's first runs, derived from state and calendar.</summary>
    public sealed class GoalStep
    {
        public string Id = "";
        public string Title = "";
        public string Detail = "";
        public int DeadlineMonth = -1;
        public bool Done;
        public bool Overdue;
        /// <summary>The case-file action this step asks for; its row is marked while the step is active.</summary>
        public string Action = "";
    }

    /// <summary>
    /// Short player-facing wording derived from the rules: first-time notes, case-file tab guide,
    /// first-run milestones, the headline of the ritual timetable, threat consequences, one-line
    /// reasons an action is unavailable, and the account of how a run ended. Nothing here changes
    /// the rules. Port of godot/ui/notes.gd.
    /// </summary>
    public static class Notes
    {
        public const string TabsHintId = "file_tabs";
        public const string TabsHintTitle = "Reading the dossier";
        public const string TabsHintText = "CULT expands cells, effaces traces, and answers hunters. RITES distills Dread from blood and raises altars. DEEP calls on prepared altars and turns hunters aside. OMENS claims fleeting dreams, eclipses, and mortals of note.";
        public const string RiteDoomedHeadline = "The stars will pass without you";

        static readonly Dictionary<string, string> ShortRegions = new Dictionary<string, string>
        {
            ["north_america"] = "N. America",
            ["latin_america"] = "S. America",
            ["europe"] = "Europe",
            ["africa"] = "Africa",
            ["middle_east"] = "W. Asia",
            ["south_asia"] = "S. Asia",
            ["east_asia"] = "E. Asia",
            ["oceania"] = "Oceania",
        };

        static int SiteMonths(GameState s) => s != null ? GameEngine.SiteMonths(s) : Balance.SiteMonths;
        static bool IsRiteStartLog(LogEntry e) =>
            e.Message.StartsWith("The final rite begins.", StringComparison.Ordinal)
            || e.Message.StartsWith("The Great Procession begins:", StringComparison.Ordinal);

        /// <summary>Human-readable label for a Forecast.Rite blocker reason.</summary>
        public static string RiteBlockerReason(string reason)
        {
            switch (reason)
            {
                case "scattered": return "dispersed";
                case "unsupported": return "lacks faithful";
                case "dormant": return "dormant (unpaid tribute)";
                case "destroyed": return "razed";
                case "unprepared": return "unconsecrated";
                default: return reason ?? "";
            }
        }

        /// <summary>One-line summary of the regions and reasons halting the final rite.</summary>
        public static string RiteHaltedSummary(RiteStatus rite, bool compact = false)
        {
            if (rite == null || rite.Blockers == null || rite.Blockers.Count == 0) return "";
            return string.Join(" · ", rite.Blockers.Select(b =>
            {
                string name = compact && ShortRegions.TryGetValue(b.Region, out string shortName)
                    ? shortName
                    : GameData.Regions[b.Region].Name;
                string why = compact && b.Reason == "dormant" ? "dormant" : RiteBlockerReason(b.Reason);
                return $"{name}: {why}";
            }));
        }

        /// <summary>Short stamp for Conceal while its global awareness reduction is resting, or "".</summary>
        public static string ConcealGlobalStamp(GameState s)
        {
            int cd = GameEngine.ConcealWorldCooldown(s);
            return cd > 0 ? $"GLOBAL EFFECT IN {cd} MO" : "";
        }

        /// <summary>Prominence tier for the rite margin strip: none, quiet, tight, doomed, or rite.</summary>
        public static string RiteBandLevel(GameState s, RiteMargin margin, RitualForecast forecast)
        {
            if (s == null || s.Status == "placing" || GameEngine.IsOver(s)) return "none";
            if (margin.Started) return "rite";
            if (!margin.Fits) return "doomed";
            int latestSite = GameEngine.LatestSiteStart(s);
            bool tightMargin = margin.EarliestStart >= 0 && margin.Margin <= 6;
            bool tightUnfunded = margin.EarliestStart < 0 && latestSite - s.ElapsedMonths <= 24;
            bool anyStalled = margin.Sites.Any(site => !site.Supported || site.Scattered || s.Regions[site.Region].Site.Dormant);
            if (tightMargin || tightUnfunded || anyStalled || forecast.Urgent) return "tight";
            if (margin.Sites.Count > 0 || s.ElapsedMonths >= 72) return "quiet";
            return "none";
        }

        public static string RiteWarningHeadline(RiteMargin margin) =>
            margin.ProcessionInfluenceShortfall > 0 ? "The procession lacks funds" : RiteDoomedHeadline;

        /// <summary>Why the current plan cannot fit before the alignment closes.</summary>
        public static string RiteDoomedCause(GameState s, RiteMargin margin)
        {
            if (margin.ProcessionInfluenceShortfall is int shortfall) return CthulhuRite.ProcessionAdvice(s, shortfall);
            int riteMonths = CthulhuRite.RiteMonthsFor(s);
            if (s.ElapsedMonths > margin.LatestStart)
            {
                int left = Math.Max(0, Balance.Deadline - s.ElapsedMonths);
                if (Derived.ReadySites(s) >= Balance.RequiredSites && s.Dread < Balance.FinalDread)
                    return $"Only {Format.Months(left)} remain before {Format.Date(Balance.Deadline)}; the final rite demands {riteMonths} months and {Balance.FinalDread} Dread.";
                return $"Only {Format.Months(left)} remain before {Format.Date(Balance.Deadline)}; the final rite demands {riteMonths} months and can no longer close before the stars part.";
            }
            if (margin.Sites.Count < Balance.RequiredSites)
                return $"Only {margin.Sites.Count} of {Balance.RequiredSites} sites stand consecrated; no fresh altar can be readied before the {Format.Date(margin.LatestStart)} reckoning.";
            SiteMargin third = margin.Sites[Balance.RequiredSites - 1];
            int lateBy = Math.Max(1, margin.EarliestStart - margin.LatestStart);
            if (third.Scattered)
                return $"The flock in {GameData.Regions[third.Region].Name} lies dispersed in hiding; the third altar misses the {Format.Date(margin.LatestStart)} reckoning by {Format.Months(lateBy)}.";
            return $"The third altar requires {Format.Months(third.MonthsLeft)} more consecration, missing the {Format.Date(margin.LatestStart)} reckoning by {Format.Months(lateBy)} with no omen left to hasten it.";
        }

        /// <summary>
        /// The calendar deadline in the ledger. The adjacent timetable gives the remaining months.
        /// </summary>
        public static (string text, string level) NextDeadline(GameState s)
        {
            int month = s.ElapsedMonths;
            if (!s.God.Victory.UsesRite)
            {
                int left = Balance.Deadline - month;
                return ($"{Format.Months(left).ToUpperInvariant()} LEFT", GameEngine.CanConcede(s) ? "doomed" : left <= 12 ? "tight" : "calm");
            }
            if (s.Status == "placing") return ($"FUND {Balance.RequiredSites} SITES · {GameEngine.LatestSiteStart(s)} MONTHS", "calm");
            RiteMargin margin = Forecast.Margin(s);
            if (margin.ProcessionInfluenceShortfall > 0) return ("GREAT PROCESSION NEEDS INFLUENCE", "doomed");
            if (!margin.Fits) return ("THE ALIGNMENT SLIPS BEYOND REACH", "doomed");
            if (margin.NeedsProcession) return ("GREAT PROCESSION NEEDED", "tight");
            int missing = Balance.RequiredSites - margin.Sites.Count;
            if (missing > 0)
            {
                int left = GameEngine.LatestSiteStart(s) - month;
                string sites = missing == 1 ? "1 MORE SITE" : $"{missing} MORE SITES";
                if (left < 0) return ($"FUND {sites} · LATE, HASTEN PREPARATION", "doomed");
                return ($"FUND BY {Format.Date(month + left).ToUpperInvariant()}", left <= 12 ? "doomed" : left <= 24 ? "tight" : "calm");
            }
            int toAlignment = Balance.PreparationMonths - month;
            return ($"ALIGNMENT · {Format.Date(Balance.PreparationMonths).ToUpperInvariant()}", toAlignment <= 36 ? "tight" : "calm");
        }

        /// <summary>Months remaining beneath the ritual timetable.</summary>
        public static string RiteMarginLine(GameState s, RiteMargin margin, bool compact = false)
        {
            Func<int, string> mo = n => n + (compact ? " mo" : n == 1 ? " month" : " months");
            int now = s.ElapsedMonths;
            if (margin.ProcessionInfluenceShortfall is int shortfall) return CthulhuRite.ProcessionAdvice(s, shortfall);
            if (margin.Started)
            {
                RiteStatus rite = Forecast.Rite(s);
                int left = Math.Max(0, Balance.Deadline - now);
                int need = Math.Max(0, rite.Required - rite.Progress);
                int slack = left - need;
                string buffer = margin.Fits ? $"{mo(slack)} to spare" : $"{mo(-slack)} short";
                return $"{mo(need)} to finish · {buffer}";
            }
            if (margin.EarliestStart >= 0)
            {
                int wait = Math.Max(0, margin.EarliestStart - now);
                if (wait == 0)
                {
                    if (!margin.Fits) return $"Too late to begin · {mo(-margin.Margin)} short";
                    string buffer = mo(margin.Margin) + " to spare";
                    int missing = Balance.RequiredSites - Derived.ReadySites(s);
                    if (missing > 0)
                        return $"Restore support at {missing} {(missing == 1 ? "site" : "sites")} · {buffer}";
                    if (s.Dread < Balance.FinalDread)
                        return $"Need {Balance.FinalDread - (int)Math.Floor(s.Dread)} more Dread · {buffer}";
                }
                string begin = wait == 0 ? "Rite can begin now" : $"Rite can begin in {mo(wait)}";
                if (!margin.Fits) return $"{begin} · {mo(-margin.Margin)} too late";
                if (margin.Margin < 0) return $"{begin} · needs acceleration ({mo(-margin.Margin)})";
                return $"{begin} · {mo(margin.Margin)} to spare";
            }
            string head = $"{margin.Sites.Count} funded · {Derived.ReadySites(s)} ready";
            int fundLeft = GameEngine.LatestSiteStart(s) - now;
            if (!margin.Fits) return $"{head} · the window has closed";
            if (fundLeft < 0) return $"{head} · too late without acceleration";
            return $"{head} · fund the rest within {mo(fundLeft)}";
        }

        /// <summary>Compact label for one funded site chip in the rite margin strip.</summary>
        public static string SiteChipText(GameState s, SiteMargin site, bool compact)
        {
            RegionState r = s.Regions[site.Region];
            string name = compact && ShortRegions.TryGetValue(site.Region, out string shortName) ? shortName : GameData.Regions[site.Region].Name;
            if (r.Site.Dormant) return $"× {name} · dormant";
            if (site.Scattered) return $"× {name} · dispersed ({r.ScatteredUntil - s.ElapsedMonths}m)";
            if (!site.Supported) return $"× {name} · {site.Followers}/{site.Required}" + (compact ? "" : $" · need {site.Required - site.Followers}");
            if (site.MonthsLeft == 0) return $"◆ {name} · ready";
            return compact ? $"◇ {name} · {site.MonthsLeft}m" : $"{name} · {r.Site.Progress}/{SiteMonths(s)} mo";
        }

        /// <summary>Full detail for one funded site on hover or tap.</summary>
        public static string SiteMarginDetail(GameState s, SiteMargin site)
        {
            RegionState r = s.Regions[site.Region];
            string regionName = GameData.Regions[site.Region].Name;
            string support;
            if (r.Site.Dormant) support = "Dormant (tribute unpaid)";
            else if (site.Scattered) support = $"Dispersed ({Math.Max(1, r.ScatteredUntil - s.ElapsedMonths)} mo) · unsupported";
            else if (!site.Supported) support = $"Unsupported (needs {Math.Max(1, site.Required - site.Followers)} more)";
            else support = "Supported";
            string prep = site.MonthsLeft == 0 ? "Consecrated" : $"{Format.Months(site.MonthsLeft)} left";
            string extra = "";
            if (site.MonthsLeft > 0 && GameEngine.MadnessQuickens(s, site.Region))
                extra += $" · fevered +{Js.Num(Js.RoundHalfUp(GameEngine.MadnessHaste(r) * 100))}%";
            int grace = GameEngine.ThreatGraceLeft(s, site.Region);
            if (grace > 0) extra += $" · hushed for {Format.Months(grace)}";
            return $"{regionName} · {Format.Count(site.Followers)}/{Format.Count(site.Required)} faithful · {support} · {prep}{extra}";
        }

        /// <summary>Detail text for an unfunded required site slot.</summary>
        public static string UnfundedSiteDetail(int slotNumber, GameState s)
        {
            int dread = Balance.SiteDreadCosts[Math.Min(slotNumber - 1, Balance.SiteDreadCosts.Length - 1)];
            return $"Site {slotNumber} · {s.God.Actions["prepare"].Influence} Influence + {dread} Dread. Open Rites in a region where at least a quarter of the population follows you.";
        }

        public static readonly Dictionary<string, string> TabDescriptions = new Dictionary<string, string>
        {
            ["CULT"] = "Expand hidden cells, efface the paper trail, and answer encroaching threats.",
            ["RITES"] = "Feed the altars for Dread, rend sanity with manifestations, and consecrate ritual sites.",
            ["DEEP"] = "Send dreams, bind cells or turn hunters against another shore.",
            ["OMENS"] = "Fleeting plagues of dreams, black eclipses, and mortals of note.",
        };

        /// <summary>id: (title, one sentence). Each appears once per device, the first time it applies.</summary>
        public static readonly Dictionary<string, (string title, string text)> Hints = new Dictionary<string, (string, string)>
        {
            ["first_cell"] = ("The first congregation", ""),
            ["threat"] = ("Waking eyes draw near", "The dispatch above the chart counts the months until the blow falls. Open it to answer or endure what comes."),
            ["omen"] = ("A sign in the dark", "The violet eye marks a fleeting omen. Open that realm's dossier before the sign fades."),
            ["talents"] = ("A seal has broken", ""),
            ["sacrifice"] = ("Altars require time", "Offer followers in the Rites tab to reap Dread, then consecrate a site in a realm your cult holds firmly."),
            ["awareness"] = ("The waking world stirs", "At 100% world awareness the network is destroyed. Efface the traces or bury the dossier before suspicion hardens."),
            ["site_deadline"] = ("The stars will not wait", ""),
            ["unsupported"] = ("An altar fell silent", "A struck wax seal stands halted: its realm lacks faithful, its flock lies dispersed, or its tribute went unpaid. Open the dossier to learn why."),
            ["madness"] = ("Madness takes hold", $"Madness distills Dread each month and fevers a site's consecration. Past {Js.Num(Balance.MadnessHigh)}%, its whispers draw occultists."),
        };

        /// <summary>Dynamic wording for a contextual note; reads live numbers from state and GameData.</summary>
        public static (string title, string text) Hint(GameState s, string id)
        {
            if (id == "first_cell")
            {
                string influence = Format.Count(s.Influence);
                int gather = GameData.Actions["recruit"].Influence;
                int expand = GameData.Actions["expand"].Influence;
                return ("The first congregation", $"You command {influence} Influence. A clandestine gathering costs {gather}; seeding a bordering cell costs {expand}. The figure beneath each realm counts its sworn faithful.");
            }
            if (id == "talents")
            {
                int total = GameData.Difficulties[s.Difficulty].TalentSlots;
                int cost = GameEngine.TalentCost(s);
                return ("A seal has broken", $"Open Talents beside Followers. The first choice demands {cost} Influence; only {total} seals break across this chronicle.");
            }
            if (id == "madness" && !s.God.Victory.UsesRite)
                return ("Madness takes hold", $"Madness yields Dread each month. At {Js.Num(Balance.MadnessHigh)}% it draws occultists.");
            if (id == "sacrifice")
            {
                int sm = SiteMonths(s);
                string span = sm == 24 ? "two years" : Format.Months(sm);
                return ($"Altars require {span}", "Offer followers in the Rites tab to reap Dread, then consecrate a site in a realm your cult holds firmly.");
            }
            if (id == "site_deadline")
            {
                RiteMargin margin = Forecast.Margin(s);
                int missing = Balance.RequiredSites - margin.Sites.Count;
                int left = Math.Max(0, GameEngine.LatestSiteStart(s) - s.ElapsedMonths);
                return ("The stars will not wait", $"Raise {missing} more {(missing == 1 ? "site" : "sites")} within {Format.Months(left)}, or the final rite will fail to close before the stars drift apart.");
            }
            return Hints[id];
        }

        /// <summary>
        /// Chained milestones for the first runs. Each names the case-file action it needs and counts
        /// its deadline in months; the last one shares the timetable's site cutoff.
        /// </summary>
        public static List<GoalStep> FirstRunGoals(GameState s)
        {
            if (!s.God.Victory.UsesRite) return new List<GoalStep>();
            int by1911 = Format.MonthOf(1911);
            int by1917 = Format.MonthOf(1917);
            int fundBy = GameEngine.LatestSiteStart(s);
            var regions = AllRegions(s).ToList();
            int cells = regions.Count(r => r.Population.Followers > 0);
            bool sacrificed = s.ActionCounts.ContainsKey("sacrifice");
            int sites = regions.Count(r => r.Site.Invested);
            string Left(int deadline) => s.ElapsedMonths >= deadline ? "overdue" : Format.Months(deadline - s.ElapsedMonths) + " left";

            bool cellsDone = cells >= 3;
            bool firstSiteDone = sites >= 1;
            bool threeSitesDone = sites >= Balance.RequiredSites;

            return new List<GoalStep>
            {
                new GoalStep
                {
                    Id = "three_cells",
                    Title = "Seed three cells",
                    Detail = $"{cells} of 3 · {Left(by1911)} · Seed a bordering cell (Cult tab)",
                    DeadlineMonth = by1911,
                    Done = cellsDone,
                    Overdue = !cellsDone && s.ElapsedMonths >= by1911,
                    Action = "expand",
                },
                new GoalStep
                {
                    Id = "first_sacrifice",
                    Title = "First blood on the altar",
                    Detail = "Offer followers for Dread (Rites tab)",
                    DeadlineMonth = -1,
                    Done = sacrificed,
                    Overdue = false,
                    Action = "sacrifice",
                },
                new GoalStep
                {
                    Id = "first_site",
                    Title = "Fund your first site",
                    Detail = $"{Left(by1917)} · Fund a ritual site (Rites tab) · smaller realms sustain altars cheaply",
                    DeadlineMonth = by1917,
                    Done = firstSiteDone,
                    Overdue = !firstSiteDone && s.ElapsedMonths >= by1917,
                    Action = "prepare",
                },
                new GoalStep
                {
                    Id = "three_sites",
                    Title = "Fund three ritual sites",
                    Detail = $"{sites} of {Balance.RequiredSites} funded · {Left(fundBy)}",
                    DeadlineMonth = fundBy,
                    Done = threeSitesDone,
                    Overdue = !threeSitesDone && s.ElapsedMonths >= fundBy,
                    Action = "prepare",
                },
            };
        }

        /// <summary>The current incomplete milestone during preparation, or null once all are met.</summary>
        public static GoalStep ActiveGoal(GameState s)
        {
            if (s == null || s.Status != "playing") return null;
            return FirstRunGoals(s).FirstOrDefault(g => !g.Done);
        }

        static IEnumerable<RegionState> AllRegions(GameState s) => GameData.RegionIds.Select(id => s.Regions[id]);

        /// <summary>The first unseen note whose situation is on the board, or "".</summary>
        public static string NextHint(GameState s, Func<string, bool> seen)
        {
            if (s.Status == "placing" || s.Status == "won" || s.Status == "lost") return "";
            var regions = AllRegions(s).ToList();
            var checks = new Dictionary<string, bool>
            {
                ["first_cell"] = true,
                ["threat"] = regions.Any(r => r.Threat != null),
                ["omen"] = regions.Any(r => r.Opportunity != null),
                ["unsupported"] = s.God.Victory.UsesRite && regions.Any(r => r.Site.Invested && IsStalled(s, r)),
                ["awareness"] = s.Awareness >= 30,
                ["sacrifice"] = s.God.Victory.UsesRite && s.ElapsedMonths >= 24 && !regions.Any(r => r.Site.Invested),
                ["talents"] = s.Talents.Count == 0 && GameEngine.TalentSlotsUnused(s) > 0,
                ["madness"] = regions.Any(r => r.Population.Followers > 0 && r.Madness > 0),
                ["site_deadline"] = SitesRunningLate(s),
            };
            foreach (string id in new[] { "first_cell", "site_deadline", "threat", "unsupported", "awareness", "sacrifice", "omen", "talents", "madness" })
                if (checks[id] && !seen(id)) return id;
            return "";
        }

        /// <summary>True in the last year to fund the missing sites, while the rite still fits.</summary>
        public static bool SitesRunningLate(GameState s)
        {
            if (!s.God.Victory.UsesRite || s.Status != "playing") return false;
            RiteMargin margin = Forecast.Margin(s);
            if (!margin.Fits || margin.Sites.Count >= Balance.RequiredSites) return false;
            int left = GameEngine.LatestSiteStart(s) - s.ElapsedMonths;
            return left >= 0 && left <= 12;
        }

        /// <summary>
        /// One reading of a funded site for every place that shows it (card, map, seals, checklists):
        /// "dormant" (upkeep unpaid), "unsupported", "ready" or "preparing". Matches Derived.ReadySites.
        /// </summary>
        public static string SiteState(GameState s, RegionState r)
        {
            if (r.Site.Dormant) return "dormant";
            if (!Derived.Supported(r)) return "unsupported";
            return r.Site.Progress >= SiteMonths(s) ? "ready" : "preparing";
        }

        public static bool IsStalled(GameState s, RegionState r)
        {
            string state = SiteState(s, r);
            return state == "dormant" || state == "unsupported";
        }

        /// <summary>Names the timetable's most pressing problem in a few words.</summary>
        public static string ForecastHeadline(GameState s, RiteMargin margin)
        {
            if (s.Status == "awakening")
            {
                RiteStatus rite = Forecast.Rite(s);
                if (rite.Blockers.Count > 0)
                    return $"RITE HALTED · {rite.Progress} of {rite.Required} months";
                return CthulhuRite.InProcession(s)
                    ? $"Great Procession · {rite.Progress} of {rite.Required} months"
                    : $"Final rite · {rite.Progress} of {rite.Required} months";
            }
            if (!margin.Fits) return RiteWarningHeadline(margin);
            if (margin.NeedsProcession) return "The Great Procession is needed";
            var sites = AllRegions(s).Where(r => r.Site.Invested).ToList();
            int unsupported = sites.Count(r => IsStalled(s, r));
            if (Derived.NetInfluencePerMonth(s) < 0) return "The altars drain the coffers";
            if (margin.EarliestStart >= 0)
            {
                if (margin.Margin < 0) return "The rites must be hastened";
                if (unsupported > 0) return $"{unsupported} altar{(unsupported == 1 ? "" : "s")} fell silent";
                if (margin.Margin <= 6) return $"Narrow reckoning · {Format.Months(margin.Margin)}";
                return s.ElapsedMonths >= Balance.PreparationMonths ? "The stars are right" : "Celestial timetable";
            }
            if (unsupported > 0) return $"{unsupported} altar{(unsupported == 1 ? "" : "s")} fell silent";
            int missing = Balance.RequiredSites - sites.Count;
            int latestSite = GameEngine.LatestSiteStart(s);
            if (latestSite - s.ElapsedMonths < 0) return "Fresh altars need acceleration";
            int fundLeft = latestSite - s.ElapsedMonths;
            return $"Fund {missing} more site{(missing == 1 ? "" : "s")} · {Format.Months(fundLeft)} left";
        }

        /// <summary>
        /// One plain line per talent for the tree: what changes, with one number where it helps. The
        /// full rule text (Prose) stays in the card's tooltip.
        /// </summary>
        public static string TalentEffect(TalentDefinition talent)
        {
            switch (talent.Id)
            {
                case "swelling_flock": return $"Automatic recruitment +{Js.Num(Math.Round(Balance.SwellingFlockRecruitment * 100))}%.";
                case "open_worship": return "Open cells recruit faster and no longer stir monthly world awareness.";
                case "martyrs": return $"Faithful lost to threats feed Dread (1 per {Js.Num(Math.Round(1.0 / Balance.MartyrDreadPerFollower))}).";
                case "great_procession": return $"With {Balance.ProcessionPublicRegions}+ open realms, the final rite needs only {Balance.ProcessionRiteMonths} months.";
                case "quiet_friends": return $"Threats arrive {Balance.QuietFriendsWarning} months later; stifling them costs less.";
                case "sleeper_cells": return $"Dispersed cells reassemble after {Balance.SleeperScatterMonths} months.";
                case "contingency": return "Mending a site recovers every lost month without trace.";
                case "world_forgets": return $"Once per chronicle: −{Balance.WorldForgetsAwareness} world awareness and every threat dissolves.";
                case "red_altars": return $"Sacrifices yield {Balance.RedAltarsSacrificeDread} Dread; manifesting and silencing cost less.";
                case "mute_witnesses": return "Silencing witnesses stirs less world awareness.";
                case "scapegoats": return "A threat that strikes lowers world awareness.";
                case "dreams_of_rlyeh": return "Sacrifices spread Madness and, during the rite, draw awakening closer.";
                default: return Prose.TalentDescription(talent);
            }
        }

        /// <summary>A region's Mysticism in a few words: what it does to a manifestation there.</summary>
        public static string MysticismShort(string regionId)
        {
            int mysticism = GameData.Regions[regionId].Mysticism;
            if (mysticism > Balance.MysticismPivot) return "Superstitious · manifestations turn more minds here and stir less alarm";
            if (mysticism < Balance.MysticismPivot) return "Skeptical · manifestations turn fewer minds here and draw sharp scrutiny";
            return "Wavering · manifestations take hold as usual";
        }

        /// <summary>Short threat names for the chart tags, matching the clipping headline.</summary>
        public static readonly Dictionary<string, string> ThreatTag = new Dictionary<string, string>
        {
            ["investigation"] = "INQUIRY", ["raid"] = "RAID", ["occult"] = "LODGE",
        };

        /// <summary>The three answers to a threat, in the order they are offered.</summary>
        public static readonly string[] Responses = { "counter", "scatter", "silence" };

        /// <summary>The stamp for one answer: the verb and what it is paid in.</summary>
        public static string ResponseStamp(GameState s, ActionPreview preview, string id)
        {
            switch (id)
            {
                case "counter": return $"OBSTRUCT · {preview.Influence} INF";
                case "scatter": return $"SCATTER · {GameEngine.ScatterMonths(s)} MO";
                default: return $"SILENCE · {preview.Dread} DREAD";
            }
        }

        /// <summary>Short plain explanation of why a ThreatOption cannot be used now.</summary>
        public static string ThreatOptionReason(ThreatOption opt)
        {
            string reason = opt?.Reason ?? "";
            if (reason.Length == 0) return "";
            if (reason.StartsWith("Available in ", StringComparison.Ordinal))
            {
                string months = Between(reason, "Available in ", " months.", " month.");
                string verb = opt.Response == "counter" ? "Obstruct" : opt.Response == "scatter" ? "scatter" : "silence";
                string unit = months == "1" ? "month" : "months";
                return $"{verb} rests {months} more {unit}";
            }
            if (reason.StartsWith("Need ", StringComparison.Ordinal))
                return "need " + Between(reason, "Need ", ".");
            return reason.TrimEnd('.');
        }

        // Playtest "cornered" counts only the three basic responses. The player can also use the Deep.
        public static readonly string[] DeepAnswers = { "devour", "prophecy" };

        public static bool Cornered(GameState s, string id) => Threats.Cornered(s, id)
            && !DeepAnswers.Any(action => GameEngine.PreviewAction(s, action, id).Ok);

        public static List<(string id, bool vale, int months)> Deadlines(GameState s)
        {
            var entries = new List<(string id, bool vale, int months)>();
            if (GameEngine.IsOver(s)) return entries;
            foreach (string id in GameData.RegionIds)
                if (s.Regions[id].Threat is Threat t) entries.Add((id, false, t.DueMonth - s.ElapsedMonths));
            if (!string.IsNullOrEmpty(s.InspectorRegion))
                entries.Add((s.InspectorRegion, true, s.InspectorDue - s.ElapsedMonths));
            return entries.OrderBy(item => item.months).ToList();
        }

        /// <summary>
        /// The next page of the chronicle, its months left and what it will ask, so the player can prepare: the pact from
        /// the first cell, the others within half a year. Null while none is near or one is already open.
        /// </summary>
        public static (string title, int months, string stake)? Herald(GameState s)
        {
            if (!(s.God.NextPage(s) is (string id, string title, int month)) || s.God.CurrentPage(s) != null) return null;
            int left = month - s.ElapsedMonths;
            if (left < 0 || left > 6 && id != "pact") return null;
            return (title, left, Stake(s, id, month));
        }

        internal static string PactRoute(GameState s)
        {
            string port = Stories.Port(s);
            if (port == "") return "";
            var shore = s.Regions[port];
            double landed = Math.Min(Derived.Recruitable(shore), Balance.ShoreFollowers);
            double need = Derived.SiteRequirement(shore);
            var reached = new HashSet<string>(GameData.RegionIds.Where(id => s.Regions[id].Population.Followers > 0));
            string support = $"Altar support {Format.Count(landed)}/{Format.Count(need)} · {Math.Ceiling(need - landed)} short.";
            int steps = 0;
            while (!reached.Contains(port))
            {
                var next = reached.SelectMany(id => GameData.Regions[id].Adjacent)
                    .Where(id => Derived.Recruitable(s.Regions[id]) >= 1).ToArray();
                int before = reached.Count;
                reached.UnionWith(next);
                if (reached.Count == before) return support + " No ordinary route is open.";
                steps++;
            }
            return support + (steps == 1 ? " Already adjacent." : $" One crossing replaces {steps} expansion orders.");
        }

        static string Stake(GameState s, string id, int month)
        {
            if (s.God != OldGods.Cthulhu) return "";
            switch (id)
            {
                case "pact":
                    string port = Stories.Port(s);
                    if (port == "") return $"Every shore already bears your mark. The patron asks {Balance.PactInfluence} Influence.";
                    return $"{Stories.Patrons[s.Cthulhu().Patron]}, asks {s.God.Actions["claim_patron"].Influence} Influence; the steamer to {GameData.Regions[port].Name} asks {s.God.Actions["seed_shore"].Influence}. Only one may serve. "
                        + (Stories.CanOfferPactEarly(s)
                            ? $"They come when you hold {Balance.PactInfluence} Influence, or in {Format.Date(month)} with whatever you have."
                            : $"They come in {Format.Date(month)} with whatever you have.") + " " + PactRoute(s);
                case "sleepless_ward": return $"A hospital has begun to dream. Harvesting it asks {s.God.Actions["harvest_ward"].Influence} Influence; letting it ripen asks nothing.";
                case "painter": return "A painter has seen the city. Choose what becomes of the gift: more faithful, a prophet, or a clean ledger. It asks no price.";
                case "census":
                    int forge = Stories.PatronSpurned(s) ? Balance.CensusWitnessCost : s.God.Actions["forge_census"].Influence;
                    return $"A clerk is counting the missing. Keep {forge} Influence or {Balance.CensusFollowers + Balance.FleshKeep} faithful in one active cell, or face Inspector Vale.";
                case "thirteenth_visitor": return "The painter's thirteenth guest returns to collect what was given. Read the choice you made.";
                default: return "";
            }
        }

        public static string Dispatch(GameState s, string id, bool vale)
        {
            string kind = vale ? "VALE" : ThreatTag[s.Regions[id].Threat.Kind];
            return kind + " · " + GameData.Regions[id].Name;
        }

        public static string ThreatCorneredLabel(GameState s, string regionId, bool compact = false)
        {
            var options = Threats.Options(s, regionId);
            bool canScatter = options.Count > 1 && options[1].Ok;
            if (compact) return canScatter ? "CORNERED · SCATTER OR ENDURE" : "CORNERED · NO ANSWER READY";
            return canScatter ? "CORNERED · ONLY SCATTER OR ENDURE" : "CORNERED · NO ANSWER READY";
        }

        /// <summary>What that answer costs besides its price, in a few words.</summary>
        public static string ResponseNote(RegionState r, ActionPreview preview, string id)
        {
            switch (id)
            {
                case "counter": return $"No obstruction here for {GameData.Actions["counter"].Cooldown} months; hushed {preview.GraceMonths} mo";
                case "scatter": return "No growth or tribute" + (r.Site.Invested ? "; the altar stalls" : "") + (r.Public ? "; open worship ceases" : "");
                default: return "+" + Js.Num(preview.Awareness) + " world awareness";
            }
        }

        /// <summary>
        /// Why an action is unavailable: (short, long). The engine names the first failed check, which
        /// is often the price; a missing cell, threat or omen is the real obstacle, so it wins.
        /// </summary>
        public static (string shortText, string longText) Blocker(GameState s, string id, string regionId, ActionPreview preview)
        {
            if (preview.Ok) return ("", "");
            RegionState r = s.Regions[regionId];
            Population p = r.Population;
            (string, string) found = ("", "");
            if (s.God == OldGods.Cthulhu && s.God.Powers.Contains(id) && Deep.Tier(id) > Derived.ReadySites(s)) return (Deep.Tier(id) == 1 ? "NEED 1 ALTAR" : $"NEED {Deep.Tier(id)} ALTARS", preview.Reason);
            if (id != "expand" && id != "whisper" && p.Followers <= 0)
            {
                found = ("NO CELL HERE", "Establish a cult here first.");
            }
            else
            {
                switch (id)
                {
                    case "expand":
                        if (p.Followers > 0) found = ("ALREADY HELD", "This region already has a cell.");
                        else if (Derived.TotalFollowers(s) > 0 && !GameData.Regions[regionId].Adjacent.Any(o => s.Regions[o].Population.Followers > 0))
                            found = ("NOT NEXT TO A CELL", "Requires a cult in an adjacent region.");
                        break;
                    case "counter":
                    case "scatter":
                    case "silence":
                        if (r.Threat == null) found = ("NO THREAT", "No approaching threat in this region.");
                        break;
                    case "exploit":
                        if (r.Opportunity == null || (r.Opportunity.Kind != "nightmare" && r.Opportunity.Kind != "eclipse"))
                            found = ("NEEDS AN OMEN", s.God.Victory.UsesRite ? "Requires an active nightmare or eclipse." : "Requires an active nightmare.");
                        else if (r.Opportunity.Kind == "eclipse" && (!r.Site.Invested || r.Site.Progress >= SiteMonths(s)))
                            found = ("NEEDS A SITE", "An eclipse needs an unfinished ritual site.");
                        break;
                    case "convert":
                        if (r.Figure != null || r.Opportunity == null || (r.Opportunity.Kind != "celebrity" && r.Opportunity.Kind != "politician"))
                            found = ("NEEDS A FIGURE", "Requires an unconverted prominent-person opportunity.");
                        break;
                    case "reveal_figure":
                        if (r.Figure == null || r.Figure.Revealed) found = ("NO SECRET FIGURE", "Requires a secretly converted figure.");
                        else if (!r.Site.Invested) found = ("NEEDS A SITE", "Prepare a local ritual site to receive their awakening contribution.");
                        break;
                    case "prepare":
                        if (r.Site.Invested) found = ("FUNDED", "This site's preparation is already funded.");
                        break;
                    case "manifest":
                        if (p.Deniers + p.Unaware < 1) found = ("ALL BELIEVE", "Everyone here already believes.");
                        break;
                    case "recruit":
                        if (Derived.Recruitable(r) < 1) found = ("NO RECRUITS LEFT", "No recruits available. Use a manifestation to change disbelief.");
                        break;
                    case "bury":
                        if (s.Awareness <= 0) found = ("NO AWARENESS", "Nothing to bury: the world has not noticed you.");
                        break;
                    case "restore":
                        if (!r.Site.Invested || r.Site.Recoverable <= 0) found = ("NO LOST PREP", "No lost preparation to restore here.");
                        else if (GameEngine.RestoreMonths(s, regionId) <= 0) found = ("SITE READY", "This site is already prepared.");
                        break;
                }
            }
            if (found.Item1 == "") found = (ShortReason(preview), preview.Reason ?? "");
            return (found.Item1, Prose.BlockerLong(found.Item2));
        }

        static string Between(string text, string prefix, params string[] suffixes)
        {
            string rest = text.StartsWith(prefix, StringComparison.Ordinal) ? text.Substring(prefix.Length) : text;
            foreach (string suffix in suffixes)
                if (rest.EndsWith(suffix, StringComparison.Ordinal)) rest = rest.Substring(0, rest.Length - suffix.Length);
            return rest;
        }

        /// <summary>A few typed words for why an action cannot be taken, shown where its cost would be.</summary>
        public static string ShortReason(ActionPreview preview)
        {
            string reason = preview.Reason ?? "";
            if (reason.StartsWith("Available in", StringComparison.Ordinal)) return "IN " + Between(reason, "Available in ", " months.", " month.") + " MO";
            if (reason.StartsWith("Need ", StringComparison.Ordinal) && reason.EndsWith(" Influence.", StringComparison.Ordinal)) return "NEED " + Between(reason, "Need ", " Influence.") + " INF";
            if (reason.StartsWith("Need ", StringComparison.Ordinal) && reason.EndsWith(" Dread.", StringComparison.Ordinal)) return "NEED " + Between(reason, "Need ", " Dread.") + " DREAD";
            if (reason.StartsWith("Need ", StringComparison.Ordinal) && reason.EndsWith(" local followers.", StringComparison.Ordinal)) return "NEED " + Between(reason, "Need ", " local followers.") + " HERE";
            if (reason.StartsWith("The flock is scattered for ", StringComparison.Ordinal)) return "SCATTERED " + Between(reason, "The flock is scattered for ", " more months.") + " MO";
            if (reason.StartsWith("Maintain at least", StringComparison.Ordinal)) return "NEED " + Between(reason, "Maintain at least ", " local followers.") + " HERE";
            var table = new[]
            {
                ("Establish a cult here", "NO CELL HERE"), ("No recruits available", "NO RECRUITS LEFT"),
                ("already has a cell", "ALREADY HELD"), ("adjacent region", "NOT NEXT TO A CELL"),
                ("Nothing to conceal", "NOTHING TO HIDE"), ("already believes", "ALL BELIEVE"),
                ("already funded", "FUNDED"), ("Too late", "TOO LATE"), ("No approaching threat", "NO THREAT"),
                ("nightmare or eclipse", "NEEDS AN OMEN"), ("eclipse needs", "NEEDS A SITE"),
                ("prominent-person", "NEEDS A FIGURE"), ("secretly converted", "NO SECRET FIGURE"),
                ("receive their awakening", "NEEDS A SITE"), ("already public", "ALREADY PUBLIC"),
                ("already underground", "ALREADY HIDDEN"), ("does not turn back underground", "IN PROCESSION"),
                ("Nothing to bury", "NO AWARENESS"),
                ("No lost preparation", "NO LOST PREP"), ("already prepared", "SITE READY"),
            };
            foreach (var (text, label) in table)
                if (reason.Contains(text)) return label;
            return "UNAVAILABLE";
        }

        /// <summary>How a finished run ended. The cause is the most basic failure; advice covers up to two of the problems found.</summary>
        public static Ending Ending(GameState s)
        {
            if (!s.God.Victory.UsesRite)
                return new Ending { Cause = s.ResultReason, Fact = s.ResultCode == "deadline" ? "" : DatedFact(s) };
            var result = new Ending { Fact = DatedFact(s) };
            RiteStatus rite = Forecast.Rite(s);
            int req = rite.Required;
            int siteMonths = SiteMonths(s);
            int latestSite = GameEngine.LatestSiteStart(s);
            if (s.Status == "won")
            {
                result.Cause = s.Cthulhu().RiteMonthsRequired < Balance.FinalMonths
                    ? $"The Great Procession held three altars beneath open skies for {s.Cthulhu().RiteMonthsRequired} months."
                    : "Three unbroken altars endured the final chant.";
                return result;
            }
            var sites = AllRegions(s).Where(r => r.Site.Invested).ToList();
            if (s.Awareness >= 100)
            {
                result.Cause = "World awareness reached 100%. Waking eyes dragged the cult into the light before the stars stood right.";
                result.Advice.Add("Efface traces or bury dossiers before awareness crosses half; both grow dearer as suspicion mounts.");
                result.Advice.Add("Open worship, altars, and bloated congregations all draw eyes. Grow no larger than the final rite demands.");
                return result;
            }
            foreach (string id in GameData.RegionIds)
            {
                RegionState r = s.Regions[id];
                if (!r.Site.Invested) continue;
                bool ready = r.Site.Progress >= siteMonths && Derived.Supported(r) && !r.Site.Dormant;
                result.Checks.Add((ready, GameData.Regions[id].Name, Prose.SiteLabel(s, r)));
            }
            for (int i = 0; i < Math.Max(0, Balance.RequiredSites - sites.Count); i++) result.Checks.Add((false, "Unconsecrated altar", "Never raised"));
            bool started = rite.Started || s.Cthulhu().FinalProgress > 0;
            result.Checks.Add((started, "Final rite", $"{s.Cthulhu().FinalProgress} of {req} months"));
            var issues = new List<(string cause, string advice)>();
            if (started)
                issues.Add(($"The chant began, yet an altar fell silent before its {req} months ran their course.",
                    "While the rite sounds, waking hunters converge on your altars. Hold Influence to stifle and Dread to silence them."));
            if (sites.Count < Balance.RequiredSites)
            {
                int nextCost = Balance.SiteDreadCosts[Math.Min(sites.Count, Balance.SiteDreadCosts.Length - 1)];
                issues.Add(($"Only {sites.Count} of 3 ritual sites were ever consecrated.",
                    $"Consecrate sites earlier. Each requires {Format.Months(siteMonths)}, and the final rite {req}; the last safe beginning is {Format.Date(latestSite)}."
                    + (s.Dread < nextCost ? $" Store Dread through sacrifice: the next altar demands {nextCost}." : "")));
            }
            if (sites.Any(r => !Derived.Supported(r)))
                issues.Add(($"{Derived.ReadySites(s)} of 3 altars stood ready; the others lost the faithful who sustained them.",
                    "Raise altars in smaller realms, where a quarter of the population is easier to hold, and stifle threats there."));
            if (sites.Any(r => Derived.Supported(r) && r.Site.Progress < siteMonths))
                issues.Add(("The altars remained unfinished when the reckoning came.",
                    $"Begin consecration by {Format.Date(latestSite)}, or fever it with Madness, black eclipses, and unmasked servants."));
            if (!started && s.Dread < Balance.FinalDread)
                issues.Add(("The deep demanded 100 Dread that the cult did not possess.", "Store 100 Dread before September 1924 through sacrifice, regional Madness, and shared nightmares."));
            if (issues.Count == 0)
                issues.Add(("Three altars stood waiting, yet the final rite was never spoken in time.", $"Speak the final rite as soon as the stars align; it demands {req} unbroken months."));
            result.Cause = s.ResultCode == "conceded"
                ? "The cult yielded the stars to silence: " + char.ToLowerInvariant(issues[0].cause[0]) + issues[0].cause.Substring(1)
                : issues[0].cause;
            foreach (var issue in issues.Take(2)) result.Advice.Add(issue.advice);
            return result;
        }

        /// <summary>One dated fact from the run's state or chronicle explaining how it ended.</summary>
        public static string DatedFact(GameState s)
        {
            if (!s.God.Victory.UsesRite) return s.God.Victory.Goal(s);
            RiteStatus rite = Forecast.Rite(s);
            int req = rite.Required;
            int latestStart = CthulhuRite.LatestStart(s);
            int latestSite = GameEngine.LatestSiteStart(s);

            if (s.Status == "won")
            {
                int slack = Balance.Deadline - s.ElapsedMonths;
                LogEntry riteStart = s.Log.LastOrDefault(IsRiteStartLog);
                string riteTitle = s.Cthulhu().RiteMonthsRequired < Balance.FinalMonths ? "The Great Procession" : "The final rite";
                if (riteStart != null)
                {
                    return slack > 0
                        ? $"{riteTitle} opened in {Format.Date(riteStart.Month)} and unsealed the deep with {Format.Months(slack)} to spare."
                        : $"{riteTitle} opened in {Format.Date(riteStart.Month)} and closed in the final, trembling month of the alignment.";
                }
                return slack > 0
                    ? $"The awakening closed in {Format.Date(s.ElapsedMonths)}, with {Format.Months(slack)} left beneath aligned stars."
                    : $"The awakening closed in {Format.Date(s.ElapsedMonths)}, as the alignment parted.";
            }

            if (s.ResultCode == "conceded")
            {
                int remaining = Math.Max(0, Balance.Deadline - s.ElapsedMonths);
                var fundedSites = AllRegions(s).Where(r => r.Site.Invested).ToList();
                if (s.ElapsedMonths > latestStart)
                    return $"You yielded the alignment in {Format.Date(s.ElapsedMonths)}, past the {Format.Date(latestStart)} reckoning, with {Format.Months(remaining)} left beneath indifferent stars.";
                if (fundedSites.Count < Balance.RequiredSites)
                    return $"You yielded the alignment in {Format.Date(s.ElapsedMonths)} with only {fundedSites.Count} of {Balance.RequiredSites} altars raised and too little time before {Format.Date(latestStart)}.";
                int readySites = Derived.ReadySites(s);
                return $"You yielded the alignment in {Format.Date(s.ElapsedMonths)} with {readySites} of {Balance.RequiredSites} altars consecrated and no path to begin by {Format.Date(latestStart)}.";
            }

            if (s.Awareness >= 100)
            {
                int silences = s.ActionCounts.TryGetValue("silence", out int sc) ? sc : 0;
                LogEntry lastSilence = s.Log.LastOrDefault(e => e.Message.StartsWith("Silence the witnesses · ", StringComparison.Ordinal));
                if (silences > 0 && lastSilence != null)
                    return $"By {Format.Date(s.ElapsedMonths)} waking suspicion reached 100%; witnesses were silenced {silences} {(silences == 1 ? "time" : "times")}, the last vanishing in {Format.Date(lastSilence.Month)}.";
                if (s.Telemetry.Revelations.Count > 0)
                {
                    var firstRev = s.Telemetry.Revelations.OrderBy(p => p.Value).First();
                    return $"Open chants began in {GameData.Regions[firstRev.Key].Name} in {Format.Date(firstRev.Value)}; by {Format.Date(s.ElapsedMonths)} the waking world knew all.";
                }
                int conceals = s.ActionCounts.TryGetValue("conceal", out int cc) ? cc : 0;
                if (conceals == 0)
                    return $"Suspicion reached 100% in {Format.Date(s.ElapsedMonths)} with {Format.Count(Derived.TotalFollowers(s))} faithful and no paper trail ever effaced.";
                int cells = AllRegions(s).Count(r => r.Population.Followers > 0);
                return $"Suspicion reached 100% in {Format.Date(s.ElapsedMonths)} with {Format.Count(Derived.TotalFollowers(s))} faithful across {cells} {(cells == 1 ? "realm" : "realms")}.";
            }

            if (rite.Started || s.Cthulhu().FinalProgress > 0)
            {
                LogEntry riteStart = s.Log.LastOrDefault(IsRiteStartLog);
                if (riteStart != null)
                {
                    LogEntry hit = s.Log.LastOrDefault(e => e.Month >= riteStart.Month
                        && (e.Message.Contains("Ritual support is interrupted.") || e.Message.Contains("The cell and any ritual site are destroyed.") || e.Message.Contains("lies dormant")));
                    if (hit != null)
                        return $"The chant opened in {Format.Date(riteStart.Month)}, yet faltered in {Format.Date(hit.Month)} when an altar failed ({s.Cthulhu().FinalProgress} of {req} months held).";
                    if (riteStart.Month > latestStart)
                        return $"The chant did not open until {Format.Date(riteStart.Month)}, past the {Format.Date(latestStart)} reckoning.";
                    return $"The chant opened in {Format.Date(riteStart.Month)}, yet only {s.Cthulhu().FinalProgress} of {req} months held before {Format.Date(Balance.Deadline)}.";
                }
                return $"When {Format.Date(s.ElapsedMonths)} closed, the final rite stood at {s.Cthulhu().FinalProgress} of {req} months.";
            }

            int lateOrders = s.Log.Count(e => e.Month > latestStart && e.Message.Contains(" · "));
            if (lateOrders > 0)
                return $"When {Format.Date(latestStart)} slipped past, the final rite remained unspoken, though {lateOrders} {(lateOrders == 1 ? "order was" : "orders were")} still issued afterward.";

            var funded = AllRegions(s).Where(r => r.Site.Invested).ToList();
            if (funded.Count < Balance.RequiredSites)
            {
                LogEntry lastSite = s.Log.LastOrDefault(e => e.Message.StartsWith("Prepare a ritual site · ", StringComparison.Ordinal));
                if (funded.Count == 0)
                    return $"When {Format.Date(latestStart)} slipped by, no altar stood consecrated and the deep remained sealed.";
                if (lastSite != null)
                    return $"Your last altar was raised in {Format.Date(lastSite.Month)}; by {Format.Date(latestStart)} only {funded.Count} of {Balance.RequiredSites} stood.";
                return $"By {Format.Date(latestStart)} only {funded.Count} of {Balance.RequiredSites} altars were raised, and the rite remained unspoken.";
            }

            LogEntry lateSite = s.Log.LastOrDefault(e => e.Month > latestSite && e.Message.StartsWith("Prepare a ritual site · ", StringComparison.Ordinal));
            if (lateSite != null)
                return $"An altar was raised in {Format.Date(lateSite.Month)}, past the {Format.Date(latestSite)} reckoning, and the final rite never opened.";

            LogEntry siteHit = s.Log.LastOrDefault(e => e.Message.Contains("Ritual loses ") || e.Message.Contains("Ritual support is interrupted."));
            if (siteHit != null)
                return $"Scarred by the blow of {Format.Date(siteHit.Month)}, the cult reached {Format.Date(latestStart)} with the final rite unspoken.";

            return $"When {Format.Date(latestStart)} closed, the final rite remained unspoken, leaving too little time before {Format.Date(Balance.Deadline)}.";
        }
    }
}
