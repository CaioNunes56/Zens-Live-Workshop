using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>
    /// One child projectile to spawn (<see cref="IBehaviorWorld.SpawnChild"/>): what <c>Projectile.NewProjectile</c> gets.
    /// <see cref="Ai0"/>..<see cref="Ai2"/> are the three per-spawn values the child reads from <c>Projectile.ai[]</c>
    /// (synced to every machine with the new projectile), the same layout in the interpreter and the generated child, so
    /// values decided at spawn time (automated settings read at the parent's age) reach every client.
    /// Positions are in the spawning projectile's space (spawn-relative in the menu, world pixels in a world).
    /// </summary>
    public readonly struct ChildSpawn
    {
        public IChildSpawner Spawner { get; }

        public Vector2 Center { get; }

        public Vector2 Velocity { get; }

        /// <summary>Projectile.damage of the child (0 = it deals none).</summary>
        public int Damage { get; }

        /// <summary>Projectile.knockBack of the child.</summary>
        public float Knockback { get; }

        public float Ai0 { get; }

        public float Ai1 { get; }

        public float Ai2 { get; }

        public ChildSpawn(IChildSpawner spawner, Vector2 center, Vector2 velocity, int damage, float knockback, float ai0, float ai1, float ai2)
        {
            Spawner = spawner;
            Center = center;
            Velocity = velocity;
            Damage = damage;
            Knockback = knockback;
            Ai0 = ai0;
            Ai1 = ai1;
            Ai2 = ai2;
        }

        /// <summary>The value the child reads as <c>Projectile.ai[index]</c> (0..2).</summary>
        public float Ai(int index) => index switch
        {
            0 => Ai0,
            1 => Ai1,
            2 => Ai2,
            _ => 0f,
        };
    }
}
