using System;
using System.Collections.Generic;
using System.Text;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Behavior.Targets
{
    /// <summary>Who an enemy effect (Debuff, Push...) applies to. Member names are the stored values: never rename one.</summary>
    public enum EnemyScopeKind
    {
        /// <summary>The enemy the projectile hit: only in On hit NPC (OnHitNPC's <c>target</c>); nothing on other events.</summary>
        TheEnemyHit,
        /// <summary>Every enemy within a radius of the projectile (an explosion), on the owner's machine.</summary>
        EnemiesNearby,
    }

    /// <summary>
    /// WHO an enemy effect applies to (Plans/NewBlocks.md M3, ARCHITECTURE_REVIEW 5.3: an effect and its scope; "Area" is
    /// the "Enemies nearby" half): one rule in two dialects, <see cref="ForEach"/> for the runner and <see cref="Wrap"/>
    /// for the generated code. The two scope settings are declared once here and listed by each block (like TriggerLimit's
    /// descriptors), so every enemy block offers them with the same keys and texts. See the enemy-effects pattern (DRAFT).
    /// <list type="bullet">
    /// <item>The enemy hit: <see cref="IBehaviorWorld.HitEnemy"/> while the On hit NPC actions run (generated:
    /// <c>NPC npc = target;</c>); on any other event the block does nothing (generated: a comment), and its option
    /// description says so.</item>
    /// <item>Enemies nearby: <see cref="IBehaviorWorld.EnemiesWithin"/> around the projectile, only on the owner's machine
    /// (AI, OnTileCollide and OnKill run on every machine; the owner's effect is the one vanilla sends).</item>
    /// </list>
    /// </summary>
    public static class EnemyScope
    {
        /// <summary>The variable the effect's generated statements use for the enemy (an NPC) inside <see cref="Wrap"/>.</summary>
        public const string NpcVariable = "npc";

        private const string Indent3 = "\t\t\t";
        private const string Indent4 = "\t\t\t\t";
        private const string Indent5 = "\t\t\t\t\t";
        private const float AffectsOptionWidth = 150f;
        /// <summary>Vanilla's "not a critter" rule (lifeMax must be above this): the generated twin of RealWorld's.</summary>
        private const int CritterLifeMax = 5;

        // Affects first: Radius' visibility rule reads it (static fields initialize in order).
        public static readonly OptionParameter<EnemyScopeKind> AffectsParameter =
            new("Affects", "Affects", EnemyScopeKind.TheEnemyHit, "The enemy hit", "Enemies nearby")
            {
                OptionWidth = AffectsOptionWidth,
                OptionDescriptions = new[]
                {
                    "The enemy it hits. Only on hit NPC: on the other events it does nothing (use Enemies nearby there).",
                    "Every enemy within the radius of the projectile. Needs an enemy: test it in the arena.",
                },
            };

        public static readonly FloatParameter RadiusParameter =
            new("Radius", "Within (pixels)", defaultValue: 120f, min: 16f, max: 800f)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
                VisibleWhen = AffectsParameter.IsAnyOf(EnemyScopeKind.EnemiesNearby),
            };

        /// <summary>The scope's settings, in menu order, to append to a block's own (<c>Declared</c>).</summary>
        public static readonly IReadOnlyList<Parameter> Parameters = new Parameter[] { AffectsParameter, RadiusParameter };

        /// <summary>
        /// Runs <paramref name="effect"/> for every enemy in the scope (runner side): the hit enemy while there is one, or
        /// the enemies within <paramref name="radius"/> of the projectile on the owner's machine.
        /// </summary>
        public static void ForEach(IBehaviorProjectile projectile, EnemyScopeKind kind, float radius, Action<int> effect)
        {
            IBehaviorWorld world = projectile.World;
            if (kind == EnemyScopeKind.TheEnemyHit)
            {
                if (world.HitEnemy >= 0)
                    effect(world.HitEnemy);
                return;
            }

            if (!world.IsOwnerMachine)
                return;

            foreach (int enemy in world.EnemiesWithin(projectile.Center, radius))
            {
                effect(enemy);
            }
        }

        /// <summary>
        /// The generated twin of <see cref="ForEach"/>: <paramref name="npcStatements"/> (3-tab indent, using
        /// <see cref="NpcVariable"/>) for every enemy in the scope, in the hook of <paramref name="eventType"/>.
        /// </summary>
        /// <param name="blockName">For the comment written where "The enemy hit" can't work.</param>
        /// <param name="settings">The block's settings: the radius is <see cref="RadiusParameter"/>'s (automatable, CodeGeneration.GeneratedParameterValue).</param>
        public static string Wrap(GraphEventType eventType, EnemyScopeKind kind, ParameterSet settings, string npcStatements, string blockName)
        {
            float radius = settings.GetBase(RadiusParameter);
            StringBuilder builder = new StringBuilder();
            if (kind == EnemyScopeKind.TheEnemyHit)
            {
                if (eventType != GraphEventType.HitNPC)
                {
                    builder.Append($"{Indent3}// {blockName}: \"The enemy hit\" only exists in OnHitNPC: nothing to do here\n");
                    return builder.ToString();
                }

                builder.Append($"{Indent3}{{\n");
                builder.Append($"{Indent4}NPC {NpcVariable} = {GeneratedCodeConstants.OnHitNPCTargetParameter}; // {blockName}: the enemy hit\n");
                builder.Append(GeneratedCodeFormat.Indent(npcStatements));
                builder.Append($"{Indent3}}}\n");
                return builder.ToString();
            }

            builder.Append($"{Indent3}// {blockName}: every enemy within {GeneratedParameterValue.Comment(settings, RadiusParameter, GeneratedCodeFormat.Float(radius))} px, applied by the owner's machine\n");
            builder.Append($"{Indent3}if ({GeneratedCodeConstants.ProjectileOwnedByThisMachine})\n");
            builder.Append($"{Indent3}{{\n");
            builder.Append($"{Indent4}foreach (NPC {NpcVariable} in {GeneratedCodeConstants.MainActiveNPCs})\n");
            builder.Append($"{Indent4}{{\n");
            builder.Append($"{Indent5}if ({NpcVariable}.friendly || {NpcVariable}.lifeMax <= {CritterLifeMax} || {NpcVariable}.dontTakeDamage)\n");
            builder.Append($"{Indent5}\tcontinue;\n");
            // Automated: the radius squared as RealWorld.EnemiesWithin computes it (radius * radius).
            string radiusSquared = GeneratedParameterValue.Value(settings, RadiusParameter, GeneratedCodeFormat.Float(radius * radius), call => $"{call} * {call}");
            builder.Append($"{Indent5}if (Vector2.DistanceSquared({NpcVariable}.Center, {GeneratedCodeConstants.ProjectileCenter}) > {radiusSquared})\n");
            builder.Append($"{Indent5}\tcontinue;\n");
            builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(npcStatements)));
            builder.Append($"{Indent4}}}\n");
            builder.Append($"{Indent3}}}\n");
            return builder.ToString();
        }
    }
}
