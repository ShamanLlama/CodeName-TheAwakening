using System;

namespace Awakening.Core.Rules
{
    public enum ActionKind { Common, Power, Choice }

    /// <summary>Each catalog entry binds its preview and effect together. The engine owns payment and logging.</summary>
    public sealed class ActionRules
    {
        public ActionKind Kind { get; }
        internal readonly Func<GameState, string, string, ActionPreview> Preview;
        internal readonly Action<GameState, GameState, string, string, ActionPreview> Apply;

        public ActionRules(ActionKind kind, Func<GameState, string, string, ActionPreview> preview,
            Action<GameState, GameState, string, string, ActionPreview> apply)
        {
            Kind = kind;
            Preview = preview ?? throw new ArgumentNullException(nameof(preview));
            Apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        public ActionDefinition Define(string id, string name, string description,
            int influence = 0, int dread = 0, int followers = 0, int cooldown = 0) =>
            new ActionDefinition(this, id, name, description, influence, dread, followers, cooldown);
    }

    public sealed class ActionDefinition
    {
        public readonly ActionRules Rules;
        public readonly string Id, Name, Description;
        public readonly int Influence, Dread, Followers, Cooldown;

        internal ActionDefinition(ActionRules rules, string id, string name, string description,
            int influence, int dread, int followers, int cooldown)
        {
            Rules = rules;
            Id = id;
            Name = name;
            Description = description;
            Influence = influence;
            Dread = dread;
            Followers = followers;
            Cooldown = cooldown;
        }
    }
}
