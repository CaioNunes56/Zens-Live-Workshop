using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>
    /// A child projectile as its <see cref="ChildBehavior"/> sees it. Menu: Previewer.PreviewChild (spawn-relative,
    /// its own tick counter); world: Projectiles.RealChildBody over the real Projectile. Same meanings as the generated
    /// child's members.
    /// </summary>
    public interface IChildBody
    {
        /// <summary>Projectile.Center: where it was spawned (children of this step don't move).</summary>
        Vector2 Center { get; }

        /// <summary>
        /// Ticks since its first AI tick: the generated <c>Duration - Projectile.timeLeft</c>. 0 during the first AI call; the
        /// drawing after a tick sees the next value (timeLeft-- comes before drawing, in both hosts).
        /// </summary>
        int AgeTicks { get; }

        /// <summary><c>Projectile.ai[index]</c> (0..2): the per-spawn values of <see cref="ChildSpawn"/>.</summary>
        float Ai(int index);
    }
}
