using Microsoft.Xna.Framework;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.State;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>
    /// The in-world interpreter (ARCHITECTURE_REVIEW.md section 6, Path B): ONE ModProjectile type that runs whatever
    /// projectile the workshop describes, read at run time through <see cref="WorkshopProject"/>, so a new weapon needs no
    /// rebuild. Each projectile gets its own <see cref="BehaviorRunner"/> and state (in its <see cref="RealProjectileFacade"/>;
    /// tModLoader creates a new ModProjectile instance per projectile, ModType.NewInstance) and calls the runner from the
    /// real hooks, in the order Projectile.Update calls them in one update:
    /// <c>AI()</c> (PreAI, AI, PostAI) -&gt; HandleMovement: tile collision, <c>OnTileCollide(oldVelocity)</c> on a hit, the
    /// move -&gt; Damage: <c>OnHitNPC</c> -&gt; <c>timeLeft--</c>, Kill at 0 (<c>OnKill</c>). The previewer's
    /// SimulatorProjectile drives the same runner in the same order. See the in-world-interpreter pattern (DRAFT).
    /// <para>
    /// Same settings as the generated ModProjectile (WeaponCompiler.GenerateProjectileCode): aiStyle -1, friendly,
    /// penetrate and NPC immunity from the pierce setting, timeLeft = the lifetime in ticks, hitbox from the sprite (ProjectileHitbox), drawn by the generated
    /// PreDraw's rules. Singleplayer only for now; the comments say what multiplayer needs.
    /// </para>
    /// </summary>
    public class InterpreterProjectile : ModProjectile
    {
        /// <summary>
        /// Placeholder texture of the type (drawn only when the user's sprite can't be read): the RuntimeItem sword,
        /// with tModLoader's default asset-path rule (ModItem/ModProjectile.Texture: namespace + name, '.' -&gt; '/').
        /// The user's sprite is drawn in <see cref="PreDraw"/> from its file instead.
        /// </summary>
        private static readonly string PlaceholderTexture = (typeof(RuntimeItem).Namespace + "." + nameof(RuntimeItem)).Replace('.', '/');

        /// <summary>This projectile seen by the behaviour (facade + motion body + its state).</summary>
        private RealProjectileFacade _facade;
        /// <summary>Runs the behaviour graph on this projectile (one per projectile, like its state).</summary>
        private BehaviorRunner _runner;
        /// <summary>Whether <see cref="RealProjectileFacade.Launch"/> ran (first AI tick).</summary>
        private bool _launched;

        public override string Texture => PlaceholderTexture;

        /// <summary>
        /// Called for every new projectile of this type (ProjectileLoader.SetDefaults, after the new instance is made),
        /// on every machine, and once at load for the type's template. Reads the definition through the one access point.
        /// The real hitbox comes from the sprite on the first AI tick (Projectile.Resize keeps the spawn center).
        /// Multiplayer: the definition must be the synced project's (WorkshopProject), and with several definitions the
        /// projectile needs to know which one it runs (an id passed through ai[] at spawn reaches every client; TODOS.md).
        /// </summary>
        public override void SetDefaults()
        {
            ProjectileDefinition definition = WorkshopProject.Current.Projectile;
            int lifetimeTicks = definition.LifetimeTicks;

            Projectile.width = ProjectileHitbox.DefaultSize;
            Projectile.height = ProjectileHitbox.DefaultSize;
            Projectile.aiStyle = -1; // no vanilla AI: the behaviour graph is the AI
            Projectile.friendly = true;
            Projectile.hostile = false;
            // Pierce (the Stats panel), set like the generated projectile's SetDefaults.
            Projectile.penetrate = definition.Penetrate;
            if (definition.UsesLocalNPCImmunity)
            {
                Projectile.usesLocalNPCImmunity = true;
                Projectile.localNPCHitCooldown = ProjectileStatsSettings.HitEachNPCOnce;
            }
            Projectile.timeLeft = lifetimeTicks;
            // "Collides with tiles" off: flies through tiles, never calls OnTileCollide (as the generated SetDefaults).
            Projectile.tileCollide = definition.CollidesWithTiles;

            _facade = new RealProjectileFacade(Projectile, definition, lifetimeTicks);
            _runner = new BehaviorRunner(definition.Behavior, _facade, _facade);
        }

        /// <summary>
        /// Projectile.NewProjectile calls it last, with the velocity and owner already set (Projectile.cs.patch,
        /// ProjectileLoader.OnSpawn after ApplyStatsFromSource). Only reports the Spawn event, so it doesn't matter that
        /// it runs only on the spawning machine (tModLoader's doc): the launch setup is in <see cref="AI"/>.
        /// </summary>
        public override void OnSpawn(IEntitySource source)
        {
            _runner.OnSpawn();
        }

        /// <summary>
        /// One tick, in the generated AI()'s order: the launch setup (first tick), the frame animation, then the runner
        /// (graph walk + motion stages). ElapsedTicks is LifeTime - timeLeft, still this tick's value: Projectile.Update
        /// only does timeLeft-- after the move, the tile collision and the NPC hits.
        /// </summary>
        public override void AI()
        {
            if (!_launched)
            {
                _launched = true;
                _facade.Launch();
            }

            _facade.AdvanceAnimation();
            // Automated stats this projectile owns (splash radius, damage, knockback), at its age, before the graph walk.
            _facade.ApplyAutomatedStats();
            _runner.AI();
        }

        /// <summary>
        /// The tile collision changed the velocity (Projectile.HandleMovement: oldVelocity is the velocity after AI,
        /// Projectile.velocity is already cut). Runs the impact links; true = Terraria's default for this aiStyle: move
        /// and Kill() (OnKill runs), as the generated OnTileCollide returns.
        /// </summary>
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            _facade.ImpactOldVelocity = oldVelocity;
            return _runner.OnTileCollide();
        }

        /// <summary>
        /// Hit an NPC (Projectile.Damage, after the move, before timeLeft--; with pierce once per NPC hit). Owner's machine
        /// only (tModLoader's doc): first the splash area hurts the other enemies around (Targets.SplashDamage, from the
        /// hit's SourceDamage; the generated OnHitNPC starts with SplashAround), then the actions see the hit
        /// (World.HitEnemy = target.whoAmI, HitDamage = damageDone) while they run, and when one of them changes the motion
        /// the projectile is synced (netUpdate), as the generated OnHitNPC ends (MotionPipeline.ChangesMotionOn).
        /// </summary>
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            ProjectileDefinition definition = WorkshopProject.Current.Projectile;
            // Outside the runner: an automated splash percent reads this projectile's age (as the generated call does).
            using (AutomationClock.At(_facade.ElapsedTicks, _facade.LifetimeTicks))
            {
                SplashDamage.Strike(_facade, definition.SplashStyle, definition.SplashPercent, target.whoAmI, hit.SourceDamage);
            }

            _facade.BeginHit(target.whoAmI, damageDone, hit.SourceDamage);
            try
            {
                _runner.OnHitNPC();
            }
            finally
            {
                _facade.EndHit();
            }

            if (MotionPipeline.ChangesMotionOn(WorkshopProject.Current.Projectile.Behavior, GraphEventType.HitNPC))
            {
                Projectile.netUpdate = true;
            }
        }

        /// <summary>
        /// Died (Projectile.Kill, once: it returns early when the projectile isn't active). Kill sets timeLeft to 0
        /// before calling this, so the facade takes the age from <paramref name="timeLeft"/>. Runs on every machine.
        /// </summary>
        public override void OnKill(int timeLeft)
        {
            _facade.MarkKilled(timeLeft);
            _runner.OnKill();
        }

        /// <summary>
        /// Multiplayer: the owner's Synced state slots (the cursor aim, the enemy a Stick to enemy is in...) in the generated
        /// SendExtraAI's order (BehaviorStateOwners.SyncedSlots), each as BinaryWriter writes it there: int, float, bool, a
        /// Vector2 as X then Y. tModLoader calls it for every SyncProjectile message (on creation and after netUpdate).
        /// </summary>
        public override void SendExtraAI(BinaryWriter writer)
        {
            foreach ((IStateOwner owner, StateSlot slot) in BehaviorStateOwners.SyncedSlots(WorkshopProject.Current.Projectile.Behavior))
            {
                object value = _facade.State.GetBoxed(owner, slot);
                switch (value)
                {
                    case int number: writer.Write(number); break;
                    case float number: writer.Write(number); break;
                    case bool flag: writer.Write(flag); break;
                    case Vector2 vector: writer.Write(vector.X); writer.Write(vector.Y); break;
                }
            }
        }

        /// <summary>
        /// Reads what <see cref="SendExtraAI"/> wrote, in the same order (ProjectileLoader logs a read underflow when the two
        /// don't match: both machines must run the same graph, true while the project isn't synced in multiplayer).
        /// Written straight into the state, without netUpdate (this machine isn't the owner).
        /// </summary>
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            foreach ((IStateOwner owner, StateSlot slot) in BehaviorStateOwners.SyncedSlots(WorkshopProject.Current.Projectile.Behavior))
            {
                object value = slot.ValueType == typeof(int) ? reader.ReadInt32()
                    : slot.ValueType == typeof(float) ? reader.ReadSingle()
                    : slot.ValueType == typeof(bool) ? reader.ReadBoolean()
                    : new Vector2(reader.ReadSingle(), reader.ReadSingle());
                _facade.State.SetBoxed(owner, slot, value);
            }
        }

        /// <summary>
        /// The user's sprite (current frame, around its center of mass); false = skip Terraria's drawing of the placeholder.
        /// With the "Show hitboxes" debug view, the collision box over it.
        /// </summary>
        public override bool PreDraw(ref Color lightColor)
        {
            if (WorkshopProject.Current.Stage.ShowDamageArea)
            {
                _facade.DrawDamageArea();
            }
            bool drawn = _facade.TryDraw(lightColor);
            if (WorkshopProject.Current.Stage.ShowHitboxes)
            {
                _facade.DrawHitbox();
            }
            return !drawn;
        }
    }
}
