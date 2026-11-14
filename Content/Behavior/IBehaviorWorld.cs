using Microsoft.Xna.Framework;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior.Children;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// Everything "outside the projectile" a block can reach, behind ONE facade member
    /// (<see cref="IBehaviorProjectile.World"/>), so the projectile facade doesn't grow by a member per effect and the
    /// menu / world split is two small classes: Previewer.PreviewWorld (the menu previewer: its own approximate particles
    /// and shake, Previewer.PreviewEffects) and Projectiles.RealWorld (a real world: Terraria's Dust and camera modifiers).
    /// Every member is named after, and means, the Terraria member the generated code calls; positions are in the same
    /// space as <see cref="IBehaviorProjectile.Center"/> (spawn-relative in the menu, world pixels in a world), Y down.
    /// <para>Members are added by the step that first needs them (no speculative members; Plans/NewBlocks.md M1):
    /// step 3 = the effects half (dust, screen shake); step 4 = the targets half (owner machine, cursor, nearest enemy);
    /// step 5 = hits and enemies (the hit context, enemies in a radius, buffs, healing the owner).
    /// Enemies are indexes into <c>Main.npc</c> (<c>NPC.whoAmI</c>), never NPC objects, so this namespace keeps no
    /// Terraria entity types and a state slot can hold one. See the behavior-world pattern (DRAFT).</para>
    /// </summary>
    public interface IBehaviorWorld
    {
        /// <summary>
        /// One particle: <c>Dust dust = Dust.NewDustPerfect(position, dustType, velocity, 0, default, scale);
        /// dust.noGravity = noGravity;</c> (a vanilla <c>DustID</c>). Visual only: the menu draws an approximation,
        /// a world the real dust; nothing on a dedicated server.
        /// </summary>
        void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity);

        /// <summary>
        /// A screen shake: <c>new PunchCameraModifier(from, direction, strength, vibrationsPerSecond, frames, range, id)</c>
        /// added to the camera (Main.instance.CameraModifiers; in the workshop arena StageCamera's own stack, since the
        /// arena camera overwrites the screen position after vanilla's modifiers). The shake fades out over
        /// <paramref name="frames"/> and with the distance from <paramref name="from"/> to the view's centre (none beyond
        /// <paramref name="range"/>). The menu shakes its own drawing.
        /// </summary>
        void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range);

        // ---------------------------------------------------------------- targets (step 4: Homing, Magnet, Orbit's cursor)

        /// <summary>
        /// <c>Projectile.owner == Main.myPlayer</c>: this machine is the projectile owner's, the only one that knows the
        /// owner's cursor (and the only one OnHitNPC runs on). Always true in the menu previewer.
        /// </summary>
        bool IsOwnerMachine { get; }

        /// <summary>
        /// <c>Main.MouseWorld</c>: the cursor in the same space as <see cref="IBehaviorProjectile.Center"/>. Only meaningful
        /// where <see cref="IsOwnerMachine"/> (another machine sees its own mouse): blocks store it in a Synced slot
        /// (Behavior.Targets.TargetSelector). Menu: the mouse in simulation space (spawn-relative, unzoomed).
        /// </summary>
        Vector2 CursorWorld { get; }

        /// <summary>
        /// <c>Main.player[Projectile.owner].controlUseItem</c>: the owner holds the use button (left click) this tick. Only
        /// meaningful where <see cref="IsOwnerMachine"/>: blocks store it in a Synced slot (TargetSelector.ResolveHolding).
        /// Arena: auto-swing presses it every tick (held); without auto-swing, the click on the stage. Menu: the left mouse
        /// button held over the previewer (step 10: Follow Cursor's "Only while holding the button").
        /// </summary>
        bool OwnerControlUseItem { get; }

        /// <summary>
        /// The nearest enemy a homing projectile may chase, as an index into <c>Main.npc</c>, or -1 for none: the generated
        /// <c>FindNearestEnemy</c> helper (ExampleMod's ExampleHomingProjectile): every active NPC with
        /// <c>npc.CanBeChasedBy()</c>, in line of sight (<c>Collision.CanHit(from, 1, 1, npc.position, npc.width,
        /// npc.height)</c>) when <paramref name="needsLineOfSight"/>, with its centre closer than
        /// <paramref name="maxDistance"/>. Menu: always -1 (no NPCs).
        /// </summary>
        int FindNearestEnemy(Vector2 from, float maxDistance, bool needsLineOfSight);

        /// <summary><c>Main.npc[enemy].Center</c> while that NPC is active; false otherwise (and always in the menu).</summary>
        bool TryGetEnemyCenter(int enemy, out Vector2 center);

        // ---------------------------------------------------------------- hits and enemies (step 5: Debuff, Lifesteal)

        /// <summary>
        /// While the On hit NPC event's actions run: OnHitNPC's <c>target.whoAmI</c> (set by the host before
        /// BehaviorRunner.OnHitNPC and cleared after, like ImpactOldVelocity); -1 in every other hook and in the menu.
        /// </summary>
        int HitEnemy { get; }

        /// <summary>OnHitNPC's <c>damageDone</c> while the On hit NPC actions run; 0 elsewhere.</summary>
        int HitDamage { get; }

        /// <summary>OnHitNPC's <c>hit.SourceDamage</c> (the hit's damage before the target's defense) while the On hit NPC actions run; 0 elsewhere.</summary>
        int HitSourceDamage { get; }

        /// <summary>
        /// The enemies whose centre is within <paramref name="radius"/> of <paramref name="from"/>: active, not friendly,
        /// <c>lifeMax &gt; 5</c>, not <c>dontTakeDamage</c> (NOT CanBeChasedBy: a debuff should reach a target dummy), in
        /// <c>Main.npc</c> order. The generated twin is Behavior.Targets.EnemyScope's loop. Empty in the menu.
        /// </summary>
        IEnumerable<int> EnemiesWithin(Vector2 from, float radius);

        /// <summary><c>Main.npc[enemy].AddBuff(buffType, ticks)</c> (vanilla sends it in multiplayer: quiet = false). Nothing in the menu.</summary>
        void AddBuff(int enemy, int buffType, int ticks);

        /// <summary>
        /// <c>Main.player[Projectile.owner].Heal(amount)</c> on the owner's machine only (life + the green number, capped at
        /// the maximum life). Nothing in the menu.
        /// </summary>
        void HealOwner(int amount);

        /// <summary>
        /// Step 6 (Push): <c>npc.velocity = velocity * npc.knockBackResist</c> when <paramref name="scaledByKnockbackResist"/>,
        /// else <c>npc.velocity = velocity</c>. Singleplayer / host only: the server owns NPCs. Nothing in the menu.
        /// </summary>
        void SetEnemyVelocity(int enemy, Vector2 velocity, bool scaledByKnockbackResist);

        // ---------------------------------------------------------------- splash area (Plans/BlackHole.md step 1)

        /// <summary>
        /// The enemies whose hitbox reaches into the circle of <paramref name="radius"/> around <paramref name="center"/>
        /// (the nearest point of the rectangle within the radius): active, not friendly, <c>lifeMax &gt; 5</c>, not
        /// <c>dontTakeDamage</c>, in <c>Main.npc</c> order. Generated twin: SplashDamage's helper loop. Empty in the menu.
        /// </summary>
        IEnumerable<int> EnemiesTouchingCircle(Vector2 center, float radius);

        /// <summary>The distance from <paramref name="point"/> to the nearest point of the enemy's hitbox (0 inside it).</summary>
        float DistanceToEnemyHitbox(int enemy, Vector2 point);

        /// <summary>
        /// <c>Main.npc[enemy].SimpleStrikeNPC(damage, hitDirection, false, Projectile.knockBack, Projectile.DamageType)</c>:
        /// a strike (damage number, knockback, death) sent in multiplayer by SimpleStrikeNPC itself. Nothing in the menu.
        /// </summary>
        void StrikeEnemy(int enemy, int damage, int hitDirection);

        /// <summary>
        /// A visual only (Black hole step 2): a splash struck here; with "Show damage area" the area flashes briefly
        /// (Utilities.DamageAreaFlashes). Nothing reads it back and the generated code has no flash.
        /// </summary>
        void FlashDamageArea(Vector2 center, float radius);

        // ---------------------------------------------------------------- child projectiles (Plans/EffectBlocks.md)

        /// <summary>
        /// <c>Projectile.NewProjectile(source, center, velocity, type, damage, knockback, Projectile.owner, ai0, ai1, ai2)</c>:
        /// a child projectile (the Wave Block's ring). Call it only where <see cref="IsOwnerMachine"/> (vanilla spawns on the
        /// owner, and NewProjectile sends the new projectile to everyone). Menu: the previewer's children
        /// (Previewer.PreviewChildren); world: Projectiles.ChildProjectile. See the child-projectiles pattern (DRAFT).
        /// </summary>
        void SpawnChild(ChildSpawn spawn);
    }
}
