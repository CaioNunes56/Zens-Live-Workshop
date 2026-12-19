using System;

namespace ZensLiveWorkshop.Content.Parameters.Automation
{
    /// <summary>
    /// "The projectile being run is this old": while a clock is set, <see cref="ParameterSet.Get{T}"/> returns an
    /// automated parameter's value at that age (<see cref="AutomationCurve.ValueAt"/>) instead of its base value. So every
    /// block, condition and physics read automation without knowing about it, and each projectile reads its OWN age.
    /// Set by whoever runs one projectile's code (Behavior.BehaviorRunner in each hook, the hosts around what they read
    /// outside the runner), always as a scope:
    /// <code>using (AutomationClock.At(projectile.ElapsedTicks, projectile.LifetimeTicks)) { ... }</code>
    /// Outside a clock (the UI, the code generator, the timeline) every read is the base value. Scopes nest (the inner
    /// one wins and the outer one comes back on Dispose). Per thread, like the game's update loop. See the
    /// automation-tracks pattern (DRAFT).
    /// </summary>
    public static class AutomationClock
    {
        [ThreadStatic]
        private static bool _running;
        [ThreadStatic]
        private static int _ageTicks;
        [ThreadStatic]
        private static int _lifetimeTicks;

        /// <summary>Whether a projectile's clock is set (reads give automated values).</summary>
        public static bool IsRunning => _running;

        /// <summary>Sets the clock to a projectile's age until the returned scope is disposed.</summary>
        public static Scope At(int ageTicks, int lifetimeTicks)
        {
            Scope previous = new Scope(_running, _ageTicks, _lifetimeTicks);
            _running = true;
            _ageTicks = ageTicks;
            _lifetimeTicks = lifetimeTicks;
            return previous;
        }

        /// <summary>The age and lifetime of the projectile being run; false outside a clock.</summary>
        public static bool TryGet(out int ageTicks, out int lifetimeTicks)
        {
            ageTicks = _ageTicks;
            lifetimeTicks = _lifetimeTicks;
            return _running;
        }

        /// <summary>Puts back the clock that was set before <see cref="At"/> (or none).</summary>
        public readonly struct Scope : IDisposable
        {
            private readonly bool _wasRunning;
            private readonly int _previousAge;
            private readonly int _previousLifetime;

            internal Scope(bool wasRunning, int previousAge, int previousLifetime)
            {
                _wasRunning = wasRunning;
                _previousAge = previousAge;
                _previousLifetime = previousLifetime;
            }

            public void Dispose()
            {
                _running = _wasRunning;
                _ageTicks = _previousAge;
                _lifetimeTicks = _previousLifetime;
            }
        }
    }
}
