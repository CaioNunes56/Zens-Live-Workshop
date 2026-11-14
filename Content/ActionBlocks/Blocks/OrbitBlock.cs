using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Text;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Circles around the owner (or around the spot where the window started) for a while. Every tick of its window an
    /// angle advances by <see cref="TurnsPerSecond"/>, the wanted point is the centre plus <see cref="Radius"/> in that
    /// direction, and the velocity is the step to that point, cut to <see cref="CatchUpSpeed"/>: a projectile far from
    /// the circle flies onto it at that speed, then follows it exactly. Velocity, not a teleport, so Terraria's tile
    /// collision still applies and On impact still fires. After the window it leaves on its last velocity.
    /// <para>
    /// Stage <see cref="MotionStage.Override"/> (an exact circle: no gravity or drag on its ticks; a Freeze placed later on
    /// the timeline still has the last word). The first block with its own per-projectile state: the angle, whether the
    /// window started, and (Where it started) the anchor point; all Local, computed in AI from positions every machine
    /// has. <see cref="ExecuteBehavior"/> (previewer and in-world interpreter) and <see cref="ToString"/> (generated
    /// code) run the same statements in the same float order; the per-tick angle step is one float (<see cref="Step"/>)
    /// written into the generated code as a literal.
    /// </para>
    /// </summary>
    internal class OrbitBlock : TimedActionBlock
    {
        /// <summary>
        /// What the projectile circles around. The member names are the stored values (never rename one) and match the
        /// target kinds of <see cref="TargetKind"/> (Owner, Cursor).
        /// </summary>
        public enum OrbitCenter
        {
            /// <summary>The owner's centre (<c>Main.player[Projectile.owner].Center</c>), followed while it moves.</summary>
            Owner,
            /// <summary>Where the projectile was on the window's first tick: it spirals out to the radius from there.</summary>
            StartPoint,
            /// <summary>
            /// The owner's cursor (<see cref="TargetSelector"/>: the owner's mouse, kept in Synced aim slots); the owner's
            /// centre on a machine that hasn't received an aim yet.
            /// </summary>
            Cursor,
        }

        private const float DefaultStartTime = 0.5f;
        private const float DefaultDuration = 3f;
        private const float CenterOptionWidth = 150f;

        // Center first: settings declared after it may refer to it in VisibleWhen rules (static fields initialize in order).
        private static readonly OptionParameter<OrbitCenter> CenterParameter =
            new("Center", "Circles around", OrbitCenter.Owner, "Owner", "Where it started", "Cursor")
            {
                OptionWidth = CenterOptionWidth,
                OptionDescriptions = new[]
                {
                    "Circles around you, following you while you move.",
                    "Spirals out from where it was when the orbit began, and circles that spot.",
                    "Circles around your cursor, following it.",
                },
            };

        private static readonly FloatParameter RadiusParameter =
            new("Radius", "Radius (pixels)", defaultValue: 80f, min: 16f, max: 400f) { StoredDecimals = 0, DisplayDecimals = 0 };

        private static readonly FloatParameter TurnsPerSecondParameter =
            new("TurnsPerSecond", "Turns per second", defaultValue: 1f, min: 0.1f, max: 5f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly BoolParameter ClockwiseParameter = new("Clockwise", "Clockwise", defaultValue: true);

        /// <summary>The most the projectile moves per tick to get onto the circle (pixels per tick).</summary>
        private static readonly FloatParameter CatchUpSpeedParameter =
            new("CatchUpSpeed", "Catch-up speed", defaultValue: 12f, min: 1f, max: 40f) { StoredDecimals = 0, DisplayDecimals = 0 };

        private static readonly Parameter[] Declared =
        {
            CenterParameter, RadiusParameter, TurnsPerSecondParameter, ClockwiseParameter, CatchUpSpeedParameter,
        };

        /// <summary>The angle from the centre to the wanted point, radians, Y down (clockwise on screen), kept in [-pi, pi].</summary>
        public static readonly StateSlot<float> AngleSlot = new("Angle");

        /// <summary>False until the window's first tick has set the angle (and the anchor).</summary>
        public static readonly StateSlot<bool> StartedSlot = new("Started");

        /// <summary>Where it started mode only: the projectile's centre on the window's first tick.</summary>
        public static readonly StateSlot<Vector2> AnchorSlot = new("Anchor");

        private static readonly StateSlot[] OwnerSlots = { AngleSlot, StartedSlot };
        private static readonly StateSlot[] StartPointSlots = { AngleSlot, StartedSlot, AnchorSlot };
        private static readonly StateSlot[] CursorModeSlots = { AngleSlot, StartedSlot, TargetSelector.HasAimSlot, TargetSelector.AimSlot };

        /// <summary>Generated local holding the circle's centre in Cursor mode (computed once per tick, like the runner's).</summary>
        private const string CursorCenterVariable = "orbitCursor";

        public override string InfoTag => "Circles around you (or around the spot where it was) for a while.";

        public override string BlockName => "Orbit Block";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>Sets the velocity outright every tick of its window: an override (ReplacesDefaultForces is true by default for overrides).</summary>
        public override MotionStage MotionStage => MotionStage.Override;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        /// <summary>The anchor slot only exists in Where it started mode, the cursor's aim slots in Cursor mode (slots may depend on settings, like RepeatNode's).</summary>
        public override IReadOnlyList<StateSlot> StateSlots => Center switch
        {
            OrbitCenter.StartPoint => StartPointSlots,
            OrbitCenter.Cursor => CursorModeSlots,
            _ => OwnerSlots,
        };

        public OrbitCenter Center
        {
            get => Settings.Get(CenterParameter);
            set => Settings.Set(CenterParameter, value);
        }

        public float Radius
        {
            get => Settings.Get(RadiusParameter);
            set => Settings.Set(RadiusParameter, value);
        }

        public float TurnsPerSecond
        {
            get => Settings.Get(TurnsPerSecondParameter);
            set => Settings.Set(TurnsPerSecondParameter, value);
        }

        public bool Clockwise
        {
            get => Settings.Get(ClockwiseParameter);
            set => Settings.Set(ClockwiseParameter, value);
        }

        public float CatchUpSpeed
        {
            get => Settings.Get(CatchUpSpeedParameter);
            set => Settings.Set(CatchUpSpeedParameter, value);
        }

        /// <summary>
        /// The angle added every tick (radians; positive = clockwise on screen, since Y is down). One float, computed
        /// here and written into the generated code as a literal, so both sides add exactly the same number.
        /// </summary>
        public float Step => AngleStep(Clockwise, TurnsPerSecond);

        /// <summary>
        /// The angle added per tick for a turn rate (radians; positive = clockwise on screen, Y down). Shared with
        /// FollowCursorBlock's "Circle around", so both turn by exactly the same float.
        /// </summary>
        public static float AngleStep(bool clockwise, float turnsPerSecond) =>
            (clockwise ? 1f : -1f) * turnsPerSecond * MathHelper.TwoPi / TickRule.TicksPerSecond;

        /// <summary>
        /// "+ step" as generated code: a negative step is written "- x" (a - b is exactly a + (-b) in IEEE floats), so the
        /// generated sum is the same float as the runner's <c>angle + step</c>.
        /// </summary>
        /// <summary>
        /// The generated twin of <see cref="AngleStep"/> with an automated turn rate (same float operations, in brackets):
        /// <c>(1f * turns * 6.2831855f / 60)</c>, -1f counter-clockwise.
        /// </summary>
        public static string AngleStepExpression(bool clockwise, string turnsPerSecond) =>
            $"({GeneratedCodeFormat.Float(clockwise ? 1f : -1f)} * {turnsPerSecond} * {GeneratedCodeFormat.Float(MathHelper.TwoPi)} / {TickRule.TicksPerSecond.ToString(System.Globalization.CultureInfo.InvariantCulture)})";

        public static string AngleStepTerm(float step) =>
            step < 0f ? $"- {GeneratedCodeFormat.Float(-step)}" : $"+ {GeneratedCodeFormat.Float(step)}";

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
            Duration = DefaultDuration;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            // Cursor mode: the centre is resolved once per tick, first (the generated orbitCursor local).
            Vector2 cursorCenter = Vector2.Zero;
            if (Center == OrbitCenter.Cursor)
            {
                cursorCenter = TargetSelector.TryResolve(projectile, this, TargetKind.Cursor, 0f, false, out Vector2 aim) ? aim : projectile.OwnerCenter;
            }

            if (!projectile.GetState(this, StartedSlot))
            {
                projectile.SetState(this, StartedSlot, true);
                if (Center == OrbitCenter.StartPoint)
                {
                    projectile.SetState(this, AnchorSlot, projectile.Center);
                }
                projectile.SetState(this, AngleSlot, StartAngle(projectile, cursorCenter));
            }

            float angle = MathHelper.WrapAngle(projectile.GetState(this, AngleSlot) + Step);
            projectile.SetState(this, AngleSlot, angle);

            Vector2 orbitTarget = CenterPoint(projectile, cursorCenter) + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Radius;
            Vector2 toOrbit = orbitTarget - projectile.Center;
            float orbitDistance = toOrbit.Length();
            if (orbitDistance > CatchUpSpeed)
            {
                toOrbit *= CatchUpSpeed / orbitDistance;
            }
            projectile.Velocity = toOrbit;
        }

        /// <summary>
        /// The angle on the window's first tick: from the centre to the projectile, so it joins the circle at the nearest
        /// point. Where it started: the projectile IS the centre (no direction), so it starts along its flight direction.
        /// </summary>
        private float StartAngle(IBehaviorProjectile projectile, Vector2 cursorCenter)
        {
            if (Center == OrbitCenter.StartPoint)
                return MathF.Atan2(projectile.Velocity.Y, projectile.Velocity.X);

            Vector2 fromCenter = projectile.Center - CenterPoint(projectile, cursorCenter);
            return MathF.Atan2(fromCenter.Y, fromCenter.X);
        }

        /// <summary>The circle's centre this tick (the generated twin is <see cref="CenterExpression"/>).</summary>
        private Vector2 CenterPoint(IBehaviorProjectile projectile, Vector2 cursorCenter)
        {
            switch (Center)
            {
                case OrbitCenter.Cursor:
                    return cursorCenter;
                case OrbitCenter.StartPoint:
                    return projectile.GetState(this, AnchorSlot);
                case OrbitCenter.Owner:
                default:
                    return projectile.OwnerCenter;
            }
        }

        /// <summary>The generated expression of <see cref="CenterPoint"/>.</summary>
        private string CenterExpression()
        {
            switch (Center)
            {
                case OrbitCenter.Cursor:
                    return CursorCenterVariable;
                case OrbitCenter.StartPoint:
                    return StateField(AnchorSlot);
                case OrbitCenter.Owner:
                default:
                    return GeneratedCodeConstants.ProjectileOwnerCenter;
            }
        }

        public override string ToString()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            string center = GeneratedCodeConstants.ProjectileCenter;
            string angle = StateField(AngleSlot);
            const string Indent4 = "\t\t\t\t";

            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineWindowGuard);
            builder.Append("\t\t\t{\n");
            builder.Append($"{Indent4}// {BlockName}: circle around {CenterDescription()}\n");
            if (Center == OrbitCenter.Cursor)
            {
                // Resolved once per tick, first, like ExecuteBehavior's cursorCenter.
                builder.Append(GeneratedCodeFormat.Indent(TargetSelector.Statements(this, TargetKind.Cursor, 0f, false)));
                builder.Append($"{Indent4}Vector2 {CursorCenterVariable} = {TargetSelector.HasTargetVariable} ? {TargetSelector.TargetPointVariable} : {GeneratedCodeConstants.ProjectileOwnerCenter};\n");
            }

            // First tick of the window: start the circle (the same statements as ExecuteBehavior, in the same order).
            builder.Append($"{Indent4}if (!{StateField(StartedSlot)})\n");
            builder.Append($"{Indent4}{{\n");
            builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(StateAssignment(StartedSlot, "true"))));
            if (Center == OrbitCenter.StartPoint)
            {
                builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(StateAssignment(AnchorSlot, center))));
                builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(StateAssignment(AngleSlot, $"MathF.Atan2({velocity}.Y, {velocity}.X)"))));
            }
            else
            {
                builder.Append($"{Indent4}\tVector2 fromOrbitCenter = {center} - {CenterExpression()};\n");
                builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(StateAssignment(AngleSlot, "MathF.Atan2(fromOrbitCenter.Y, fromOrbitCenter.X)"))));
            }
            builder.Append($"{Indent4}}}\n");

            // a - b is exactly a + (-b) in IEEE floats, so "- 0.1f" adds the same number as the previewer's "+ Step".
            string stepTerm = Code(TurnsPerSecondParameter, AngleStepTerm(Step), turns => $"+ {AngleStepExpression(Clockwise, turns)}");
            builder.Append(GeneratedCodeFormat.Indent(StateAssignment(AngleSlot, $"MathHelper.WrapAngle({angle} {stepTerm})")));
            builder.Append($"{Indent4}Vector2 orbitTarget = {CenterExpression()} + new Vector2(MathF.Cos({angle}), MathF.Sin({angle})) * {Code(RadiusParameter)};\n");
            builder.Append($"{Indent4}Vector2 toOrbit = orbitTarget - {center};\n");
            builder.Append($"{Indent4}float orbitDistance = toOrbit.Length();\n");
            string catchUpSpeed = Code(CatchUpSpeedParameter);
            builder.Append($"{Indent4}if (orbitDistance > {catchUpSpeed})\n");
            builder.Append($"{Indent4}{{\n");
            builder.Append($"{Indent4}\ttoOrbit *= {catchUpSpeed} / orbitDistance;\n");
            builder.Append($"{Indent4}}}\n");
            builder.Append($"{Indent4}{velocity} = toOrbit;\n");
            builder.Append("\t\t\t}\n");
            return builder.ToString();
        }

        private string CenterDescription() => Center switch
        {
            OrbitCenter.StartPoint => "where it started",
            OrbitCenter.Cursor => "the owner's cursor",
            _ => "the owner",
        };
    }
}
