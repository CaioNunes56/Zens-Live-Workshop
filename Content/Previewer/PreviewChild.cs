using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.Behavior.Children;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// One child projectile in the menu previewer (Plans/EffectBlocks.md): the menu's host of a <see cref="ChildBehavior"/>,
    /// in simulation space (spawn-relative, Y down), stepped in Projectiles.ChildProjectile's order: <see cref="ChildBehavior.Tick"/>
    /// (AI), then the age goes up (timeLeft--), and the child is gone once its age reaches its lifetime. The menu has no
    /// NPCs, so nothing is ever hit. Lives on after the projectile that spawned it.
    /// </summary>
    internal sealed class PreviewChild : IChildBody
    {
        private readonly ChildSpawn _spawn;
        private readonly int _lifetimeTicks;

        public PreviewChild(ChildSpawn spawn)
        {
            _spawn = spawn;
            Behavior = spawn.Spawner.CreateChild();
            _lifetimeTicks = Behavior.LifetimeTicks(this);
        }

        public ChildBehavior Behavior { get; }

        public Vector2 Center => _spawn.Center;

        public int AgeTicks { get; private set; }

        public bool Active => AgeTicks < _lifetimeTicks;

        public float Ai(int index) => _spawn.Ai(index);

        /// <summary>One AI tick: the behaviour's tick, then a tick older.</summary>
        public void Step()
        {
            Behavior.Tick(this);
            AgeTicks++;
        }
    }
}
