using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>
    /// What one child projectile does (Plans/EffectBlocks.md), one instance per child, made by its
    /// <see cref="IChildSpawner"/>. The hosts call it in Projectile.Update's order: <see cref="Tick"/> from AI, then
    /// <see cref="Touches"/> for each enemy (Projectile.Damage, owner only), the lifetime counted down, and
    /// <see cref="Draw"/> after the tick. The Wave Block's is <see cref="RingWave"/>; a later child that runs a timeline
    /// (the after-death timeline, Spawn projectile) hosts a BehaviorRunner inside its behaviour.
    /// </summary>
    public abstract class ChildBehavior
    {
        /// <summary>How many AI ticks the child lives (its timeLeft, set on its first AI tick from the per-spawn values).</summary>
        public abstract int LifetimeTicks(IChildBody body);

        /// <summary>Whether it hurts enemies at all (false = a visual only: ModProjectile.CanDamage returns false).</summary>
        public virtual bool DealsDamage => true;

        /// <summary>Once per AI tick (animation and the like).</summary>
        public virtual void Tick(IChildBody body)
        {
        }

        /// <summary>ModProjectile.Colliding: whether the enemy with this hitbox is touched this tick.</summary>
        public abstract bool Touches(IChildBody body, Rectangle enemyHitbox);

        /// <summary>The knockback direction for a hit on that enemy (-1 left, 1 right; HitModifiers.HitDirectionOverride).</summary>
        public abstract int HitDirection(IChildBody body, Rectangle enemyHitbox);

        /// <summary>Draws the child.</summary>
        public abstract void Draw(IChildBody body, IChildCanvas canvas);

        /// <summary>
        /// The ring band that can hit this tick, for "Show damage area" (inner and outer radius around the centre); false
        /// when the child has none to show.
        /// </summary>
        public virtual bool TryGetDamageBand(IChildBody body, out float innerRadius, out float outerRadius)
        {
            innerRadius = 0f;
            outerRadius = 0f;
            return false;
        }
    }
}
