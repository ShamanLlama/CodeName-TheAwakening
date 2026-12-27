using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Awakening.Core.Rules
{
    /// <summary>Shared, stateless rules for one playable god. Mutable data belongs to the run.</summary>
    public abstract class OldGod
    {
        public string Id { get; }
        public string Name { get; }
        public VictoryCondition Victory { get; }
        public TalentTree Tree { get; }
        public IReadOnlyDictionary<string, ActionDefinition> Actions { get; }
        public IReadOnlyList<string> Powers { get; }

        protected OldGod(string id, string name, VictoryCondition victory, TalentTree tree, IEnumerable<ActionDefinition> actions)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing Old God id.", nameof(id));
            Id = id;
            Name = name;
            Victory = victory ?? throw new ArgumentNullException(nameof(victory));
            Tree = tree ?? throw new ArgumentNullException(nameof(tree));
            var extra = actions.ToArray();
            Actions = new ReadOnlyDictionary<string, ActionDefinition>(
                GameData.Actions.Values.Concat(extra).ToDictionary(a => a.Id, StringComparer.Ordinal));
            Powers = Array.AsReadOnly(extra.Where(a => a.Rules.Kind == ActionKind.Power).Select(a => a.Id).ToArray());
        }

        public virtual GodProgress CreateProgress() => null;

        internal bool TryReadProgress(Dictionary<string, object> data, out GodProgress progress)
        {
            progress = CreateProgress();
            if (Victory.UsesRite) return progress is CthulhuProgress && progress.TryRead(data);
            return CthulhuProgress.IsAbsentFrom(data) && (progress == null || progress.TryRead(data));
        }

        public virtual void OnFounded(GameState s, string home) { }
        public virtual double SacrificeAwareness(GameState state, string regionId) => 0;
        public virtual void OnSacrifice(GameState before, GameState next, string regionId) { }
        public virtual string TalentYieldText(GameState s, string id) => "";
        public virtual void OnMonth(GameState s) { }
        public virtual Page CurrentPage(GameState s) => null;
        public virtual (string id, string title, int month)? NextPage(GameState s) => null;
        public virtual string Ending(GameState s) => "";

        public virtual string Affinity(string id) => "";
        public virtual double PressureFactor(RegionDefinition region) => 0.6 + region.InstitutionalResistance / 150.0;
        public virtual int ExpansionCost(GameState s, string id) => Actions["expand"].Influence;
        public virtual int Gathering(RegionState r, string id) => Balance.RecruitAmount;
        public virtual int Concealment(string id) => 25;
        public virtual int Burial(string id) => Balance.BuryAwareness;
        public virtual int ManifestDread(string id) => 0;
        public virtual int SiteAcceleration(GameState s, string id) => 0;
    }

    /// <summary>Per-run fields outside the shared simulation. Clone must copy any mutable collections.</summary>
    public abstract class GodProgress
    {
        public abstract GodProgress Clone();
        public abstract void WriteTo(Dictionary<string, object> state);
        public abstract bool TryRead(Dictionary<string, object> state);
    }

    public static class OldGods
    {
        public static readonly OldGod Cthulhu = new CthulhuRules();
        public static readonly IReadOnlyList<OldGod> All = Array.AsReadOnly(new[] { Cthulhu });
        static readonly Dictionary<string, OldGod> ById = All.ToDictionary(g => g.Id, StringComparer.Ordinal);
        public static OldGod Find(string id) => id != null && ById.TryGetValue(id, out var god) ? god : null;

        // Only legacy records omit oldGod. An explicit invalid id must never select a fallback.
        internal static OldGod FromSave(Dictionary<string, object> data, Func<string, OldGod> find)
        {
            string id = data.TryGetValue("oldGod", out var value) ? value as string : Cthulhu.Id;
            if (string.IsNullOrWhiteSpace(id) || find == null) return null;
            var god = find(id);
            return god?.Id == id ? god : null;
        }
    }
}
