using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Heals the owner: a fixed amount (any event), or a share of the damage the hit dealt (On hit NPC only:
    /// OnHitNPC's <c>damageDone</c>; does nothing on the other events). <c>Player.Heal</c> on the owner's machine only.
    /// Stage None. Nothing to show in the menu previewer (no life there); in the arena it only shows when the player is hurt.
    /// </summary>
    internal class LifestealBlock : InstantActionBlock
    {
        /// <summary>How much it heals. Member names are the stored values: never rename one.</summary>
        public enum HealMode
        {
            FixedAmount,
            DamageShare,
        }

        private const float DefaultStartTime = 0.5f;
        private const float ModeOptionWidth = 170f;
        /// <summary>A share of the damage heals at least this much (a tiny hit still heals).</summary>
        private const int MinShareHeal = 1;
        /// <summary>DamagePercent is a percentage: integer division by this (the same int arithmetic on both sides).</summary>
        private const int PercentPerUnit = 100;

        private static readonly OptionParameter<HealMode> ModeParameter =
            new("Mode", "Heals", HealMode.FixedAmount, "Fixed amount", "Part of the damage")
            {
                OptionWidth = ModeOptionWidth,
                OptionDescriptions = new[]
                {
                    "The same life every time it runs, on any event. Test it in the arena while hurt.",
                    "A share of the damage the hit dealt (at least 1). Only on hit NPC: on the other events it does nothing.",
                },
            };

        private static readonly IntParameter AmountParameter =
            new("Amount", "Life", defaultValue: 5, min: 1, max: 200) { VisibleWhen = ModeParameter.IsAnyOf(HealMode.FixedAmount) };

        private static readonly IntParameter DamagePercentParameter =
            new("DamagePercent", "Of the damage (%)", defaultValue: 10, min: 1, max: 100) { VisibleWhen = ModeParameter.IsAnyOf(HealMode.DamageShare) };

        private static readonly Parameter[] Declared = { ModeParameter, AmountParameter, DamagePercentParameter };

        private static readonly GraphEventType[] Events =
        {
            GraphEventType.HitNPC,
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.Death,
        };

        public override string InfoTag => "Heals you when the projectile hits: a fixed amount, or a share of the damage dealt.";

        public override string BlockName => "Lifesteal Block";

        public override BlockGroup Group => BlockGroup.Combat;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public HealMode Mode
        {
            get => Settings.Get(ModeParameter);
            set => Settings.Set(ModeParameter, value);
        }

        public int Amount
        {
            get => Settings.Get(AmountParameter);
            set => Settings.Set(AmountParameter, value);
        }

        public int DamagePercent
        {
            get => Settings.Get(DamagePercentParameter);
            set => Settings.Set(DamagePercentParameter, value);
        }

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            if (Mode == HealMode.FixedAmount)
            {
                projectile.World.HealOwner(Amount);
                return;
            }

            // A share of the damage: only while a hit is being handled (On hit NPC).
            if (projectile.World.HitEnemy < 0)
                return;
            projectile.World.HealOwner(Math.Max(MinShareHeal, projectile.World.HitDamage * DamagePercent / PercentPerUnit));
        }

        protected override string ActionStatements() => ActionStatements(GraphEventType.Spawn);

        protected override string ActionStatements(GraphEventType eventType)
        {
            const string Indent3 = "\t\t\t";
            const string Indent4 = "\t\t\t\t";
            string amount;
            if (Mode == HealMode.FixedAmount)
            {
                amount = Amount.ToString(CultureInfo.InvariantCulture);
            }
            else if (eventType == GraphEventType.HitNPC)
            {
                amount = $"Math.Max({MinShareHeal.ToString(CultureInfo.InvariantCulture)}, {GeneratedCodeConstants.OnHitNPCDamageDoneParameter} * " +
                    $"{DamagePercent.ToString(CultureInfo.InvariantCulture)} / {PercentPerUnit.ToString(CultureInfo.InvariantCulture)})";
            }
            else
            {
                return $"{Indent3}// {BlockName}: \"Part of the damage\" only exists in OnHitNPC: nothing to do here\n";
            }

            StringBuilder builder = new StringBuilder();
            builder.Append($"{Indent3}// {BlockName}: heal the owner (on the owner's machine)\n");
            builder.Append($"{Indent3}if ({GeneratedCodeConstants.ProjectileOwnedByThisMachine})\n");
            builder.Append($"{Indent3}{{\n");
            builder.Append($"{Indent4}{GeneratedCodeConstants.ProjectileOwnerHeal}({amount});\n");
            builder.Append($"{Indent3}}}\n");
            return builder.ToString();
        }
    }
}
