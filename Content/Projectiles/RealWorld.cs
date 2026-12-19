using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Children;
using ZensLiveWorkshop.Content.Utilities;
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

        /// <summary><c>Main.player[Projectile.owner].controlUseItem</c> (a Player field, tModLoader.dll), as the generated code reads it.</summary>
        public bool OwnerControlUseItem => Main.player[_projectile.owner].controlUseItem;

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

        // ---------------------------------------------------------------- hits and enemies (step 5)

        /// <summary>No enemy is being hit (any hook but OnHitNPC).</summary>
        private const int NoEnemy = -1;

        /// <summary>Vanilla's "not a critter" rule (ExampleHomingProjectile, CanBeChasedBy): lifeMax must be above this.</summary>
        private const int CritterLifeMax = 5;

        /// <inheritdoc/>
        public int HitEnemy { get; private set; } = NoEnemy;

        /// <inheritdoc/>
        public int HitDamage { get; private set; }

        /// <inheritdoc/>
        public int HitSourceDamage { get; private set; }

        /// <summary>InterpreterProjectile.OnHitNPC, before the runner: OnHitNPC's target, damageDone and hit.SourceDamage.</summary>
        public void BeginHit(int enemy, int damageDone, int sourceDamage)
        {
            HitEnemy = enemy;
            HitDamage = damageDone;
            HitSourceDamage = sourceDamage;
        }

        /// <summary>InterpreterProjectile.OnHitNPC, after the runner: no hit context in the other hooks.</summary>
        public void EndHit()
        {
            HitEnemy = NoEnemy;
            HitDamage = 0;
            HitSourceDamage = 0;
        }

        /// <summary>
        /// The generated "Enemies nearby" loop (Behavior.Targets.EnemyScope.Wrap) line for line: <c>foreach (NPC npc in
        /// Main.ActiveNPCs)</c>, skip friendly, critters (<c>lifeMax &lt;= 5</c>) and <c>dontTakeDamage</c>, keep the centres
        /// within the radius (<c>Vector2.DistanceSquared</c> against the squared radius).
        /// </summary>
        public IEnumerable<int> EnemiesWithin(Vector2 from, float radius)
        {
            float radiusSquared = radius * radius;
            List<int> enemies = new List<int>();
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.lifeMax <= CritterLifeMax || npc.dontTakeDamage)
                    continue;
                if (Vector2.DistanceSquared(npc.Center, from) > radiusSquared)
                    continue;
                enemies.Add(npc.whoAmI);
            }
            return enemies;
        }

        /// <summary><c>NPC.AddBuff(int type, int time, bool quiet = false)</c> (tModLoader.dll): quiet false = vanilla sends it in multiplayer.</summary>
        public void AddBuff(int enemy, int buffType, int ticks)
        {
            if (enemy >= 0 && enemy < Main.maxNPCs && Main.npc[enemy].active)
                Main.npc[enemy].AddBuff(buffType, ticks);
        }

        /// <summary>
        /// <c>Player.Heal(int)</c> (IL: statLife += amount, HealEffect = the green number, capped at statLifeMax2), on the
        /// owner's machine only, as the generated <c>if (Projectile.owner == Main.myPlayer)</c>.
        /// </summary>
        public void HealOwner(int amount)
        {
            if (IsOwnerMachine)
                Main.player[_projectile.owner].Heal(amount);
        }

        /// <summary>
        /// The generated <c>npc.velocity = direction * strength [* npc.knockBackResist];</c> (the same float order: the
        /// velocity first, then the resistance). On a multiplayer client the server's next NPC sync overwrites it.
        /// </summary>
        public void SetEnemyVelocity(int enemy, Vector2 velocity, bool scaledByKnockbackResist)
        {
            if (enemy < 0 || enemy >= Main.maxNPCs || !Main.npc[enemy].active)
                return;

            NPC npc = Main.npc[enemy];
            npc.velocity = scaledByKnockbackResist ? velocity * npc.knockBackResist : velocity;
        }

        /// <summary>The generated SplashAround loop's filter and distance test, line for line (nearest point of the hitbox).</summary>
        public IEnumerable<int> EnemiesTouchingCircle(Vector2 center, float radius)
        {
            float radiusSquared = radius * radius;
            List<int> enemies = new List<int>();
            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (npc.friendly || npc.lifeMax <= CritterLifeMax || npc.dontTakeDamage)
                    continue;
                if (Vector2.DistanceSquared(NearestHitboxPoint(npc, center), center) > radiusSquared)
                    continue;
                enemies.Add(npc.whoAmI);
            }
            return enemies;
        }

        public float DistanceToEnemyHitbox(int enemy, Vector2 point)
        {
            NPC npc = Main.npc[enemy];
            return MathF.Sqrt(Vector2.DistanceSquared(NearestHitboxPoint(npc, point), point));
        }

        /// <summary>
        /// <c>NPC.SimpleStrikeNPC</c> (tModLoader.dll IL: CalculateHitInfo, StrikeNPC, then NetMessage.SendStrikeNPC when not
        /// singleplayer): no crit, the projectile's knockback and damage class. Ignores the NPC's immunity frames, like any
        /// direct strike.
        /// </summary>
        public void StrikeEnemy(int enemy, int damage, int hitDirection)
        {
            if (enemy < 0 || enemy >= Main.maxNPCs || !Main.npc[enemy].active)
                return;
            Main.npc[enemy].SimpleStrikeNPC(damage, hitDirection, false, _projectile.knockBack, _projectile.DamageType);
        }

        /// <summary>The splash flash in a world (drawn in the arena by the stage dummy, World.DamageAreaFlashSystem); nothing on a server.</summary>
        public void FlashDamageArea(Vector2 center, float radius)
        {
            if (!Main.dedServ)
                DamageAreaFlashes.InWorld.Add(center, radius);
        }

        /// <summary>
        /// <c>Projectile.NewProjectile</c> of a <see cref="ChildProjectile"/> (signature from tModLoader.dll; children spawned
        /// on the owner like ExampleMod's ExampleExplosive.OnKill), with a <see cref="ChildSpawnSource"/> that carries the
        /// spawner to the child's OnSpawn. Owner's machine only: NewProjectile sends the new projectile to everyone.
        /// </summary>
        public void SpawnChild(ChildSpawn spawn)
        {
            if (!IsOwnerMachine)
                return;

            Projectile.NewProjectile(new ChildSpawnSource(_projectile, spawn.Spawner), spawn.Center, spawn.Velocity,
                ModContent.ProjectileType<ChildProjectile>(), spawn.Damage, spawn.Knockback, _projectile.owner, spawn.Ai0, spawn.Ai1, spawn.Ai2);
        }

        /// <summary>The point of the NPC's hitbox nearest to <paramref name="point"/> (the generated <c>Vector2.Clamp</c>).</summary>
        private static Vector2 NearestHitboxPoint(NPC npc, Vector2 point) => Vector2.Clamp(point, npc.position, npc.position + npc.Size);
    }
}
