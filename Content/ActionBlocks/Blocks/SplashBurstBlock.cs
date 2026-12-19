using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Damages every enemy in the projectile's splash area once (Plans/BlackHole.md step 2): the shared splash rule
    /// (<see cref="SplashDamage"/>) with the projectile's own radius (Stats > Projectile > Splash radius, read in flight),
    /// the Stats panel's splash style and percent, and the projectile's damage as the base (there is no hit to take it
    /// from). On impact = a ground-hit explosion. On hit NPC it leaves out the enemy just hit (as the automatic splash does;
    /// that enemy already took the hit). A radius of 0 = nothing. Owner's machine only (SimpleStrikeNPC sends the strikes).
    /// No settings of its own.
    /// </summary>
    internal class SplashBurstBlock : InstantActionBlock
    {
        private const float DefaultStartTime = 0.5f;

        private static readonly GraphEventType[] Events =
        {
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.HitNPC,
            GraphEventType.Death,
        };

        public override string InfoTag => "Damages every enemy in the splash area once. Uses the Splash radius and Splash damage from Stats > Projectile (radius 0 = nothing).";

        public override string BlockName => "Splash Burst Block";

        public override BlockGroup Group => BlockGroup.Combat;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        /// <summary>The generated SplashAround method (with the Stats panel's style and percent).</summary>
        public override IEnumerable<GeneratedHelper> RequiredHelpers => SplashHelpers();

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile) => Burst(projectile);

        /// <summary>
        /// One splash with the projectile's damage, the Stats panel's style and percent; the enemy being hit (On hit NPC) is
        /// left out (World.HitEnemy is -1 elsewhere). Stuck in an enemy (Stick to enemy zeroed the damage), it uses the
        /// damage it had when it stuck (<see cref="MotionPipeline.StrikeDamage"/>).
        /// </summary>
        internal static void Burst(IBehaviorProjectile projectile)
        {
            ProjectileDefinition definition = WorkshopProject.Current.Projectile;
            SplashDamage.Strike(projectile, definition.SplashStyle, definition.SplashPercent, projectile.World.HitEnemy, MotionPipeline.StrikeDamage(projectile));
        }

        /// <summary>The generated twin of <see cref="Burst"/> (3-tab indent): in OnHitNPC the hit target is left out.</summary>
        private string BurstStatement(GraphEventType eventType)
        {
            string hitTarget = eventType == GraphEventType.HitNPC ? GeneratedCodeConstants.OnHitNPCTargetParameter : "null";
            return $"\t\t\t{SplashDamage.HelperMethod}({SplashDamage.CallArguments(hitTarget, StrikeDamageCode())}); // splash with the projectile's damage\n";
        }

        /// <summary>
        /// <see cref="MotionPipeline.StrikeDamage"/> in generated code. Only with an enemy hold in the file (its fields exist
        /// only when a connected block starts one: Stick to enemy) does it read the held damage, so a weapon without Stick
        /// to enemy exports the same code as before.
        /// </summary>
        private string StrikeDamageCode()
        {
            string damage = GeneratedCodeConstants.ProjectileDamage;
            return GeneratedState != null && GeneratedState.TryGetName(MotionPipeline.EnemyHold, MotionPipeline.HeldDamageSlot, out string heldDamage)
                ? $"({damage} > 0 ? {damage} : {heldDamage})"
                : damage;
        }

        /// <summary>The SplashAround helper with the Stats panel's style and percent (read when generating).</summary>
        internal static IEnumerable<GeneratedHelper> SplashHelpers()
        {
            ProjectileDefinition definition = WorkshopProject.Current.Projectile;
            return new[] { SplashDamage.Helper(definition.SplashStyle, definition.SplashPercent) };
        }

        protected override string ActionStatements() => ActionStatements(GraphEventType.Spawn);

        protected override string ActionStatements(GraphEventType eventType) => BurstStatement(eventType);
    }
}
