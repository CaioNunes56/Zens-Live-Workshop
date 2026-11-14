using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Terraria.ID;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Sets enemies on fire, poisons them... for a few seconds: <c>NPC.AddBuff(BuffID.X, ticks)</c> on the enemy hit (On
    /// hit NPC) or on every enemy near the projectile (any event: an explosion that burns everything around it;
    /// <see cref="EnemyScope"/>). Stage None. Nothing to show in the menu previewer (no NPCs): the arena's dummies get
    /// the debuff's own look. Multiplayer: vanilla's AddBuff (quiet = false) sends the buff itself; "Enemies nearby" only
    /// runs on the owner's machine.
    /// </summary>
    internal class DebuffBlock : InstantActionBlock
    {
        /// <summary>
        /// The offered debuffs. Member names are the <c>BuffID</c> field names written into the generated code (each checked
        /// in tModLoader.dll, 2026-11-13) and the stored values: never rename one; add one only after checking BuffID.
        /// </summary>
        public enum DebuffKind
        {
            OnFire,
            Poisoned,
            Frostburn,
            CursedInferno,
            Venom,
            Ichor,
            ShadowFlame,
            Daybreak,
            Confused,
            Midas,
            Oiled,
            BetsysCurse,
        }

        private const float DefaultStartTime = 0.5f;
        private const float DebuffDropdownWidth = 160f;

        private static readonly OptionParameter<DebuffKind> DebuffParameter =
            new("Debuff", "Debuff", DebuffKind.OnFire,
                "On fire", "Poisoned", "Frostburn", "Cursed inferno", "Venom", "Ichor", "Shadowflame", "Daybreak",
                "Confused", "Midas", "Oiled", "Betsy's curse")
            {
                Presentation = OptionPresentation.Dropdown,
                OptionWidth = DebuffDropdownWidth,
            };

        /// <summary>How long it lasts; becomes ticks through TickRule.RoundedTicks.</summary>
        private static readonly FloatParameter DurationSecondsParameter =
            new("DurationSeconds", "Lasts (seconds)", defaultValue: 3f, min: 0.5f, max: 30f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly Parameter[] Declared =
            new Parameter[] { DebuffParameter, DurationSecondsParameter }.Concat(EnemyScope.Parameters).ToArray();

        /// <summary>On hit NPC first (the default event), then the events where "Enemies nearby" makes sense.</summary>
        private static readonly GraphEventType[] Events =
        {
            GraphEventType.HitNPC,
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.Death,
        };

        private static readonly string[] Usings = { GeneratedCodeConstants.TerrariaIdNamespace };

        public override string InfoTag => "Sets enemies on fire, poisons them... for a few seconds: the enemy it hits, or every enemy nearby.";

        public override string BlockName => "Debuff Block";

        public override BlockGroup Group => BlockGroup.Combat;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        public override IEnumerable<string> RequiredUsings => Usings;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public DebuffKind Debuff
        {
            get => Settings.Get(DebuffParameter);
            set => Settings.Set(DebuffParameter, value);
        }

        public float DurationSeconds
        {
            get => Settings.Get(DurationSecondsParameter);
            set => Settings.Set(DurationSecondsParameter, value);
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

        /// <summary>The buff's length in ticks, the same number on every side.</summary>
        public int DurationTicks => TickRule.RoundedTicks(DurationSeconds);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            int buffType = BuffType(Debuff);
            int ticks = DurationTicks;
            EnemyScope.ForEach(projectile, Affects, Radius, enemy => projectile.World.AddBuff(enemy, buffType, ticks));
        }

        /// <summary>The BuffID constant of an offered debuff (the enum member names are the BuffID field names).</summary>
        private static int BuffType(DebuffKind kind)
        {
            switch (kind)
            {
                case DebuffKind.Poisoned: return BuffID.Poisoned;
                case DebuffKind.Frostburn: return BuffID.Frostburn;
                case DebuffKind.CursedInferno: return BuffID.CursedInferno;
                case DebuffKind.Venom: return BuffID.Venom;
                case DebuffKind.Ichor: return BuffID.Ichor;
                case DebuffKind.ShadowFlame: return BuffID.ShadowFlame;
                case DebuffKind.Daybreak: return BuffID.Daybreak;
                case DebuffKind.Confused: return BuffID.Confused;
                case DebuffKind.Midas: return BuffID.Midas;
                case DebuffKind.Oiled: return BuffID.Oiled;
                case DebuffKind.BetsysCurse: return BuffID.BetsysCurse;
                case DebuffKind.OnFire:
                default: return BuffID.OnFire;
            }
        }

        protected override string ActionStatements() => ActionStatements(GraphEventType.Spawn);

        protected override string ActionStatements(GraphEventType eventType)
        {
            string ticks = Code(DurationSecondsParameter, DurationTicks.ToString(CultureInfo.InvariantCulture), GeneratedParameterValue.RoundedTicks);
            string statement = $"\t\t\t{EnemyScope.NpcVariable}.AddBuff({GeneratedCodeConstants.BuffIdClass}.{Enum.GetName(Debuff)}, {ticks});\n";
            return EnemyScope.Wrap(eventType, Affects, Settings, statement, BlockName);
        }
    }
}
