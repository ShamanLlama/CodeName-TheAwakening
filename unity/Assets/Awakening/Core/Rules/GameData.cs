using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace Awakening.Core.Rules
{
    public sealed class RegionDefinition
    {
        public string Id { get; internal set; }
        public string Name { get; internal set; }
        public int PopulationWeight { get; internal set; }
        public int Skepticism { get; internal set; }
        public int InstitutionalResistance { get; internal set; }
        public int Mysticism { get; internal set; }
        public string[] Adjacent { get; internal set; }
    }

    public sealed class DifficultyDefinition
    {
        public string Name { get; internal set; }
        public double Recruitment { get; internal set; }
        public double Pressure { get; internal set; }
        public int Warning { get; internal set; }
        /// <summary>Fewest months between two agenda pages (alignment-10).</summary>
        public int AgendaGap { get; internal set; }
        /// <summary>Months at which the talent seals open, ascending.</summary>
        public int[] TalentSlotMonths { get; internal set; }
        public int TalentSlots => TalentSlotMonths.Length;
        /// <summary>Preparation months an ignored occult threat takes from a funded site.</summary>
        public int OccultPreparationLoss { get; internal set; }
        /// <summary>Influence each earlier burial adds to the price of Bury the record.</summary>
        public int BuryStep { get; internal set; }
        /// <summary>Months concealment's world effect rests after it is used.</summary>
        public int ConcealWorldMonths { get; internal set; }
        /// <summary>Months a funded site needs to be prepared (alignment-7; 24 before for every difficulty).</summary>
        public int SiteMonths { get; internal set; }
        /// <summary>Influence the first talent costs, and what each talent taken adds to the next (alignment-7).</summary>
        public int TalentBaseCost { get; internal set; }
        public int TalentCostStep { get; internal set; }
        /// <summary>One line for the start screen: the rules this difficulty changes.</summary>
        public string Rule { get; internal set; }
    }

    public static class GameData
    {
        public static readonly string[] RegionIds = {"north_america", "latin_america", "europe", "africa", "middle_east", "south_asia", "east_asia", "oceania"};
        public static readonly string[] Statuses = {"placing", "playing", "alignment", "awakening", "won", "lost"};
        public static readonly string[] DifficultyIds = {"easy", "normal", "hard"};
        public static readonly string[] ThreatKinds = {"investigation", "raid", "occult"};
        public static readonly string[] OpportunityKinds = {"nightmare", "eclipse", "celebrity", "politician"};
        public static readonly IReadOnlyDictionary<string, RegionDefinition> Regions =
            new ReadOnlyDictionary<string, RegionDefinition>(new Dictionary<string, RegionDefinition>
            {
                ["north_america"] = new RegionDefinition { Id = "north_america", Name = "North America", PopulationWeight = 14, Skepticism = 65, InstitutionalResistance = 75, Mysticism = 35, Adjacent = new[] { "latin_america", "europe", "east_asia" } },
                ["latin_america"] = new RegionDefinition { Id = "latin_america", Name = "South America", PopulationWeight = 12, Skepticism = 45, InstitutionalResistance = 45, Mysticism = 65, Adjacent = new[] { "north_america", "africa", "oceania" } },
                ["europe"] = new RegionDefinition { Id = "europe", Name = "Europe", PopulationWeight = 13, Skepticism = 70, InstitutionalResistance = 80, Mysticism = 30, Adjacent = new[] { "north_america", "africa", "middle_east" } },
                ["africa"] = new RegionDefinition { Id = "africa", Name = "Africa", PopulationWeight = 15, Skepticism = 40, InstitutionalResistance = 35, Mysticism = 70, Adjacent = new[] { "latin_america", "europe", "middle_east", "south_asia" } },
                ["middle_east"] = new RegionDefinition { Id = "middle_east", Name = "West Asia", PopulationWeight = 10, Skepticism = 55, InstitutionalResistance = 70, Mysticism = 60, Adjacent = new[] { "europe", "africa", "south_asia", "east_asia" } },
                ["south_asia"] = new RegionDefinition { Id = "south_asia", Name = "South Asia", PopulationWeight = 18, Skepticism = 50, InstitutionalResistance = 50, Mysticism = 65, Adjacent = new[] { "africa", "middle_east", "east_asia", "oceania" } },
                ["east_asia"] = new RegionDefinition { Id = "east_asia", Name = "East Asia", PopulationWeight = 15, Skepticism = 75, InstitutionalResistance = 85, Mysticism = 35, Adjacent = new[] { "north_america", "middle_east", "south_asia", "oceania" } },
                ["oceania"] = new RegionDefinition { Id = "oceania", Name = "Oceania", PopulationWeight = 3, Skepticism = 50, InstitutionalResistance = 45, Mysticism = 55, Adjacent = new[] { "latin_america", "south_asia", "east_asia" } },
            });

        static string F(string text, params object[] args) => string.Format(CultureInfo.InvariantCulture, text, args);
        static DifficultyDefinition Difficulty(string name, double recruitment, double pressure, int warning, int[] seals, int occultLoss, int buryStep, int concealMonths,
            int siteMonths, int talentBase, int talentStep, int agendaGap = Balance.AgendaGap) => new DifficultyDefinition
        {
            Name = name, Recruitment = recruitment, Pressure = pressure, Warning = warning, AgendaGap = agendaGap, TalentSlotMonths = seals,
            OccultPreparationLoss = occultLoss, BuryStep = buryStep, ConcealWorldMonths = concealMonths,
            SiteMonths = siteMonths, TalentBaseCost = talentBase, TalentCostStep = talentStep,
            Rule = F("Sites prepare in {4} months. {0} talent seals; talents cost {5} Influence, {6} more for each one taken. An ignored occult society costs a site {1} months. Each burial costs {2} Influence more. Concealment's world effect rests {3} months.",
                seals.Length, occultLoss, buryStep, concealMonths, siteMonths, talentBase, talentStep)
        };
        public static readonly IReadOnlyDictionary<string, DifficultyDefinition> Difficulties =
            new ReadOnlyDictionary<string, DifficultyDefinition>(new Dictionary<string, DifficultyDefinition>
            {
                // alignment-6: Easy threatens as often as Normal (0.75 before) and an occult society takes 5 months (4 before).
                // alignment-7: Easy sites prepare in 20 months and its talents cost 30 + 20 per talent taken.
                ["easy"] = Difficulty("Easy", 1.2, 1.0, 5, new[] { 24, 44, 64, 104, 144, 176 }, 5, 15, Balance.ConcealWorldMonths, 20, 30, 20, 12),
                ["normal"] = Difficulty("Normal", 1.0, 1.45, 0, new[] { 24, 64, 104, 144, 176 }, Balance.OccultPreparationLoss, 35, Balance.ConcealWorldMonths, // alignment-6: burial step 25 → 35
                    Balance.SiteMonths, Balance.TalentBaseCost, Balance.TalentCostStep),
                // alignment-10: Hard keeps the four months it always had to answer a threat.
                ["hard"] = Difficulty("Hard", 0.85, 1.15, -3, new[] { 24, 72, 120, 168 }, Balance.OccultPreparationLoss, 40, 9, Balance.SiteMonths, Balance.TalentBaseCost, Balance.TalentCostStep),
            });

        static readonly ActionRules Rules = new ActionRules(ActionKind.Common, CommonActions.Preview, CommonActions.Apply);
        public static readonly IReadOnlyDictionary<string, ActionDefinition> Actions =
            new ReadOnlyDictionary<string, ActionDefinition>(new[]
            {
                Rules.Define("recruit", "Secret gathering", "Recruit up to 60 unaware people or believers. The gathering leaves a lasting trace.", influence: 32, cooldown: 18),
                Rules.Define("expand", "Establish a cell", "Send the dream to an adjacent region. Rebuild anywhere if all cells are lost.", influence: 30),
                Rules.Define("sacrifice", "Sacrifice followers", "Consume 40 followers for 25 Dread and +10 Madness here. Their future income is lost.", followers: 40, cooldown: 6),
                Rules.Define("reveal", "Begin public worship", "Double ongoing recruitment. Invite scrutiny and backlash. The world notices the first time.", influence: 10, cooldown: 6),
                Rules.Define("hide", "Return underground", "End public recruitment. Existing evidence and rituals remain visible.", cooldown: 6),
                Rules.Define("conceal", "Conceal the evidence", F("Remove up to 25 Exposure. Once every {0} months ({1} on Hard) it also removes 3 world awareness, adding half the world awareness to the 20 Influence cost.", Balance.ConcealWorldMonths, Difficulties["hard"].ConcealWorldMonths), influence: 20, cooldown: 12),
                Rules.Define("manifest", "Impossible manifestation", "Turn deniers and unaware people into believers and leave +20 Madness. Belief also fuels resistance.", dread: 20, cooldown: 18),
                Rules.Define("counter", "Obstruct the investigation", "Burn your local connections to neutralize this region's threat. They take 12 months to rebuild.", influence: 30, cooldown: 12),
                Rules.Define("scatter", "Scatter the flock", "The cell goes to ground and the threat finds nobody. For 8 months it neither recruits nor earns, and cannot carry a ritual site.", cooldown: 24),
                Rules.Define("silence", "Silence the witnesses", "Spend Dread to end this region's threat. The disappearances are noticed.", dread: 20, cooldown: 12),
                Rules.Define("exploit", "Exploit the omen", "Claim a shared nightmare's Dread or accelerate a ritual during an eclipse.", influence: 10),
                Rules.Define("convert", "Convert a prominent figure", "A hidden celebrity earns Influence; a politician slows investigations.", influence: 45),
                Rules.Define("bury", "Bury the record", F("Editors, coroners and archivists lose the file. Remove {0} world awareness for {1} Influence, more for every earlier burial. The bribes leave traces here: +{2} Exposure.", Balance.BuryAwareness, Balance.BuryBaseCost, Js.Num(Balance.BuryExposure)), influence: Balance.BuryBaseCost, cooldown: Balance.BuryCooldown),
            }.ToDictionary(a => a.Id));

        internal static readonly IReadOnlyList<ActionDefinition> RitualActions = Array.AsReadOnly(new[]
        {
            Rules.Define("prepare", "Prepare a ritual site", F("Commit Dread and 40 Influence, then pay 1 Influence/month and keep local support for {0} months ({1} on Easy). Each further site costs more.", Balance.SiteMonths, Difficulties["easy"].SiteMonths), influence: 40, dread: 60),
            Rules.Define("reveal_figure", "Reveal their allegiance", "Recruit up to 60 people and advance the local site by 8 months once. Ends the secret benefit."),
            Rules.Define("restore", "Restore the site", F("Redraw what the occultists defaced. Recover half the preparation months they took, rounded up, at {0} Influence a month. +{1} Exposure.", Balance.RestoreMonthCost, Js.Num(Balance.RestoreExposure))),
        });

        public static readonly IReadOnlyDictionary<string, string> ThreatNames =
            new ReadOnlyDictionary<string, string>(new Dictionary<string, string>
            {
                ["investigation"] = "Investigators follow the dream",
                ["raid"] = "Authorities prepare a raid",
                ["occult"] = "An occult society targets the rite",
            });

        public static readonly IReadOnlyDictionary<string, string> OpportunityNames =
            new ReadOnlyDictionary<string, string>(new Dictionary<string, string>
            {
                ["nightmare"] = "A shared nightmare",
                ["eclipse"] = "A lightless eclipse",
                ["celebrity"] = "A celebrated artist seeks the truth",
                ["politician"] = "A minister studies forbidden texts",
            });

        public const int PopulationWeightTotal = 100;
        public const int WorldPopulation = PopulationWeightTotal * Balance.PopulationScale;
    }
}
