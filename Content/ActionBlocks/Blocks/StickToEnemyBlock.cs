using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Terraria;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Sticks in the enemy it hits and rides along (the javelin, ExampleJavelinProjectile): in On hit NPC it stores the
    /// enemy and where it sits on it (sunk <see cref="Depth"/> pixels along its flight), stops dealing damage
    /// (<see cref="IBehaviorProjectile.StopDealingDamage"/>: the hit that sticks is its last) and starts the motion
    /// pipeline's enemy hold (<see cref="MotionPipeline.EnemyHold"/>): every tick it is moved onto the enemy, with no gravity,
    /// drag or steering, until <see cref="StickSeconds"/> are up or the enemy is gone, and then it disappears.
    /// <para>Multiplayer: OnHitNPC runs on the owner only, so the enemy, the offset and the duration are Synced slots (sent
    /// through SendExtraAI with netUpdate, like ExampleJavelin's ai[] + netUpdate); every machine then counts the time from
    /// its own first stuck tick. Nothing to show in the menu previewer (no NPCs).</para>
    /// </summary>
    internal class StickToEnemyBlock : InstantActionBlock
    {
        private static readonly FloatParameter StickSecondsParameter =
            new("StickSeconds", "Stays stuck (seconds)", defaultValue: 5f, min: 0.5f, max: 30f) { StoredDecimals = 1, DisplayDecimals = 1 };

        /// <summary>How far it sinks in along its flight direction when it sticks (pixels, once).</summary>
        private static readonly FloatParameter DepthParameter =
            new("Depth", "Sinks in (pixels)", defaultValue: 0f, min: 0f, max: 16f) { StoredDecimals = 0, DisplayDecimals = 0 };

        private static readonly Parameter[] Declared = { StickSecondsParameter, DepthParameter };

        private static readonly GraphEventType[] Events = { GraphEventType.HitNPC };

        public override string InfoTag => "Sticks in the enemy it hits and rides along, then disappears. Test it in the arena (\"Dummies can be pushed\" makes the dummy carry it).";

        public override string BlockName => "Stick To Enemy Block";

        public override BlockGroup Group => BlockGroup.Collision;

        /// <summary>Only On hit NPC: it needs the enemy just hit.</summary>
        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        /// <summary>Starts the motion pipeline's enemy hold: the generator then writes the enemy hold's fields and checks.</summary>
        public override bool StartsEnemyHold => true;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public float StickSeconds
        {
            get => Settings.Get(StickSecondsParameter);
            set => Settings.Set(StickSecondsParameter, value);
        }

        public float Depth
        {
            get => Settings.Get(DepthParameter);
            set => Settings.Set(DepthParameter, value);
        }

        /// <summary>How long it stays stuck, in ticks (the Synced duration; each machine counts it from its first stuck tick).</summary>
        public int StickTicks => TickRule.WaitTicks(StickSeconds);

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            // Already stuck: a second enemy hit on the same tick (two touching hitboxes) must not re-stick it or overwrite
            // the held damage with the zeroed one (the splash then did 1).
            if (projectile.GetState(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot) != 0)
                return;

            int enemy = projectile.World.HitEnemy;
            if (enemy < 0 || !projectile.World.TryGetEnemyCenter(enemy, out Vector2 enemyCenter))
                return;

            Vector2 offset = projectile.Center - enemyCenter + projectile.Velocity.SafeNormalize(Vector2.Zero) * Depth;
            projectile.SetState(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot, enemy + 1);
            projectile.SetState(MotionPipeline.EnemyHold, MotionPipeline.HoldOffsetSlot, offset);
            projectile.SetState(MotionPipeline.EnemyHold, MotionPipeline.HoldDurationSlot, StickTicks);
            projectile.SetState(MotionPipeline.EnemyHold, MotionPipeline.EnemyHoldUntilTickSlot, TickRule.NotScheduled);
            // Remembered before it is zeroed: a Splash Burst while stuck keeps its strength (MotionPipeline.StrikeDamage).
            projectile.SetState(MotionPipeline.EnemyHold, MotionPipeline.HeldDamageSlot, projectile.Damage);
            projectile.StopDealingDamage();
        }

        protected override string ActionStatements()
        {
            const string Indent3 = "\t\t\t";
            StringBuilder builder = new StringBuilder();
            builder.Append(StateAssignment(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot, $"{GeneratedCodeConstants.OnHitNPCTargetParameter}.whoAmI + 1"));
            builder.Append(StateAssignment(MotionPipeline.EnemyHold, MotionPipeline.HoldOffsetSlot,
                $"{GeneratedCodeConstants.ProjectileCenter} - {GeneratedCodeConstants.OnHitNPCTargetParameter}.Center + {WeaponCompiler.ProjectileVelocityVariable}.SafeNormalize(Vector2.Zero) * {Code(DepthParameter)}"));
            builder.Append(StateAssignment(MotionPipeline.EnemyHold, MotionPipeline.HoldDurationSlot, Code(StickSecondsParameter, StickTicks.ToString(CultureInfo.InvariantCulture), GeneratedParameterValue.WaitTicks)));
            builder.Append(StateAssignment(MotionPipeline.EnemyHold, MotionPipeline.EnemyHoldUntilTickSlot, TickRule.NotScheduled.ToString(CultureInfo.InvariantCulture)));
            builder.Append(StateAssignment(MotionPipeline.EnemyHold, MotionPipeline.HeldDamageSlot, GeneratedCodeConstants.ProjectileDamage));
            builder.Append($"{Indent3}// Its last hit: no more damage, and running out of pierce or touching a tile can't kill it\n");
            builder.Append($"{Indent3}{GeneratedCodeConstants.ProjectileDamage} = 0;\n");
            builder.Append($"{Indent3}{GeneratedCodeConstants.ProjectilePenetrate} = -1;\n");
            builder.Append($"{Indent3}{GeneratedCodeConstants.ProjectileTileCollide} = false;\n");

            // Only when not stuck yet: a second enemy touched on the same tick must not re-stick it or overwrite the held damage.
            string stuckEnemy = StateField(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot);
            return $"{Indent3}// {BlockName}: stuck in the enemy hit (sent to the other machines); the enemy hold in AI() carries it\n"
                + $"{Indent3}if ({stuckEnemy} == 0) // not stuck in an enemy yet\n"
                + $"{Indent3}{{\n"
                + GeneratedCodeFormat.Indent(builder.ToString())
                + $"{Indent3}}}\n";
        }
    }
}
