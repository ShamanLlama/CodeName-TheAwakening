using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Awakening.Core.Rules
{
    public sealed class BranchDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }

        public BranchDefinition(string id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
        }
    }

    public sealed class TalentDefinition
    {
        public string Id { get; }
        public string Branch { get; }
        public int Tier { get; }
        public string Name { get; }
        public string Description { get; }
        public string Excludes { get; }
        /// <summary>The first prerequisite is mandatory. If more follow, at least one of those is required.</summary>
        public IReadOnlyList<string> Requires { get; }

        public TalentDefinition(string id, string branch, int tier, string name, string description,
            string excludes = null, params string[] requires)
        {
            Id = id;
            Branch = branch;
            Tier = tier;
            Name = name;
            Description = description;
            Excludes = excludes;
            Requires = Array.AsReadOnly(requires.ToArray());
        }
    }

    /// <summary>Capstone-specific checks and effects. GameEngine handles ownership and single use.</summary>
    public sealed class Invocation
    {
        public string Id { get; }
        public Func<GameState, string> Reason { get; }
        public Func<GameState, string> Risk { get; }
        internal Action<GameState> Apply { get; }

        public Invocation(string id, Func<GameState, string> reason, Func<GameState, string> risk, Action<GameState> apply)
        {
            Id = id;
            Reason = reason ?? throw new ArgumentNullException(nameof(reason));
            Risk = risk ?? throw new ArgumentNullException(nameof(risk));
            Apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }
    }

    /// <summary>One Old God's tree in display order. The run owns the list of talents taken.</summary>
    public sealed class TalentTree
    {
        public IReadOnlyList<string> BranchIds { get; }
        public IReadOnlyList<string> TalentIds { get; }
        public IReadOnlyList<string> InvokableTalentIds { get; }
        public IReadOnlyDictionary<string, BranchDefinition> Branches { get; }
        public IReadOnlyDictionary<string, TalentDefinition> Talents { get; }
        public IReadOnlyDictionary<string, Invocation> Invocations { get; }

        public TalentTree(IEnumerable<BranchDefinition> branches, IEnumerable<TalentDefinition> talents,
            params Invocation[] invocations)
        {
            var branchList = branches.ToArray();
            var nodes = talents.ToArray();
            BranchIds = Array.AsReadOnly(branchList.Select(b => b.Id).ToArray());
            TalentIds = Array.AsReadOnly(nodes.Select(t => t.Id).ToArray());
            Branches = new ReadOnlyDictionary<string, BranchDefinition>(branchList.ToDictionary(b => b.Id));
            Talents = new ReadOnlyDictionary<string, TalentDefinition>(nodes.ToDictionary(t => t.Id));
            Invocations = new ReadOnlyDictionary<string, Invocation>(invocations.ToDictionary(i => i.Id));
            InvokableTalentIds = Array.AsReadOnly(invocations.Select(i => i.Id).ToArray());

            foreach (var node in nodes)
            {
                if (!Branches.ContainsKey(node.Branch) || node.Requires.Any(id => !Talents.ContainsKey(id))
                    || node.Excludes != null && (!Talents.TryGetValue(node.Excludes, out var sibling) || sibling.Excludes != node.Id))
                    throw new ArgumentException($"Invalid talent reference in {node.Id}.", nameof(talents));
            }
            if (InvokableTalentIds.Any(id => !Talents.TryGetValue(id, out var node) || node.Tier != 3))
                throw new ArgumentException("Only capstones can be invoked.", nameof(invocations));
        }

        public bool IsInvokable(string id) => id != null && Invocations.ContainsKey(id);

        // The same missing tiers determine the purchase prompt and the cost to reach a capstone.
        static (bool root, bool middle) MissingTiers(TalentDefinition t, IReadOnlyList<string> taken) =>
            (t.Requires.Count > 0 && !taken.Contains(t.Requires[0]),
             t.Requires.Count > 1 && !t.Requires.Skip(1).Any(taken.Contains));

        internal int CapstonePurchases(IReadOnlyList<string> taken, string id)
        {
            if (taken.Contains(id)) return 0;
            var missing = MissingTiers(Talents[id], taken);
            return 1 + (missing.root ? 1 : 0) + (missing.middle ? 1 : 0);
        }

        /// <summary>Shared by live commands and save validation, independent of time and Influence.</summary>
        public string RequirementReason(IReadOnlyList<string> taken, string id)
        {
            if (id == null || !Talents.TryGetValue(id, out var t)) return "Unknown talent.";
            if (taken.Contains(id)) return "Already taken.";
            if (t.Excludes != null && taken.Contains(t.Excludes)) return "Closed for this run: the cult chose " + Talents[t.Excludes].Name + ".";
            var missing = MissingTiers(t, taken);
            if (!missing.root && !missing.middle) return "";
            string root = missing.root ? Talents[t.Requires[0]].Name : "";
            string alternatives = missing.middle ? string.Join(" or ", t.Requires.Skip(1).Select(r => Talents[r].Name)) : "";
            return "Requires " + root + (missing.root && missing.middle ? " and " : "") + alternatives + ".";
        }
    }
}
