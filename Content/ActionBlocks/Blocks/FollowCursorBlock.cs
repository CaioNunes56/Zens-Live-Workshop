using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Terraria;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Flies to the owner's cursor and rests on it, like vanilla's Magic Missile (Projectile.AI_009_MagicMissiles): every
    /// tick of its window the wanted velocity points straight at the cursor, at most <see cref="MaxSpeed"/>, and the
    /// velocity moves towards it by at most <see cref="FollowSpeed"/> per tick (an acceleration). It brakes on arrival:
    /// the wanted speed is also at most the speed it can still stop from within the distance when it slows down by the
    /// follow speed every tick (<see cref="StoppingSpeed"/>: s + (s - a) + (s - 2a) + ... = distance, so
    /// <c>s = sqrt(a * a / 4 + 2 * a * d) - a / 2</c>; the continuous <c>sqrt(2ad)</c> overshot by about half a tick of
    /// speed) and at most the distance (it never passes the cursor in one tick), so it lands on the cursor and rests there,
    /// without orbiting, at any follow speed. At the slider's top (<see cref="InstantFollowSpeed"/>) the velocity IS the wanted
    /// one (vanilla's Lerp(velocity, desired, 1)).
    /// <para>Stage Override, no gravity or drag while it runs. When it ends (the window is over, the tick after its last
    /// one, <see cref="TimedActionBlock.HasWindowEnd"/>; or the use button released, with "Only while holding the
    /// button") it restores the speed it had on its first tick, in its current direction, or keeps its velocity. The cursor
    /// and the button are the owner's, kept in Synced slots (<see cref="TargetSelector"/>).</para>
    /// </summary>
    internal class FollowCursorBlock : TimedActionBlock
    {
        /// <summary>What it chases. Member names are the stored values: never rename one.</summary>
        public enum FollowMode
        {
            /// <summary>The cursor itself: it flies there and rests on it.</summary>
            Follow,
            /// <summary>A point turning around the cursor at <see cref="Radius"/>: it flies around the cursor.</summary>
            CircleAround,
        }

        /// <summary>What happens to the velocity when it stops following. Member names are the stored values: never rename one.</summary>
        public enum EndBehavior
        {
            RestoresSpeed,
            KeepsVelocity,
        }

        /// <summary>What releasing the use button does ("Only while holding the button"). Stored by name.</summary>
        public enum ReleaseBehavior
        {
            StopsForGood,
            FollowsAgain,
        }

        private const float DefaultStartTime = 0f;
        private const float DefaultDuration = 3f;
        /// <summary>Vanilla Magic Missile's speed cap (pixels per tick).</summary>
        private const float DefaultMaxSpeed = 32f;
        private const float MaxSpeedLimit = 64f;
        /// <summary>The follow speed's default (pixels per tick, each tick): from rest to 32 px/tick in 8 ticks.</summary>
        private const float DefaultFollowSpeed = 4f;
        private const float MinFollowSpeed = 0.5f;
        /// <summary>The follow speed slider's top: the velocity is set to the wanted one at once (vanilla's feel).</summary>
        public const float InstantFollowSpeed = 20f;
        /// <summary>The cursor is re-sent whenever it moves (it must rest exactly on it), like vanilla's ai[0]/ai[1].</summary>
        private const float AimSyncDistance = 0f;
        private const float OptionWidth = 190f;
        private const float ModeOptionWidth = 150f;

        // Mode first: the circle's settings are only visible in Circle around (static fields initialize in order).
        private static readonly OptionParameter<FollowMode> ModeParameter =
            new("Mode", "Mode", FollowMode.Follow, "Follow", "Circle around")
            {
                OptionWidth = ModeOptionWidth,
                OptionDescriptions = new[]
                {
                    "Flies to your cursor and rests on it.",
                    "Flies around your cursor, at the radius, following it while you move it.",
                },
            };

        /// <summary>Circle around: the circle's radius around the cursor (pixels). Orbit's range.</summary>
        private static readonly FloatParameter RadiusParameter =
            new("Radius", "Radius (pixels)", defaultValue: 80f, min: 16f, max: 400f)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
                VisibleWhen = ModeParameter.IsAnyOf(FollowMode.CircleAround),
            };

        /// <summary>Circle around: how fast the chased point turns (Orbit's parameter and range).</summary>
        private static readonly FloatParameter TurnsPerSecondParameter =
            new("TurnsPerSecond", "Turns per second", defaultValue: 1f, min: 0.1f, max: 5f)
            {
                StoredDecimals = 1,
                DisplayDecimals = 1,
                VisibleWhen = ModeParameter.IsAnyOf(FollowMode.CircleAround),
            };

        private static readonly BoolParameter ClockwiseParameter =
            new("Clockwise", "Clockwise", defaultValue: true) { VisibleWhen = ModeParameter.IsAnyOf(FollowMode.CircleAround) };

        private static readonly FloatParameter MaxSpeedParameter =
            new("MaxSpeed", "Max speed (pixels per tick)", defaultValue: DefaultMaxSpeed, min: 1f, max: MaxSpeedLimit) { StoredDecimals = 0, DisplayDecimals = 0 };

        private static readonly FloatParameter FollowSpeedParameter =
            new("FollowSpeed", "Follow speed (px/tick each tick; 20 = instant)", defaultValue: DefaultFollowSpeed, min: MinFollowSpeed, max: InstantFollowSpeed)
            {
                StoredDecimals = 1,
                DisplayDecimals = 1,
            };

        private static readonly OptionParameter<EndBehavior> WhenEndsParameter =
            new("WhenEnds", "When it ends", EndBehavior.RestoresSpeed, "Restores its old speed", "Keeps its current velocity")
            {
                OptionWidth = OptionWidth,
                OptionDescriptions = new[]
                {
                    "Flies on in its current direction at the speed it had when it started following.",
                    "Flies on with the velocity it has at that moment (still if it rests on the cursor).",
                },
            };

        // OnlyWhileHolding before WhenReleased: its visibility rule reads it (static fields initialize in order).
        private static readonly BoolParameter OnlyWhileHoldingParameter = new("OnlyWhileHolding", "Only while holding the button", defaultValue: false);

        private static readonly OptionParameter<ReleaseBehavior> WhenReleasedParameter =
            new("WhenReleased", "When released", ReleaseBehavior.StopsForGood, "Stops for good", "Follows again when held")
            {
                OptionWidth = OptionWidth,
                VisibleWhen = values => values.Get(OnlyWhileHoldingParameter),
                OptionDescriptions = new[]
                {
                    "Like Magic Missile: once you let go it flies on and never follows again.",
                    "It follows again whenever you hold the button, while its time on the timeline lasts.",
                },
            };

        private static readonly Parameter[] Declared =
        {
            ModeParameter, RadiusParameter, TurnsPerSecondParameter, ClockwiseParameter, MaxSpeedParameter, FollowSpeedParameter, WhenEndsParameter, OnlyWhileHoldingParameter, WhenReleasedParameter,
        };

        /// <summary>False until the window's first tick stored the start velocity.</summary>
        public static readonly StateSlot<bool> StartedSlot = new("Started");
        /// <summary>The velocity on the window's first tick ("Restores its old speed").</summary>
        public static readonly StateSlot<Vector2> StartVelocitySlot = new("StartVelocity");
        /// <summary>"Only while holding": following now (so letting go ends it once).</summary>
        public static readonly StateSlot<bool> FollowingSlot = new("Following");
        /// <summary>"Stops for good": released once, never follows again.</summary>
        public static readonly StateSlot<bool> StoppedSlot = new("Stopped");
        /// <summary>Circle around: the chased point's angle around the cursor (radians, Y down). Local (see the plan, section 10).</summary>
        public static readonly StateSlot<float> CircleAngleSlot = new("CircleAngle");
        /// <summary>Circle around: false until the angle was set from the projectile's side of the cursor.</summary>
        public static readonly StateSlot<bool> CircleStartedSlot = new("CircleStarted");

        public override string InfoTag => "Flies to your cursor and rests on it, like Magic Missile (or flies around it). Speeds up by Follow speed, up to Max speed.";

        public override string BlockName => "Follow Cursor Block";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>Sets the velocity outright every tick of its window (no gravity or drag: the default for overrides).</summary>
        public override MotionStage MotionStage => MotionStage.Override;

        /// <summary>"When it ends" applies on the tick after the window (unless releasing the button already ended it).</summary>
        public override bool HasWindowEnd => true;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        /// <summary>Its own slots, the cursor's (Synced) and, while "Only while holding", the button's (Synced).</summary>
        public override IReadOnlyList<StateSlot> StateSlots
        {
            get
            {
                List<StateSlot> slots = new List<StateSlot> { StartedSlot, StartVelocitySlot };
                if (OnlyWhileHolding)
                {
                    slots.Add(FollowingSlot);
                    if (WhenReleased == ReleaseBehavior.StopsForGood)
                        slots.Add(StoppedSlot);
                    slots.Add(TargetSelector.HoldingSlot);
                }
                if (Mode == FollowMode.CircleAround)
                {
                    slots.Add(CircleStartedSlot);
                    slots.Add(CircleAngleSlot);
                }
                slots.AddRange(TargetSelector.CursorSlots);
                return slots;
            }
        }

        public FollowMode Mode
        {
            get => Settings.Get(ModeParameter);
            set => Settings.Set(ModeParameter, value);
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

        /// <summary>Circle around: the angle added per tick (OrbitBlock.AngleStep: the same float, written as a literal).</summary>
        public float CircleStep => OrbitBlock.AngleStep(Clockwise, TurnsPerSecond);

        public float MaxSpeed
        {
            get => Settings.Get(MaxSpeedParameter);
            set => Settings.Set(MaxSpeedParameter, value);
        }

        public float FollowSpeed
        {
            get => Settings.Get(FollowSpeedParameter);
            set => Settings.Set(FollowSpeedParameter, value);
        }

        public EndBehavior WhenEnds
        {
            get => Settings.Get(WhenEndsParameter);
            set => Settings.Set(WhenEndsParameter, value);
        }

        public bool OnlyWhileHolding
        {
            get => Settings.Get(OnlyWhileHoldingParameter);
            set => Settings.Set(OnlyWhileHoldingParameter, value);
        }

        public ReleaseBehavior WhenReleased
        {
            get => Settings.Get(WhenReleasedParameter);
            set => Settings.Set(WhenReleasedParameter, value);
        }

        /// <summary>At the slider's top the velocity is set to the wanted one at once.</summary>
        private bool IsInstant => FollowSpeed >= InstantFollowSpeed;

        /// <summary><c>2 * a</c> (a = the follow speed), one float written as a literal (the braking rule, <see cref="StoppingSpeed"/>).</summary>
        private float TwiceFollowSpeed => 2f * FollowSpeed;

        /// <summary><c>a * a / 4</c>, one float written as a literal.</summary>
        private float QuarterFollowSpeedSquared => FollowSpeed * FollowSpeed / 4f;

        /// <summary><c>a / 2</c>, one float written as a literal.</summary>
        private float HalfFollowSpeed => FollowSpeed / 2f;

        /// <summary>
        /// The fastest it may go at <paramref name="distance"/> and still stop on the target when it slows down by the follow
        /// speed every tick: <c>sqrt(a * a / 4 + 2 * a * d) - a / 2</c> (generated: the same expression with literals).
        /// </summary>
        private float StoppingSpeed(float distance) => MathF.Sqrt(QuarterFollowSpeedSquared + TwiceFollowSpeed * distance) - HalfFollowSpeed;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
            Duration = DefaultDuration;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            if (!projectile.GetState(this, StartedSlot))
            {
                projectile.SetState(this, StartedSlot, true);
                projectile.SetState(this, StartVelocitySlot, projectile.Velocity);
            }

            if (OnlyWhileHolding)
            {
                bool holding = TargetSelector.ResolveHolding(projectile, this);
                if (projectile.GetState(this, StoppedSlot))
                    return;
                if (!holding)
                {
                    if (projectile.GetState(this, FollowingSlot))
                    {
                        projectile.SetState(this, FollowingSlot, false);
                        ApplyEnd(projectile);
                        if (WhenReleased == ReleaseBehavior.StopsForGood)
                            projectile.SetState(this, StoppedSlot, true);
                    }
                    return;
                }
                projectile.SetState(this, FollowingSlot, true);
            }

            Follow(projectile);
        }

        /// <summary>The tick after the window: "When it ends", unless letting go of the button already ended it.</summary>
        public override void OnWindowEnd(IBehaviorProjectile projectile)
        {
            if (OnlyWhileHolding && !projectile.GetState(this, FollowingSlot))
                return;
            ApplyEnd(projectile);
        }

        /// <summary>One tick of following (generated twin: <see cref="FollowStatements"/>). No cursor known yet = velocity left alone.</summary>
        private void Follow(IBehaviorProjectile projectile)
        {
            if (!TargetSelector.TryResolve(projectile, this, TargetKind.Cursor, 0f, false, out Vector2 targetPoint, AimSyncDistance))
                return;

            // Circle around: chase the point on the circle where it is now, plus the point's own move this tick (the
            // circle's tangent, feed-forward), so it keeps up instead of braking behind the point.
            Vector2 pointMove = Vector2.Zero;
            if (Mode == FollowMode.CircleAround)
            {
                if (!projectile.GetState(this, CircleStartedSlot))
                {
                    projectile.SetState(this, CircleStartedSlot, true);
                    Vector2 fromCursor = projectile.Center - targetPoint;
                    projectile.SetState(this, CircleAngleSlot, MathF.Atan2(fromCursor.Y, fromCursor.X));
                }
                float angle = projectile.GetState(this, CircleAngleSlot);
                float nextAngle = MathHelper.WrapAngle(angle + CircleStep);
                projectile.SetState(this, CircleAngleSlot, nextAngle);
                Vector2 point = targetPoint + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Radius;
                Vector2 nextPoint = targetPoint + new Vector2(MathF.Cos(nextAngle), MathF.Sin(nextAngle)) * Radius;
                pointMove = nextPoint - point;
                targetPoint = point;
            }

            Vector2 toTarget = targetPoint - projectile.Center;
            float distance = toTarget.Length();
            float wantedSpeed = MathF.Min(MaxSpeed, distance);
            if (!IsInstant)
                wantedSpeed = MathF.Min(wantedSpeed, StoppingSpeed(distance));
            Vector2 wanted = distance > 0f ? toTarget * (wantedSpeed / distance) : Vector2.Zero;
            if (Mode == FollowMode.CircleAround)
            {
                wanted += pointMove;
                float wantedLength = wanted.Length();
                if (wantedLength > MaxSpeed)
                    wanted *= MaxSpeed / wantedLength;
            }

            if (IsInstant)
            {
                projectile.Velocity = wanted;
                return;
            }

            Vector2 change = wanted - projectile.Velocity;
            float changeLength = change.Length();
            if (changeLength > FollowSpeed)
                change *= FollowSpeed / changeLength;
            projectile.Velocity += change;
        }

        /// <summary>"When it ends" (generated twin: <see cref="EndStatements"/>).</summary>
        private void ApplyEnd(IBehaviorProjectile projectile)
        {
            if (WhenEnds != EndBehavior.RestoresSpeed)
                return;
            Vector2 start = projectile.GetState(this, StartVelocitySlot);
            projectile.Velocity = projectile.Velocity.SafeNormalize(start.SafeNormalize(Vector2.Zero)) * start.Length();
        }

        // ---------------------------------------------------------------- generated code

        public override string ToString()
        {
            const string Indent4 = "\t\t\t\t";
            const string Indent5 = "\t\t\t\t\t";
            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineWindowGuard);
            builder.Append("\t\t\t{\n");
            builder.Append($"{Indent4}// {BlockName}: {(Mode == FollowMode.CircleAround ? "around the owner's cursor at " + CommentValue(RadiusParameter, GeneratedCodeFormat.Float(Radius)) + " px" : "to the owner's cursor and rest on it")} (max {CommentValue(MaxSpeedParameter, GeneratedCodeFormat.Float(MaxSpeed))} px/tick, {(IsAutomatedInCode(FollowSpeedParameter) ? "automated follow speed" : IsInstant ? "instant" : "+" + GeneratedCodeFormat.Float(FollowSpeed) + " px/tick each tick")})\n");
            builder.Append($"{Indent4}if (!{StateField(StartedSlot)})\n");
            builder.Append($"{Indent4}{{\n");
            builder.Append(Indent(StateAssignment(StartedSlot, "true"), 2));
            builder.Append(Indent(StateAssignment(StartVelocitySlot, WeaponCompiler.ProjectileVelocityVariable), 2));
            builder.Append($"{Indent4}}}\n");

            if (!OnlyWhileHolding)
            {
                builder.Append(Indent(FollowStatements(), 1));
                builder.Append("\t\t\t}\n");
                return builder.ToString();
            }

            string following = StateField(FollowingSlot);
            string holding = StateField(TargetSelector.HoldingSlot);
            builder.Append(Indent(TargetSelector.HoldingStatements(this), 1));
            // "Follows again when held" has no Stopped slot (it never stops for good): a plain scope instead of the test.
            if (WhenReleased == ReleaseBehavior.StopsForGood)
                builder.Append($"{Indent4}if (!{StateField(StoppedSlot)}) // let go once: never follows again\n");
            builder.Append($"{Indent4}{{\n");
            builder.Append($"{Indent5}if (!{holding})\n");
            builder.Append($"{Indent5}{{\n");
            builder.Append($"{Indent5}\tif ({following}) // let go: it ends here\n");
            builder.Append($"{Indent5}\t{{\n");
            builder.Append(Indent(StateAssignment(FollowingSlot, "false"), 4));
            builder.Append(Indent(EndStatements(), 4));
            if (WhenReleased == ReleaseBehavior.StopsForGood)
                builder.Append(Indent(StateAssignment(StoppedSlot, "true"), 4));
            builder.Append($"{Indent5}\t}}\n");
            builder.Append($"{Indent5}}}\n");
            builder.Append($"{Indent5}else\n");
            builder.Append($"{Indent5}{{\n");
            builder.Append(Indent(StateAssignment(FollowingSlot, "true"), 3));
            builder.Append(Indent(FollowStatements(), 3));
            builder.Append($"{Indent5}}}\n");
            builder.Append($"{Indent4}}}\n");
            builder.Append("\t\t\t}\n");
            return builder.ToString();
        }

        /// <summary>The window's end moment: "When it ends", unless letting go already ended it (3-tab indent).</summary>
        public override string WindowEndStatements()
        {
            if (WhenEnds != EndBehavior.RestoresSpeed)
                return $"\t\t\t// {BlockName}: keeps its current velocity\n";
            if (!OnlyWhileHolding)
                return EndStatements();
            return $"\t\t\tif ({StateField(FollowingSlot)})\n\t\t\t{{\n" + Indent(EndStatements(), 1) + "\t\t\t}\n";
        }

        /// <summary>The twin of <see cref="Follow"/> (3-tab indent), in its own scope (it declares locals).</summary>
        private string FollowStatements()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            const string Indent3 = "\t\t\t";
            const string Indent4 = "\t\t\t\t";
            StringBuilder builder = new StringBuilder();
            builder.Append(TargetSelector.Statements(this, TargetKind.Cursor, 0f, false, AimSyncDistance));
            builder.Append($"{Indent3}if ({TargetSelector.HasTargetVariable})\n");
            builder.Append($"{Indent3}{{\n");
            string chased = TargetSelector.TargetPointVariable;
            if (Mode == FollowMode.CircleAround)
            {
                string angle = StateField(CircleAngleSlot);
                string radius = Code(RadiusParameter);
                builder.Append($"{Indent4}// Circle around: the point on the circle now, plus its move this tick (it keeps up instead of braking behind it)\n");
                builder.Append($"{Indent4}if (!{StateField(CircleStartedSlot)})\n");
                builder.Append($"{Indent4}{{\n");
                builder.Append(Indent(StateAssignment(CircleStartedSlot, "true"), 2));
                builder.Append($"{Indent4}\tVector2 fromCursor = {GeneratedCodeConstants.ProjectileCenter} - {TargetSelector.TargetPointVariable};\n");
                builder.Append(Indent(StateAssignment(CircleAngleSlot, "MathF.Atan2(fromCursor.Y, fromCursor.X)"), 2));
                builder.Append($"{Indent4}}}\n");
                builder.Append($"{Indent4}float circleAngle = {angle};\n");
                builder.Append(Indent(StateAssignment(CircleAngleSlot, $"MathHelper.WrapAngle(circleAngle {Code(TurnsPerSecondParameter, OrbitBlock.AngleStepTerm(CircleStep), turns => $"+ {OrbitBlock.AngleStepExpression(Clockwise, turns)}")})"), 1));
                builder.Append($"{Indent4}Vector2 circlePoint = {TargetSelector.TargetPointVariable} + new Vector2(MathF.Cos(circleAngle), MathF.Sin(circleAngle)) * {radius};\n");
                builder.Append($"{Indent4}Vector2 nextCirclePoint = {TargetSelector.TargetPointVariable} + new Vector2(MathF.Cos({angle}), MathF.Sin({angle})) * {radius};\n");
                builder.Append($"{Indent4}Vector2 circlePointMove = nextCirclePoint - circlePoint;\n");
                chased = "circlePoint";
            }
            builder.Append($"{Indent4}Vector2 toCursor = {chased} - {GeneratedCodeConstants.ProjectileCenter};\n");
            builder.Append($"{Indent4}float cursorDistance = toCursor.Length();\n");
            // An automated follow speed: the general form, deciding instant / braking at run time with the same formulas.
            bool followAutomated = IsAutomatedInCode(FollowSpeedParameter);
            const string FollowVariable = "followSpeed";
            string instant = GeneratedCodeFormat.Float(InstantFollowSpeed);
            if (followAutomated)
                builder.Append($"{Indent4}float {FollowVariable} = {Code(FollowSpeedParameter)};\n");
            builder.Append($"{Indent4}float wantedSpeed = MathF.Min({Code(MaxSpeedParameter)}, cursorDistance);\n");
            if (followAutomated)
            {
                builder.Append($"{Indent4}if ({FollowVariable} < {instant})\n");
                builder.Append($"{Indent4}\twantedSpeed = MathF.Min(wantedSpeed, MathF.Sqrt({FollowVariable} * {FollowVariable} / 4f + 2f * {FollowVariable} * cursorDistance) - {FollowVariable} / 2f); // brakes so it stops on the target\n");
            }
            else if (!IsInstant)
                builder.Append($"{Indent4}wantedSpeed = MathF.Min(wantedSpeed, MathF.Sqrt({GeneratedCodeFormat.Float(QuarterFollowSpeedSquared)} + {GeneratedCodeFormat.Float(TwiceFollowSpeed)} * cursorDistance) - {GeneratedCodeFormat.Float(HalfFollowSpeed)}); // brakes so it stops on the target\n");
            builder.Append($"{Indent4}Vector2 wantedVelocity = cursorDistance > 0f ? toCursor * (wantedSpeed / cursorDistance) : Vector2.Zero;\n");
            if (Mode == FollowMode.CircleAround)
            {
                string max = Code(MaxSpeedParameter);
                builder.Append($"{Indent4}wantedVelocity += circlePointMove;\n");
                builder.Append($"{Indent4}float wantedLength = wantedVelocity.Length();\n");
                builder.Append($"{Indent4}if (wantedLength > {max})\n");
                builder.Append($"{Indent4}{{\n");
                builder.Append($"{Indent4}\twantedVelocity *= {max} / wantedLength;\n");
                builder.Append($"{Indent4}}}\n");
            }
            if (followAutomated)
            {
                builder.Append($"{Indent4}if ({FollowVariable} >= {instant})\n");
                builder.Append($"{Indent4}{{\n");
                builder.Append($"{Indent4}\t{velocity} = wantedVelocity;\n");
                builder.Append($"{Indent4}}}\n");
                builder.Append($"{Indent4}else\n");
                builder.Append($"{Indent4}{{\n");
                builder.Append($"{Indent4}\tVector2 velocityChange = wantedVelocity - {velocity};\n");
                builder.Append($"{Indent4}\tfloat changeLength = velocityChange.Length();\n");
                builder.Append($"{Indent4}\tif (changeLength > {FollowVariable})\n");
                builder.Append($"{Indent4}\t{{\n");
                builder.Append($"{Indent4}\t\tvelocityChange *= {FollowVariable} / changeLength;\n");
                builder.Append($"{Indent4}\t}}\n");
                builder.Append($"{Indent4}\t{velocity} += velocityChange;\n");
                builder.Append($"{Indent4}}}\n");
            }
            else if (IsInstant)
            {
                builder.Append($"{Indent4}{velocity} = wantedVelocity;\n");
            }
            else
            {
                string follow = GeneratedCodeFormat.Float(FollowSpeed);
                builder.Append($"{Indent4}Vector2 velocityChange = wantedVelocity - {velocity};\n");
                builder.Append($"{Indent4}float changeLength = velocityChange.Length();\n");
                builder.Append($"{Indent4}if (changeLength > {follow})\n");
                builder.Append($"{Indent4}{{\n");
                builder.Append($"{Indent4}\tvelocityChange *= {follow} / changeLength;\n");
                builder.Append($"{Indent4}}}\n");
                builder.Append($"{Indent4}{velocity} += velocityChange;\n");
            }
            builder.Append($"{Indent3}}}\n");
            return "\t\t\t{\n" + Indent(builder.ToString(), 1) + "\t\t\t}\n";
        }

        /// <summary>The twin of <see cref="ApplyEnd"/> (3-tab indent), in its own scope; empty for "Keeps its current velocity".</summary>
        private string EndStatements()
        {
            if (WhenEnds != EndBehavior.RestoresSpeed)
                return string.Empty;
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            string start = StateField(StartVelocitySlot);
            return "\t\t\t{\n"
                + $"\t\t\t\t{velocity} = {velocity}.SafeNormalize({start}.SafeNormalize(Vector2.Zero)) * {start}.Length(); // its old speed, current direction\n"
                + "\t\t\t}\n";
        }

        private static string Indent(string code, int levels)
        {
            for (int i = 0; i < levels; i++)
                code = GeneratedCodeFormat.Indent(code);
            return code;
        }
    }
}
