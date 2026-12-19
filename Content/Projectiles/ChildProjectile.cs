using Microsoft.Xna.Framework;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Children;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>
    /// The in-world interpreter of child projectiles (Plans/EffectBlocks.md): ONE ModProjectile type for every child a
    /// block spawns (the Wave Block's ring today), running the <see cref="ChildBehavior"/> its spawner makes. Spawned by
    /// RealWorld.SpawnChild on the owner's machine with a <see cref="ChildSpawnSource"/>; the per-spawn values are its
    /// ai[0..2] (synced with the new projectile), the spawner's index in <see cref="ChildSpawners.InRunOrder"/> travels in
    /// <see cref="SendExtraAI"/>. Hooks in Projectile.Update's order: AI (first tick: find the behaviour, timeLeft = its
    /// lifetime) -&gt; Damage (<see cref="Colliding"/>, owner only) -&gt; timeLeft-- -&gt; drawn after. Each enemy is hit once
    /// per child (local NPC immunity, cooldown -1), like a piercing projectile. Generated twin: one class per spawner
    /// (CodeGeneration.ChildCodeGenerator). See the child-projectiles and custom-collision patterns (DRAFT).
    /// </summary>
    public class ChildProjectile : ModProjectile
    {
        /// <summary>The hitbox is never used for hits (<see cref="Colliding"/> decides), so it stays a small square at the centre.</summary>
        private const int HitboxSize = 2;
        /// <summary>timeLeft until the first AI tick sets the lifetime from the per-spawn values.</summary>
        private const int TimeLeftBeforeStart = 2;

        /// <summary>The owner's: from OnSpawn's source.</summary>
        private IChildSpawner _spawner;
        /// <summary>Other machines': the spawner's index received with the projectile.</summary>
        private int _spawnerIndex = ChildSpawners.NoIndex;
        private ChildBehavior _behavior;
        private RealChildBody _body;

        /// <summary>An existing asset of this mod (ModProjectile.Texture must name one): the built-in ring's segment.</summary>
        public override string Texture => ChildTextures.RingSegmentPath;

        private static BehaviorGraph Graph => WorkshopProject.Current.Projectile.Behavior;

        public override void SetDefaults()
        {
            Projectile.width = HitboxSize;
            Projectile.height = HitboxSize;
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.penetrate = -1;                  // never used up
            Projectile.usesLocalNPCImmunity = true;     // each enemy once per child
            Projectile.localNPCHitCooldown = ProjectileStatsSettings.HitEachNPCOnce;
            Projectile.tileCollide = false;             // stays where it was spawned
            Projectile.timeLeft = TimeLeftBeforeStart;
        }

        /// <summary>
        /// Spawning machine only (tModLoader's doc): the spawner from our source, and the parent projectile's damage class
        /// (the strikes are the owner's, so only its machine needs it). Runs before the new projectile is sent.
        /// </summary>
        public override void OnSpawn(IEntitySource source)
        {
            if (source is ChildSpawnSource childSource)
                _spawner = childSource.Spawner;
            if (source is EntitySource_Parent { Entity: Projectile parent })
                Projectile.DamageType = parent.DamageType;
        }

        public override void AI()
        {
            if (_behavior == null && !TryStart())
            {
                // Its spawner isn't in this machine's graph (edited away, or another graph): quietly gone.
                Projectile.Kill();
                return;
            }

            Projectile.velocity = Vector2.Zero;
            _behavior.Tick(_body);
        }

        /// <summary>First AI tick, on every machine: the behaviour from the spawner, and timeLeft = its lifetime (ai[] is set by now).</summary>
        private bool TryStart()
        {
            IChildSpawner spawner = _spawner ?? ChildSpawners.At(Graph, _spawnerIndex);
            if (spawner == null)
                return false;

            _behavior = spawner.CreateChild();
            int lifetimeTicks = _behavior.LifetimeTicks(new RealChildBody(Projectile, 0));
            Projectile.timeLeft = lifetimeTicks;
            _body = new RealChildBody(Projectile, lifetimeTicks);
            return true;
        }

        /// <summary>The behaviour's shape decides every hit (Projectile.Damage asks this for each NPC, no rectangle test first: tModLoader.dll IL).</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
            _behavior != null && _behavior.Touches(_body, targetHitbox);

        /// <summary>A visual-only child never deals damage.</summary>
        public override bool? CanDamage() => _behavior != null && !_behavior.DealsDamage ? false : null;

        /// <summary>Knockback away from the child's centre (HitModifiers.HitDirectionOverride, ExampleAdvancedFlailProjectile).</summary>
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (_behavior != null)
                modifiers.HitDirectionOverride = _behavior.HitDirection(_body, target.Hitbox);
        }

        /// <summary>A wave doesn't break grass, vines or pots.</summary>
        public override bool? CanCutTiles() => false;

        /// <summary>The spawner's index (the owner's from its spawner; a server relays the one it received).</summary>
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(_spawner != null ? ChildSpawners.IndexOf(Graph, _spawner) : _spawnerIndex);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            _spawnerIndex = reader.ReadInt32();
        }

        /// <summary>The behaviour draws itself (nothing before its first tick); "Show damage area" adds its band.</summary>
        public override bool PreDraw(ref Color lightColor)
        {
            if (_behavior == null)
                return false;

            _behavior.Draw(_body, _body);
            if (WorkshopProject.Current.Stage.ShowDamageArea && _behavior.TryGetDamageBand(_body, out float inner, out float outer))
                DamageAreaOverlay.DrawBand(Main.spriteBatch, Projectile.Center - Main.screenPosition, inner, outer);
            return false;
        }
    }
}
