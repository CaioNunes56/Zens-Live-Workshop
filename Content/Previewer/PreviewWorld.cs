using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The menu previewer's <see cref="IBehaviorWorld"/>: what blocks do to the world lands in the previewer's
    /// <see cref="PreviewEffects"/> (approximate particles, a shake of the previewer's drawing), in simulation space.
    /// <see cref="Detached"/> discards everything: a SimulatorProjectile created without a previewer (headless checks).
    /// See the behavior-world pattern (DRAFT).
    /// </summary>
    internal sealed class PreviewWorld : IBehaviorWorld
    {
        /// <summary>A world that shows nothing (no previewer to draw it).</summary>
        public static readonly PreviewWorld Detached = new PreviewWorld(null);

        private readonly PreviewEffects _effects;

        public PreviewWorld(PreviewEffects effects)
        {
            _effects = effects;
        }

        public void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity) =>
            _effects?.AddParticle(position, dustType, velocity, scale, noGravity);

        public void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range) =>
            _effects?.AddShake(from, direction, strength, vibrationsPerSecond, frames, range);
    }
}
