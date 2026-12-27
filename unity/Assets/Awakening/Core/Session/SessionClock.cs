using System;
using Awakening.Core.Rules;

namespace Awakening.Core.Session
{
    public enum SessionScreen { Start, Game }

    /// <summary>A platform visibility observation in the same monotonic milliseconds as the clock.</summary>
    public readonly struct SessionVisibilityChange
    {
        public readonly long At;
        public readonly bool Focused, Visible;
        public SessionVisibilityChange(long at, bool focused, bool visible)
        {
            At = at;
            Focused = focused;
            Visible = visible;
        }
    }

    /// <summary>
    /// Visibility and menu holds govern both the simulation and its time accounting.
    /// Frame deltas advance the game. Monotonic timestamps only measure observed time.
    /// </summary>
    internal sealed class SessionClock
    {
        internal SessionScreen Screen { get; private set; } = SessionScreen.Start;
        internal int Holds { get; private set; }
        internal bool Focused { get; private set; } = true;
        internal bool Visible { get; private set; } = true;
        bool Background => !Focused || !Visible;
        bool _resumedBetweenFrames;
        double _fraction;
        long _at;
        string _mode = "excluded";

        internal SessionClock(long now) => _at = now;

        bool Simulating(GameState state) => !Background && Screen == SessionScreen.Game && Holds == 0
            && state != null && GameEngine.IsActive(state) && state.Speed != 0;

        internal string Mode(GameState state)
        {
            if (Background) return "background";
            if (state == null || Screen != SessionScreen.Game || GameEngine.IsOver(state)) return "excluded";
            return Simulating(state) ? "simulation" : "planning";
        }

        internal void Sync(GameState state) => _mode = Mode(state);
        internal void ResetFraction() => _fraction = 0;

        internal void Show(SessionScreen screen)
        {
            Holds = 0;
            Screen = screen;
            ResetFraction();
        }

        internal void Hold() => Holds++;
        internal void Release() => Holds = Math.Max(0, Holds - 1);

        internal void Observe(bool focused, bool visible)
        {
            if (Background && focused && visible) _resumedBetweenFrames = true;
            Focused = focused;
            Visible = visible;
        }

        // Attribute the interval to the mode in effect before this observation.
        internal (int milliseconds, string mode, bool gap) Account(long at)
        {
            if (at <= _at) return (0, _mode, false);
            int elapsed = (int)Math.Min(int.MaxValue, at - _at);
            _at = at;
            bool gap = elapsed > 30000 && _mode != "background";
            return (elapsed, gap ? "excluded" : _mode, gap);
        }

        internal int TakeMonths(GameState state, double delta)
        {
            // Both browser callbacks can arrive in one frame. Its delta includes hidden time.
            if (_resumedBetweenFrames)
            {
                _resumedBetweenFrames = false;
                return 0;
            }
            if (!Simulating(state) || delta <= 0 || double.IsNaN(delta) || double.IsInfinity(delta)) return 0;
            _fraction += Math.Min(delta, 0.5) * state.Speed / Balance.SecondsPerMonth;
            int months = (int)Math.Floor(_fraction);
            _fraction -= months;
            return months;
        }
    }
}
