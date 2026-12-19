using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Children;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The menu previewer's <see cref="IBehaviorWorld"/>: what blocks do to the world lands in the previewer's
    /// <see cref="PreviewEffects"/> (approximate particles, a shake of the previewer's drawing), in simulation space.
    /// The menu has no NPCs (no enemy is ever found) and one player (always the owner's machine); the cursor is the mouse
    /// in simulation space, set by the previewer every frame (<see cref="Cursor"/>).
    /// <see cref="Detached"/> discards everything: a SimulatorProjectile created without a previewer (headless checks).
    /// See the behavior-world pattern (DRAFT).
    /// </summary>
    internal sealed class PreviewWorld : IBehaviorWorld
    {
        /// <summary>A world that shows nothing (no previewer to draw it).</summary>
        public static readonly PreviewWorld Detached = new PreviewWorld(null);

        /// <summary>Returned by <see cref="FindNearestEnemy"/>: the menu has no NPCs.</summary>
        private const int NoEnemy = -1;

        private readonly PreviewEffects _effects;
        /// <summary>The previewer's child projectiles (Wave Block rings); null = spawns are discarded (<see cref="Detached"/>).</summary>
        private readonly PreviewChildren _children;

        public PreviewWorld(PreviewEffects effects, PreviewChildren children = null)
        {
            _effects = effects;
            _children = children;
        }

        /// <summary>
        /// The mouse in simulation space (spawn-relative, unzoomed, Y down: the inverse of PlayerPreviewer.ToScreenPosition),
        /// set by PlayerPreviewer every frame before the projectiles' ticks. Zero until then (and for <see cref="Detached"/>).
        /// </summary>
        public Vector2 Cursor { get; set; }

        public void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity) =>
            _effects?.AddParticle(position, dustType, velocity, scale, noGravity);

        public void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range) =>
            _effects?.AddShake(from, direction, strength, vibrationsPerSecond, frames, range);

        /// <summary>The menu previewer is the only machine: it is always the owner's.</summary>
        public bool IsOwnerMachine => true;

        public Vector2 CursorWorld => Cursor;

        /// <summary>The left mouse button held over the previewer (set by PlayerPreviewer every frame, like <see cref="Cursor"/>).</summary>
        public bool UseButtonHeld { get; set; }

        public bool OwnerControlUseItem => UseButtonHeld;

        /// <summary>No NPCs in the menu: enemy-based blocks say so in their option descriptions ("test it in the arena").</summary>
        public int FindNearestEnemy(Vector2 from, float maxDistance, bool needsLineOfSight) => NoEnemy;

        public bool TryGetEnemyCenter(int enemy, out Vector2 center)
        {
            center = Vector2.Zero;
            return false;
        }

        /// <summary>The menu never hits an NPC (no On hit NPC event runs there).</summary>
        public int HitEnemy => NoEnemy;

        public int HitDamage => 0;

        public int HitSourceDamage => 0;

        public IEnumerable<int> EnemiesWithin(Vector2 from, float radius) => Array.Empty<int>();

        /// <summary>No NPCs to buff (never called: no enemy is ever found or hit in the menu).</summary>
        public void AddBuff(int enemy, int buffType, int ticks)
        {
        }

        /// <summary>The menu player has no life to heal: Lifesteal's option descriptions send the user to the arena.</summary>
        public void HealOwner(int amount)
        {
        }

        /// <summary>No NPCs to push.</summary>
        public void SetEnemyVelocity(int enemy, Vector2 velocity, bool scaledByKnockbackResist)
        {
        }

        /// <summary>No NPCs: the splash area is only drawn in the menu ("Show damage area").</summary>
        public IEnumerable<int> EnemiesTouchingCircle(Vector2 center, float radius) => Array.Empty<int>();

        public float DistanceToEnemyHitbox(int enemy, Vector2 point) => 0f;

        public void StrikeEnemy(int enemy, int damage, int hitDirection)
        {
        }

        /// <summary>Into the previewer's flashes (PreviewEffects), drawn with "Show damage area".</summary>
        public void FlashDamageArea(Vector2 center, float radius) => _effects?.Flashes.Add(center, radius);

        /// <summary>Into the previewer's children (PreviewChildren): first tick on the next simulation tick.</summary>
        public void SpawnChild(ChildSpawn spawn) => _children?.Add(spawn);
    }
}
