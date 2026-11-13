using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.World;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>
    /// A real world as the behaviour sees it (<see cref="IBehaviorWorld"/>, the in-world interpreter's): exactly the calls
    /// the generated code makes (ParticlesBlock / ScreenShakeBlock; the targets of Behavior.Targets.TargetSelector and its
    /// generated FindNearestEnemy helper), in world pixels. One per <see cref="RealProjectileFacade"/>, over its projectile.
    /// See the behavior-world pattern (DRAFT).
    /// </summary>
    internal sealed class RealWorld : IBehaviorWorld
    {
        /// <summary>
        /// PunchCameraModifier's unique identity: CameraModifierStack.Add first removes the modifiers with the same identity
        /// (RemoveIdenticalModifiers), so a new shake from the workshop projectile replaces the running one instead of piling
        /// up. The generated code passes its ModProjectile's FullName, the same idea (one identity per projectile type).
        /// </summary>
        private const string ShakeIdentity = "ZensLiveWorkshop/WorkshopProjectileShake";

        /// <summary>
        /// Collision.CanHit's size of the projectile end of the sight line: a point (ExampleMod's ExampleHomingProjectile
        /// passes <c>Projectile.Center, 1, 1</c>), the same numbers as the generated helper.
        /// </summary>
        private const int SightLinePointSize = 1;

        private readonly Projectile _projectile;

        public RealWorld(Projectile projectile)
        {
            _projectile = projectile;
        }

        /// <summary>
        /// <c>Dust.NewDustPerfect(position, dustType, velocity, 0, default, scale)</c> + <c>noGravity</c> (signature from
        /// tModLoader.dll; ExampleMod sets noGravity the same way). Skipped on a dedicated server (no graphics, nobody sees it),
        /// like the generated <c>if (!Main.dedServ)</c>.
        /// </summary>
        public void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity)
        {
            if (Main.dedServ)
                return;

            Dust dust = Dust.NewDustPerfect(position, dustType, velocity, 0, default, scale);
            dust.noGravity = noGravity;
        }

        /// <summary>
        /// ExampleMod MinionBossBody's call: a PunchCameraModifier on Main.instance.CameraModifiers. In the workshop arena
        /// StageCamera sets the screen position AFTER vanilla applies its modifiers, which would swallow the shake, so there
        /// it goes to StageCamera's own stack (applied after the arena framing). Nothing on a dedicated server (no camera).
        /// </summary>
        public void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range)
        {
            if (Main.dedServ)
                return;

            PunchCameraModifier modifier = new PunchCameraModifier(from, direction, strength, vibrationsPerSecond, frames, range, ShakeIdentity);
            if (WorkshopArena.IsPlayerInside)
                StageCamera.AddShake(modifier);
            else
                Main.instance.CameraModifiers.Add(modifier);
        }

        /// <summary><c>Projectile.owner == Main.myPlayer</c>, as the generated code tests it.</summary>
        public bool IsOwnerMachine => _projectile.owner == Main.myPlayer;

        /// <summary><c>Main.MouseWorld</c> (this machine's mouse: only meaningful on the owner's).</summary>
        public Vector2 CursorWorld => Main.MouseWorld;

        /// <summary>
        /// Line for line the generated FindNearestEnemy helper (TargetSelector), which is ExampleMod's
        /// ExampleHomingProjectile.FindClosestNPC: <c>foreach (NPC npc in Main.ActiveNPCs)</c>, <c>npc.CanBeChasedBy()</c>
        /// (false for immortal NPCs, critters, friendly NPCs), <c>Collision.CanHit</c> for the line of sight, the nearest by
        /// <c>Vector2.DistanceSquared</c> strictly under the squared range.
        /// </summary>
        public int FindNearestEnemy(Vector2 from, float maxDistance, bool needsLineOfSight)
        {
            int nearest = -1;
            float nearestDistanceSquared = maxDistance * maxDistance;
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy())
                    continue;
                if (needsLineOfSight && !Collision.CanHit(from, SightLinePointSize, SightLinePointSize, npc.position, npc.width, npc.height))
                    continue;

                float distanceSquared = Vector2.DistanceSquared(npc.Center, from);
                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearest = npc.whoAmI;
                }
            }
            return nearest;
        }

        /// <summary><c>Main.npc[enemy].Center</c> while it is active.</summary>
        public bool TryGetEnemyCenter(int enemy, out Vector2 center)
        {
            if (enemy >= 0 && enemy < Main.maxNPCs && Main.npc[enemy].active)
            {
                center = Main.npc[enemy].Center;
                return true;
            }

            center = Vector2.Zero;
            return false;
        }
    }
}
