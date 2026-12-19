using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Terraria;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Shakes the screen of players near the projectile: vanilla's PunchCameraModifier (ExampleMod MinionBossBody's call),
    /// pushed in a random direction, vibrating <see cref="VibrationsPerSecond"/> times a second, fading out over
    /// <see cref="DurationSeconds"/> and with the viewer's distance (nothing beyond <see cref="Range"/>). The direction is
    /// random on every side (Main.rand), as in ExampleMod; the projectile itself is never touched (stage None).
    /// <para>Menu previewer: the previewer's drawing shakes (Previewer.PreviewEffects, the same formula, seen from the player).
    /// Arena: the world view shakes through StageCamera's own modifier stack (the arena camera would otherwise swallow it),
    /// the UI stays still. Generated: <c>Main.instance.CameraModifiers.Add(new PunchCameraModifier(...))</c> inside
    /// <c>if (!Main.dedServ)</c> (a dedicated server has no camera).</para>
    /// <para>Multiplayer: each machine adds its own modifier, the falloff uses its own view; nothing to sync. From On hit NPC
    /// only the owner's screen shakes (OnHitNPC runs on the owner only).</para>
    /// </summary>
    internal class ScreenShakeBlock : InstantActionBlock
    {
        private const float DefaultStartTime = 0.5f;

        private static readonly FloatParameter StrengthParameter =
            new("Strength", "Strength (pixels)", defaultValue: 8f, min: 1f, max: 30f) { StoredDecimals = 0, DisplayDecimals = 0 };

        /// <summary>How long it lasts; becomes frames through TickRule.WaitTicks (at least 1).</summary>
        private static readonly FloatParameter DurationSecondsParameter =
            new("DurationSeconds", "Duration (seconds)", defaultValue: 0.3f, min: 0.1f, max: 2f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly FloatParameter VibrationsPerSecondParameter =
            new("VibrationsPerSecond", "Shakes per second", defaultValue: 6f, min: 1f, max: 20f) { StoredDecimals = 0, DisplayDecimals = 0 };

        /// <summary>Viewers farther than this from the projectile feel nothing (the shake fades linearly up to it).</summary>
        private static readonly FloatParameter RangeParameter =
            new("Range", "Felt within (pixels)", defaultValue: 1000f, min: 200f, max: 3000f) { StoredDecimals = 0, DisplayDecimals = 0 };

        private static readonly Parameter[] Declared = { StrengthParameter, DurationSecondsParameter, VibrationsPerSecondParameter, RangeParameter };

        private static readonly GraphEventType[] Events =
        {
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.HitNPC,
            GraphEventType.Death,
        };

        private static readonly string[] Usings = { GeneratedCodeConstants.CameraModifiersNamespace };

        public override string InfoTag => "Shakes the screen of players near the projectile.";

        public override string BlockName => "Screen Shake Block";

        public override BlockGroup Group => BlockGroup.Effects;

        /// <summary>Makes sense on every event (a rumble at a time, on impact, on hit, on death).</summary>
        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        public override IEnumerable<string> RequiredUsings => Usings;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public float Strength
        {
            get => Settings.Get(StrengthParameter);
            set => Settings.Set(StrengthParameter, value);
        }

        public float DurationSeconds
        {
            get => Settings.Get(DurationSecondsParameter);
            set => Settings.Set(DurationSecondsParameter, value);
        }

        public float VibrationsPerSecond
        {
            get => Settings.Get(VibrationsPerSecondParameter);
            set => Settings.Set(VibrationsPerSecondParameter, value);
        }

        public float Range
        {
            get => Settings.Get(RangeParameter);
            set => Settings.Set(RangeParameter, value);
        }

        /// <summary>The shake's length in frames (PunchCameraModifier's frames argument), the same number on every side.</summary>
        public int Frames => TickRule.WaitTicks(DurationSeconds);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            Vector2 direction = (Main.rand.NextFloat() * MathHelper.TwoPi).ToRotationVector2();
            projectile.World.ShakeScreen(projectile.Center, direction, Strength, VibrationsPerSecond, Frames, Range);
        }

        protected override string ActionStatements()
        {
            const string Indent3 = "\t\t\t";
            const string Indent4 = "\t\t\t\t";
            StringBuilder builder = new StringBuilder();
            builder.Append($"{Indent3}// {BlockName} (no camera on a dedicated server)\n");
            builder.Append($"{Indent3}if (!{GeneratedCodeConstants.MainDedicatedServer})\n");
            builder.Append($"{Indent3}{{\n");
            builder.Append($"{Indent4}{GeneratedCodeConstants.MainCameraModifiersAdd}(new {GeneratedCodeConstants.PunchCameraModifierClass}(" +
                $"{GeneratedCodeConstants.ProjectileCenter}, (Main.rand.NextFloat() * MathHelper.TwoPi).ToRotationVector2(), " +
                $"{Code(StrengthParameter)}, {Code(VibrationsPerSecondParameter)}, " +
                $"{Code(DurationSecondsParameter, Frames.ToString(CultureInfo.InvariantCulture), GeneratedParameterValue.WaitTicks)}, {Code(RangeParameter)}, {GeneratedCodeConstants.ModTypeFullName}));\n");
            builder.Append($"{Indent3}}}\n");
            return builder.ToString();
        }
    }
}
