namespace Awakening.Core.Rules
{
    /// <summary>Stateless objective. Keep counters and milestones in the run's GodProgress.</summary>
    public abstract class VictoryCondition
    {
        public abstract string Title { get; }
        public abstract string Goal(GameState state);
        public abstract string VictoryReason { get; }

        /// <summary>Pure predicate, also checked when loading a won game. Must work with status "won".</summary>
        public abstract bool IsSatisfied(GameState state);
        public virtual bool CheckAfterCommands => true;
        public virtual void AdvanceMonth(GameState state) { }
        public virtual void AfterWorldTick(GameState state) { }
        public virtual bool CanConcede(GameState state) => false;
        public virtual string ConcededReason => "The cult abandons its cause.";
        public virtual string AwarenessReason => "The world knows. Every cell is hunted.";
        public virtual string DeadlineReason(GameState state) => "Time ran out. " + Goal(state);

        public bool UsesRite => this is CthulhuRite;
    }
}
