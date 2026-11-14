using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior.Targets
{
    /// <summary>
    /// One rule for "where is the target point" (Plans/NewBlocks.md M2), in two dialects that do the same thing on the
    /// same tick: <see cref="TryResolve"/> for the runner (previewer and in-world interpreter, through
    /// <see cref="IBehaviorProjectile.World"/>) and <see cref="Statements"/> for the generated code (the same statements,
    /// declaring <c>Vector2 targetPoint; bool hasTarget;</c> inside the block's own scope). Used by HomingBlock,
    /// MagnetBlock and OrbitBlock's Cursor centre. See the targets pattern (DRAFT).
    /// <list type="bullet">
    /// <item>Owner: the owner's centre, always there.</item>
    /// <item>Nearest enemy: <see cref="IBehaviorWorld.FindNearestEnemy"/> (generated: the <see cref="FindNearestEnemyHelper"/>
    /// method, ExampleMod's ExampleHomingProjectile), looked up again every tick; none = no target. Never in the menu (no NPCs).</item>
    /// <item>Cursor: only the owner's machine knows its mouse. There, when the block has no aim yet or the mouse moved more
    /// than <see cref="AimSyncDistance"/> from it, the aim becomes the mouse (<see cref="AimSlot"/> and <see cref="HasAimSlot"/>,
    /// both Synced: the owner decides, every machine reads); every machine then aims at the stored point. A block using
    /// the Cursor kind declares <see cref="CursorSlots"/> in its StateSlots, in that mode only.</item>
    /// </list>
    /// </summary>
    public static class TargetSelector
    {
        /// <summary>
        /// The owner re-sends its cursor only when it moved more than this (pixels) from the stored aim, so a cursor-led
        /// projectile doesn't ask for a sync on every tick (vanilla rate-limits netUpdate anyway, netSpam).
        /// </summary>
        public const float AimSyncDistance = 16f;

        /// <summary>The name of the generated helper (also its de-duplication key; a reserved name for state fields).</summary>
        public const string FindNearestEnemyMethod = "FindNearestEnemy";

        /// <summary>
        /// Collision.CanHit's size of the projectile end of the sight line: a point (ExampleHomingProjectile passes
        /// <c>Projectile.Center, 1, 1</c>). Projectiles.RealWorld uses the same number.
        /// </summary>
        private const int SightLinePointSize = 1;

        private const string Indent3 = "\t\t\t";
        private const string Indent4 = "\t\t\t\t";

        /// <summary>Generated locals the block's code reads after <see cref="Statements"/> (inside the block's own scope).</summary>
        public const string TargetPointVariable = "targetPoint";
        public const string HasTargetVariable = "hasTarget";
        private const string TargetNpcVariable = "targetNpc";

        /// <summary>The owner's last sent cursor position (world pixels; spawn-relative in the menu). Synced: the owner writes it.</summary>
        public static readonly StateSlot<Vector2> AimSlot = new("Aim", default, StateSync.Synced);

        /// <summary>False until the owner stored a first aim (a machine that hasn't received one yet has no target).</summary>
        public static readonly StateSlot<bool> HasAimSlot = new("HasAim", false, StateSync.Synced);

        /// <summary>
        /// Whether the owner holds the use button (step 10, Follow Cursor). Synced: the owner's machine writes it when it
        /// changes (<see cref="ResolveHolding"/>), every machine reads it. False until the first write.
        /// </summary>
        public static readonly StateSlot<bool> HoldingSlot = new("Holding", false, StateSync.Synced);

        /// <summary>
        /// Runner side: on the owner's machine the slot follows <see cref="IBehaviorWorld.OwnerControlUseItem"/> (written only
        /// when it changes, so a sync is asked only then); every machine returns the slot.
        /// </summary>
        public static bool ResolveHolding(IBehaviorProjectile projectile, IStateOwner owner)
        {
            if (projectile.World.IsOwnerMachine)
            {
                bool holding = projectile.World.OwnerControlUseItem;
                if (holding != projectile.GetState(owner, HoldingSlot))
                    projectile.SetState(owner, HoldingSlot, holding);
            }
            return projectile.GetState(owner, HoldingSlot);
        }

        /// <summary>The generated twin of <see cref="ResolveHolding"/> (3-tab indent): after it, the slot's field holds the answer.</summary>
        public static string HoldingStatements(ActionBlock block)
        {
            string holding = block.StateField(HoldingSlot);
            StringBuilder builder = new StringBuilder();
            builder.Append($"{Indent3}// The owner's use button, re-sent when it changes (other machines read the synced value)\n");
            builder.Append($"{Indent3}if ({GeneratedCodeConstants.ProjectileOwnedByThisMachine} && {GeneratedCodeConstants.ProjectileOwnerControlUseItem} != {holding})\n");
            builder.Append($"{Indent3}{{\n");
            builder.Append(GeneratedCodeFormat.Indent(block.StateAssignment(HoldingSlot, GeneratedCodeConstants.ProjectileOwnerControlUseItem)));
            builder.Append($"{Indent3}}}\n");
            return builder.ToString();
        }

        /// <summary>The slots a block declares while it uses the Cursor kind (in this order: field and sync order).</summary>
        public static readonly IReadOnlyList<StateSlot> CursorSlots = new StateSlot[] { HasAimSlot, AimSlot };

        /// <summary>
        /// The generated nearest-enemy lookup, written once per file (Projectiles.RealWorld.FindNearestEnemy runs the same
        /// code): ExampleMod's ExampleHomingProjectile.FindClosestNPC with the range and the line of sight as parameters.
        /// </summary>
        public static readonly GeneratedHelper FindNearestEnemyHelper = new(FindNearestEnemyMethod, string.Join("\n", new[]
        {
            "",
            "\t\t/// <summary>The nearest NPC a homing projectile may chase (ExampleMod's ExampleHomingProjectile): CanBeChasedBy, closer",
            "\t\t/// than maxDistance, and in line of sight when asked. Null when there is none.</summary>",
            $"\t\tprivate static NPC {FindNearestEnemyMethod}(Vector2 from, float maxDistance, bool needsLineOfSight)",
            "\t\t{",
            "\t\t\tNPC nearest = null;",
            "\t\t\tfloat nearestDistanceSquared = maxDistance * maxDistance;",
            $"\t\t\tforeach (NPC npc in {GeneratedCodeConstants.MainActiveNPCs})",
            "\t\t\t{",
            "\t\t\t\tif (!npc.CanBeChasedBy())",
            "\t\t\t\t\tcontinue;",
            $"\t\t\t\tif (needsLineOfSight && !{GeneratedCodeConstants.CollisionCanHit}(from, {SightLinePointSize}, {SightLinePointSize}, npc.position, npc.width, npc.height))",
            "\t\t\t\t\tcontinue;",
            "",
            "\t\t\t\tfloat distanceSquared = Vector2.DistanceSquared(npc.Center, from);",
            "\t\t\t\tif (distanceSquared < nearestDistanceSquared)",
            "\t\t\t\t{",
            "\t\t\t\t\tnearestDistanceSquared = distanceSquared;",
            "\t\t\t\t\tnearest = npc;",
            "\t\t\t\t}",
            "\t\t\t}",
            "\t\t\treturn nearest;",
            "\t\t}",
            "",
        }));

        private static readonly GeneratedHelper[] NearestEnemyHelpers = { FindNearestEnemyHelper };

        /// <summary>
        /// The target point this tick (runner side). Owner: always found. Nearest enemy: false without one in range.
        /// Cursor: may write <paramref name="owner"/>'s <see cref="CursorSlots"/> (on the owner's machine), then false
        /// until an aim is known.
        /// </summary>
        /// <param name="owner">The block using the target (owner of its aim slots).</param>
        /// <param name="aimSyncDistance">Cursor: how far (pixels) the mouse must move from the stored aim before the owner re-sends
        /// it; <see cref="AimSyncDistance"/> by default, 0 = whenever it changes (Follow Cursor: it must rest on the cursor).</param>
        public static bool TryResolve(IBehaviorProjectile projectile, IStateOwner owner, TargetKind kind, float range, bool needsLineOfSight, out Vector2 point, float aimSyncDistance = AimSyncDistance)
        {
            switch (kind)
            {
                case TargetKind.NearestEnemy:
                    int enemy = projectile.World.FindNearestEnemy(projectile.Center, range, needsLineOfSight);
                    if (enemy >= 0 && projectile.World.TryGetEnemyCenter(enemy, out point))
                        return true;
                    point = Vector2.Zero;
                    return false;

                case TargetKind.Cursor:
                    IBehaviorWorld world = projectile.World;
                    if (world.IsOwnerMachine)
                    {
                        Vector2 cursor = world.CursorWorld;
                        if (!projectile.GetState(owner, HasAimSlot) || Vector2.DistanceSquared(projectile.GetState(owner, AimSlot), cursor) > aimSyncDistance * aimSyncDistance)
                        {
                            projectile.SetState(owner, AimSlot, cursor);
                            projectile.SetState(owner, HasAimSlot, true);
                        }
                    }
                    point = projectile.GetState(owner, AimSlot);
                    return projectile.GetState(owner, HasAimSlot);

                case TargetKind.Owner:
                default:
                    point = projectile.OwnerCenter;
                    return true;
            }
        }

        /// <summary>
        /// The generated twin of <see cref="TryResolve"/>: statements (3-tab indent) declaring
        /// <c>bool hasTarget</c> and <c>Vector2 targetPoint</c> (<see cref="HasTargetVariable"/>,
        /// <see cref="TargetPointVariable"/>) for <paramref name="block"/>'s code, inside its own scope. Cursor writes the
        /// block's <see cref="CursorSlots"/> through StateAssignment (netUpdate included); the block must declare them.
        /// </summary>
        public static string Statements(ActionBlock block, TargetKind kind, float range, bool needsLineOfSight, float aimSyncDistance = AimSyncDistance) =>
            Statements(block, kind, GeneratedCodeFormat.Float(range), needsLineOfSight, aimSyncDistance);

        /// <summary>The same, with the range as generated code (<paramref name="rangeCode"/>: a literal, or an automation lane's call).</summary>
        public static string Statements(ActionBlock block, TargetKind kind, string rangeCode, bool needsLineOfSight, float aimSyncDistance = AimSyncDistance)
        {
            StringBuilder builder = new StringBuilder();
            switch (kind)
            {
                case TargetKind.NearestEnemy:
                    builder.Append($"{Indent3}NPC {TargetNpcVariable} = {FindNearestEnemyMethod}({GeneratedCodeConstants.ProjectileCenter}, {rangeCode}, {(needsLineOfSight ? "true" : "false")});\n");
                    builder.Append($"{Indent3}bool {HasTargetVariable} = {TargetNpcVariable} != null;\n");
                    builder.Append($"{Indent3}Vector2 {TargetPointVariable} = {HasTargetVariable} ? {TargetNpcVariable}.Center : Vector2.Zero;\n");
                    break;

                case TargetKind.Cursor:
                    string hasAim = block.StateField(HasAimSlot);
                    string aim = block.StateField(AimSlot);
                    string movedEnough = aimSyncDistance > 0f
                        ? $"moved more than {aimSyncDistance.ToString(CultureInfo.InvariantCulture)} px"
                        : "moved";
                    builder.Append($"{Indent3}// The owner's cursor, re-sent when it {movedEnough} (other machines read the synced aim)\n");
                    builder.Append($"{Indent3}if ({GeneratedCodeConstants.ProjectileOwnedByThisMachine} && (!{hasAim} || Vector2.DistanceSquared({aim}, {GeneratedCodeConstants.MainMouseWorld}) > {GeneratedCodeFormat.Float(aimSyncDistance * aimSyncDistance)}))\n");
                    builder.Append($"{Indent3}{{\n");
                    builder.Append(GeneratedCodeFormat.Indent(block.StateAssignment(AimSlot, GeneratedCodeConstants.MainMouseWorld)));
                    builder.Append(GeneratedCodeFormat.Indent(block.StateAssignment(HasAimSlot, "true")));
                    builder.Append($"{Indent3}}}\n");
                    builder.Append($"{Indent3}Vector2 {TargetPointVariable} = {aim};\n");
                    builder.Append($"{Indent3}bool {HasTargetVariable} = {hasAim};\n");
                    break;

                case TargetKind.Owner:
                default:
                    builder.Append($"{Indent3}Vector2 {TargetPointVariable} = {GeneratedCodeConstants.ProjectileOwnerCenter};\n");
                    builder.Append($"{Indent3}bool {HasTargetVariable} = true;\n");
                    break;
            }
            return builder.ToString();
        }

        /// <summary>The generated helpers a kind needs (<see cref="ActionBlock.RequiredHelpers"/>): FindNearestEnemy for Nearest enemy.</summary>
        public static IEnumerable<GeneratedHelper> HelpersFor(TargetKind kind) =>
            kind == TargetKind.NearestEnemy ? NearestEnemyHelpers : Array.Empty<GeneratedHelper>();

        /// <summary>The slots a kind needs (<see cref="CursorSlots"/> for Cursor, none otherwise).</summary>
        public static IReadOnlyList<StateSlot> SlotsFor(TargetKind kind) =>
            kind == TargetKind.Cursor ? CursorSlots : Array.Empty<StateSlot>();
    }
}
