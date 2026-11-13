using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Throws enemies away from the projectile, pulls them in, or launches them up: sets the enemy's velocity to a
    /// direction times <see cref="Strength"/> (times <c>NPC.knockBackResist</c> with "Heavy enemies resist", so bosses
    /// don't move), on the enemy hit or every enemy nearby (<see cref="EnemyScope"/>). It moves NPCs, not the projectile:
    /// stage None. Replaces a separate "Knockback override" (Plans/NewBlocks.md Q7: the weapon's knockback stays a stat).
    /// <para>Can't be shown in the menu previewer (no NPCs); in the arena turn on "Dummies can be pushed" (the dummies are
    /// pinned otherwise). Multiplayer: the server owns NPCs, so a velocity set on a client is overwritten at the next NPC
    /// sync: singleplayer / host only for now (noted, not solved).</para>
    /// </summary>
    internal class PushBlock : InstantActionBlock
    {
        /// <summary>Which way the enemies are pushed. Member names are the stored values: never rename one.</summary>
        public enum PushDirection
        {
            AwayFromProjectile,
            TowardsProjectile,
            AlongFlight,
            AwayFromOwner,
            Up,
        }

        private const float DefaultStartTime = 0.5f;
        private const float DirectionDropdownWidth = 200f;

        /// <summary>The direction used when the one asked for has no length (an enemy exactly on the projectile, a still projectile): up.</summary>
        private static readonly Vector2 FallbackDirection = -Vector2.UnitY;

        private static readonly OptionParameter<PushDirection> DirectionParameter =
            new("Direction", "Pushes", PushDirection.AwayFromProjectile,
                "Away from the projectile", "Towards the projectile", "Along its flight", "Away from you", "Up")
            {
                Presentation = OptionPresentation.Dropdown,
                OptionWidth = DirectionDropdownWidth,
            };

        private static readonly FloatParameter StrengthParameter =
            new("Strength", "Speed (pixels per tick)", defaultValue: 8f, min: 1f, max: 20f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly BoolParameter HeavyResistParameter = new("HeavyResist", "Heavy enemies resist", defaultValue: true);

        private static readonly Parameter[] Declared =
            new Parameter[] { DirectionParameter, StrengthParameter, HeavyResistParameter }.Concat(EnemyScope.Parameters).ToArray();

        private static readonly GraphEventType[] Events =
        {
            GraphEventType.HitNPC,
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.Death,
        };

        public override string InfoTag => "Throws enemies away from the projectile, pulls them in, or launches them up. Test it in the arena with \"Dummies can be pushed\".";

        public override string BlockName => "Push Block";

        public override BlockGroup Group => BlockGroup.Combat;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public PushDirection Direction
        {
            get => Settings.Get(DirectionParameter);
            set => Settings.Set(DirectionParameter, value);
        }

        public float Strength
        {
            get => Settings.Get(StrengthParameter);
            set => Settings.Set(StrengthParameter, value);
        }

        public bool HeavyResist
        {
            get => Settings.Get(HeavyResistParameter);
            set => Settings.Set(HeavyResistParameter, value);
        }

        public EnemyScopeKind Affects
        {
            get => Settings.Get(EnemyScope.AffectsParameter);
            set => Settings.Set(EnemyScope.AffectsParameter, value);
        }

        public float Radius
        {
            get => Settings.Get(EnemyScope.RadiusParameter);
            set => Settings.Set(EnemyScope.RadiusParameter, value);
        }

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            EnemyScope.ForEach(projectile, Affects, Radius, enemy =>
            {
                if (!projectile.World.TryGetEnemyCenter(enemy, out Vector2 enemyCenter))
                    return;
                projectile.World.SetEnemyVelocity(enemy, PushDirectionFor(projectile, enemyCenter) * Strength, HeavyResist);
            });
        }

        /// <summary>The unit direction the enemy at <paramref name="enemyCenter"/> is pushed (generated twin: <see cref="DirectionExpression"/>).</summary>
        private Vector2 PushDirectionFor(IBehaviorProjectile projectile, Vector2 enemyCenter)
        {
            switch (Direction)
            {
                case PushDirection.TowardsProjectile:
                    return (projectile.Center - enemyCenter).SafeNormalize(FallbackDirection);
                case PushDirection.AlongFlight:
                    return projectile.Velocity.SafeNormalize(FallbackDirection);
                case PushDirection.AwayFromOwner:
                    return (enemyCenter - projectile.OwnerCenter).SafeNormalize(FallbackDirection);
                case PushDirection.Up:
                    return FallbackDirection;
                case PushDirection.AwayFromProjectile:
                default:
                    return (enemyCenter - projectile.Center).SafeNormalize(FallbackDirection);
            }
        }

        private string DirectionExpression()
        {
            string npc = EnemyScope.NpcVariable;
            string center = GeneratedCodeConstants.ProjectileCenter;
            const string Fallback = "-Vector2.UnitY";
            switch (Direction)
            {
                case PushDirection.TowardsProjectile:
                    return $"({center} - {npc}.Center).SafeNormalize({Fallback})";
                case PushDirection.AlongFlight:
                    return $"{WeaponCompiler.ProjectileVelocityVariable}.SafeNormalize({Fallback})";
                case PushDirection.AwayFromOwner:
                    return $"({npc}.Center - {GeneratedCodeConstants.ProjectileOwnerCenter}).SafeNormalize({Fallback})";
                case PushDirection.Up:
                    return Fallback;
                case PushDirection.AwayFromProjectile:
                default:
                    return $"({npc}.Center - {center}).SafeNormalize({Fallback})";
            }
        }

        protected override string ActionStatements() => ActionStatements(GraphEventType.Spawn);

        protected override string ActionStatements(GraphEventType eventType)
        {
            string resist = HeavyResist ? $" * {EnemyScope.NpcVariable}.{GeneratedCodeConstants.NpcKnockBackResistField}" : string.Empty;
            string statement = $"\t\t\t{EnemyScope.NpcVariable}.velocity = {DirectionExpression()} * {GeneratedCodeFormat.Float(Strength)}{resist};\n";
            return EnemyScope.Wrap(eventType, Affects, Radius, statement, BlockName);
        }
    }
}
