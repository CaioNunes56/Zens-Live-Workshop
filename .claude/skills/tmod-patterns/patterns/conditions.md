# Pattern: Conditions as registered types (what a Branch checks)

Status: DRAFT
Verified on: not yet tested in-game (the ModType autoloading of conditions and the two-panel Branch menu have NOT been
seen in-game). Introduced in Phase 1 step 8 (2026-10-24), compiles on tModLoader TML_2026_08. Headless: generated code
byte-identical to the enum version for every existing graph (en-US, pt-BR, by key), previewer trace identical, and the
conditions fire on the same ticks in the previewer and in the compiled generated code (scratchpad `repeatcheck`).

## Use when
- Adding something a flow node can ask about the projectile: "hit an enemy", "touching a tile", "distance to owner",
  "random chance", ... (TODOS.md "More Branch conditions").
- Later: anything else that takes a condition ("Repeat until", "Sticky until", "Homing only within range",
  ARCHITECTURE_REVIEW.md 5.2). Give the host node an `ActiveCondition` (below).

## Don't use when
- The check needs data the facade doesn't have (NPCs, tiles): add the member to `IBehaviorProjectile` first
  (projectile-facade.md), only if a real `Projectile` wrapper can implement it.
- A setting of the node itself (Delay's seconds, Repeat's count): that is a parameter on the node (parameters.md).

## Code
```csharp
// Content/Behavior/Conditions/<NAME>Condition.cs. Namespace = folder (texture-free, but keep the rule).
using System.Collections.Generic;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior.Conditions
{
    /// <summary>True while the projectile is within <see cref="Distance"/> pixels of its owner.</summary>
    public sealed class NearOwnerCondition : BehaviorCondition          // class name = stable key ("NearOwnerCondition")
    {
        // 1. Settings: static readonly parameters, exactly like a block's (parameters.md). Keys unique per condition.
        private static readonly FloatParameter DistanceParameter = new("Distance", "Distance (px)", defaultValue: 100f, min: 0f, max: 1000f);
        private static readonly Parameter[] Declared = { DistanceParameter };
        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public float Distance
        {
            get => Settings.Get(DistanceParameter);
            set => Settings.Set(DistanceParameter, value);
        }

        // 2. Texts: option label, graph subtitle, explanation (the host prefixes its name: "Branch: ...").
        public override string DisplayName => "Near owner";                 // <LABEL>
        public override int MenuOrder => 3;                                 // position in the choice (0, 1, 2 are taken)
        public override string Summary => $"within {Number(Distance)} px?";
        public override string Explanation => $"\"yes\" while the projectile is within {Number(Distance)} px of its owner, \"no\" further away.";

        // 3. Optional per-projectile state: static descriptors, owner = this instance (state-slots.md).
        //    public static readonly StateSlot<int> SeenSlot = new("Seen");
        //    public override IReadOnlyList<StateSlot> StateSlots => Slots;

        // 4. Previewer check: only through the facade, Terraria conventions (Y down, px/tick, ticks).
        public override bool Evaluate(IBehaviorProjectile projectile) =>
            Vector2.Distance(projectile.Center, projectile.OwnerCenter) <= Distance;   // needs using Microsoft.Xna.Framework

        // 5. The same check as generated C# (inside "if (...)"); valid in AI, OnTileCollide, OnHitNPC and OnKill.
        public override string GenerateExpression() =>
            $"Vector2.Distance({GeneratedCodeConstants.ProjectileCenter}, {GeneratedCodeConstants.ProjectileOwnerCenter}) <= {GeneratedCodeFormat.Float(Distance)}";
    }
}
```
Nothing else changes: tModLoader creates the template while the mod loads, the Branch choice lists it, the menu builds
its controls, the previewer and the generator call it. A condition with state writes it in both places the same way:
```csharp
// FirstTimesCondition (the real one)
public override bool Evaluate(IBehaviorProjectile projectile)
{
    int count = projectile.GetState(this, TimesReachedSlot);
    projectile.SetState(this, TimesReachedSlot, count + 1);
    return count < Times;
}
public override string GenerateExpression() => $"{StateField(TimesReachedSlot)}++ < {TimesText}";   // branch0Count++ < 3
```

Using conditions from code (hosts, tests, save/load):
```csharp
BranchNode branch = new BranchNode();                         // default: FirstTimesCondition
branch.Select<SpeedAtLeastCondition>().Speed = 6.5f;           // select + this branch's own instance
branch.ConditionKey = "ElapsedAtLeastCondition";               // by key (unknown keys normalize to the default)
BehaviorCondition active = branch.Condition;                  // == branch.ActiveCondition
branch.ConditionFor("FirstTimesCondition").Settings.TrySetValue("Times", 3, out string error);  // a non-selected one
BehaviorConditionLoader.Templates;                            // every registered template, menu order
```

## Why it works / undocumented details
- **Registration (ModType autoloading):** `BehaviorCondition : ModType`. tModLoader's `Mod.Autoload` creates one
  instance of every non-abstract `ILoadable` class with a parameterless constructor in the mod assembly, ordered by
  `Type.FullName` (`TmodRepo/.../ModLoader/Mod.Internals.cs`, `OrderBy(type => type.FullName, StringComparer.InvariantCulture)`),
  and calls `ILoadable.Load(mod)`: `Mod = mod; InitTemplateInstance(); Load(); Register();` (`ModType.cs`). The sealed
  `Register()` adds the template to `BehaviorConditionLoader`, which keeps them sorted by `MenuOrder`, then key (the
  load order is alphabetical, so without `MenuOrder` the menu order would follow the class names). `SetupContent` is
  sealed and only calls `SetStaticDefaults`, as for action blocks. `ZensLiveWorkshop.Unload` clears the loader.
- **Instances:** the template is never used for a branch. Each `BranchNode` keeps one instance per condition type it
  has shown (`ConditionFor(key)` = `template.CreateInstance()`: MemberwiseClone + its own `ParameterSet`), so every
  condition keeps its values when the user switches conditions and back. `CloneSettings` copies the instances (the
  config menu's draft); `CopyFrom` copies their values back into the **same** instances, so the previewer's state of
  projectiles in flight (keyed by the instance) survives Confirm.
- **Choice parameter:** the node's `Condition` setting is a `ChoiceParameter` (parameters.md) whose options are read
  from `BehaviorConditionLoader.Choices()` every time, so conditions registered after the static descriptor was created
  appear. It renders as the usual OptionToggle (130 px per option).
- **Keys (save/load, AI, localization later):**
  | What | Where | Example |
  |---|---|---|
  | Selected condition | the node's `Settings`, key `Condition` (property `ConditionKey`) | `"FirstTimesCondition"` |
  | A condition's values | `ConditionFor(key).Settings`, the condition's parameter keys | `Times = 3`, `Seconds = 1.5`, `Speed = 6.5` |
  Condition key = the class name (`ModType.Name`). Save format per branch (built 2026-11-14, project-save-load.md;
  `BranchNode.ConditionInstances` lists them, by key):
  `{ "Condition": "FirstTimesCondition", "Conditions": { "FirstTimesCondition": { "Times": 3 }, "SpeedAtLeastCondition": { "Speed": 6.5 } } }`
  (all instances, so switching after a load keeps the values). When other mods register conditions, store
  `FullName` (`Mod/Name`) instead; nothing does that yet. Never rename a condition class or a parameter key that
  shipped. Step 6's branch keys `Times` / `Seconds` / `Speed` moved from the node onto their conditions; the node's
  `Condition` value changed from the enum member name (`FirstTimes`) to the class name (`FirstTimesCondition`). Nothing
  was saved with the old keys (save/load doesn't exist yet).
- **State and field names:** a condition is an `IStateOwner`; its slots are keyed (condition instance, slot) in the
  previewer, and `BehaviorCodeGenerator` allocates them under the host node's name right after the node
  (`_state.Allocate(condition, flowNode.DisplayName)`), so the first-N counter is still `branch<n>Count`. Only the
  selected condition is allocated (the generated file has no fields for the others). `condition.GeneratedState` is set
  before `GenerateExpression()` is called, like `ActionBlock.GeneratedState`; `StateField(slot)` throws outside
  generation.
- **Time:** compare ticks, never seconds: `ElapsedAtLeastCondition.ThresholdTicks` (`round(Seconds * 60)`) against
  `IBehaviorProjectile.ElapsedTicks` / generated `ElapsedTicksExpression` (protected, on BehaviorCondition):
  `GeneratedCodeConstants.ElapsedTicksInAnyHook` (`(LifeTime - Projectile.timeLeft)`) in AI, OnTileCollide and OnHitNPC,
  `GeneratedCodeConstants.ElapsedTicksInOnKill` (`(LifeTime - timeLeft)`, OnKill's parameter) in OnKill, because
  `Projectile.Kill` zeroes `Projectile.timeLeft` before calling OnKill (the interpreter takes the age the same way,
  `RealProjectileFacade.MarkKilled`). BehaviorCodeGenerator sets `GeneratedElapsedTicks` per hook right before
  `GenerateExpression()` (2026-11-11, item stats step 3, tested in-game 2026-11-11: works). Never write the constant itself in a
  condition: use `ElapsedTicksExpression`. AI's `elapsedTicks` local is declared after the flow section.
- **Multiplayer:** conditions are evaluated in the hook their node is reached from; their state is Local by the same
  reasoning as the Branch counter (state-slots.md). A condition that reads something only the owner knows (cursor,
  random) must store the owner's decision in a Synced slot written with a statement, not inside the expression (the
  expression can't set `netUpdate`).
- **Config menu:** `FlowNodeConfigMenu` sees `FlowNode.ActiveCondition != null` and builds two stacked panels: the node's
  own settings (a fixed `OptionToggleHeight + SectionGap` high panel with the choice) and the selected condition's
  settings (fills the rest), rebuilt through `DeferredUIActions` when the choice changes. The explanation line updates
  on edits in either panel.

## Common mistakes (compile but fail in-game)
- Evaluate and GenerateExpression disagreeing (e.g. `>` vs `>=`, seconds vs ticks, a state write in only one): the
  exported weapon branches differently. Run `repeatcheck` (scratchpad) with a scenario using the condition.
- Keeping per-projectile state in a condition field: the instance is shared by every projectile of that branch.
  Declare a state slot.
- Using `elapsedTicks` or `oldVelocity` in the generated expression: neither exists in every hook.
- Writing a culture-dependent number (`$"{Speed}f"`): use `GeneratedCodeFormat.Float` / `ToString(CultureInfo.InvariantCulture)`.
- A condition class without a parameterless constructor (any visibility), abstract, or marked `[Autoload(false)]`:
  tModLoader doesn't autoload it (the filters in Mod.Internals.cs), so it never appears (no error).
- Two conditions sharing a class name in different namespaces: the second Register throws (same key) while loading.
- Headless tools (harnesses) see an empty loader: tModLoader isn't loading the mod. Register the templates by
  reflection (`BehaviorConditionLoader.Register` is internal), as the scratchpad harnesses do, or `BranchNode` throws
  "No condition with the key ...".

## Real examples in this repo
- Content/Behavior/Conditions/BehaviorCondition.cs, BehaviorConditionLoader.cs
- Content/Behavior/Conditions/FirstTimesCondition.cs (state slot), ElapsedAtLeastCondition.cs (ticks, DynamicMax),
  SpeedAtLeastCondition.cs (facade velocity)
- Content/Behavior/GraphNodes.cs (`BranchNode`: instances per key, Clone/CopyFrom; `FlowNode.ActiveCondition`)
- Content/Parameters/ChoiceParameter.cs; Content/UI/GraphView/FlowNodeConfigMenu.cs (two panels), FlowNodeText.cs
- Content/Behavior/BehaviorRunner.cs (`RunNode`: `Condition.Evaluate(projectile)`),
  Content/CodeGeneration/BehaviorCodeGenerator.cs (allocation, `GenerateExpression()`)
