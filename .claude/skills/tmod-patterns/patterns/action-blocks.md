# Pattern: Creating a new action block (instant / timed / impact)

Status: DRAFT
Verified on: not yet tested in-game as a pattern (written from the repo's working blocks; compiles on tModLoader TML_2026_08, 2026-10-22)
Text re-checked against the current code on 2026-10-23 (Phase 0: shootSpeed, culture-safe numbers, single registration;
Phase 1 step 5: Y-down simulation, `ExecuteBehavior(IBehaviorProjectile)`).

## Use when
Adding a new behaviour the modder can place on the timeline: one class in `Content/ActionBlocks/Blocks/`
that both simulates the behaviour in the previewer (`ExecuteBehavior`) and writes the equivalent tModLoader
code (`ActionStatements()` for instant blocks, `ToString()` for timed and impact blocks).

Pick the base class by *when* the block runs:

| Base class | `UseType` | Runs in the previewer | Generated code | Guard written by |
|---|---|---|---|---|
| `InstantActionBlock` | `Instant` | once, the first tick `ElapsedSeconds >= StartTime` (on the timeline), or each time another event / chain reaches it | override `protected string ActionStatements()` (the `ToString()` is **sealed**) | the base class: `InstantActionBlock.TimelineGuard` (`elapsedTicks == start`) on the timeline, nothing elsewhere |
| `TimedActionBlock` | `Timed` | every tick from `StartTime` to `StartTime + Duration` (Spawn / timeline only) | override `ToString()` | the block itself: `elapsedTicks >= start && <= end` |
| `ImpactActionBlock` | `Impact` | every time the projectile hits an edge of the previewer box | override `ToString()`: statements for `OnTileCollide(Vector2 oldVelocity)`, see [action-blocks-impact.md](action-blocks-impact.md) | none (the event is the guard) |

## Don't use when
- The behaviour is a global projectile setting (gravity, drag, lifetime): those are `WorkshopValues` fields set by
  a control panel and emitted directly by `WeaponCompiler`, not blocks.
- A block needs a hook other than `AI()` / `OnTileCollide`: that is a **new block category** (see below) and the
  hook's signature must be checked in tModLoader source first.

## Code
```csharp
// Content/ActionBlocks/Blocks/<NAME>Block.cs  + <NAME>Block.png (16x16) in the SAME folder
using System.Text;
using ZensLiveWorkshop.Content.Behavior;              // IBehaviorProjectile
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks   // must match the folder: the texture path comes from it
{
    internal class <NAME>Block : InstantActionBlock        // or TimedActionBlock / ImpactActionBlock
    {
        public override string InfoTag => "<one-line description shown in the config menu>";
        public override string BlockName => "<NAME> Block"; // picker hover text + config menu title

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 1.5f;                                // default when picked (Timed: also Duration)
        }

        // Previewer: the same rule as the generated code, against the projectile facade, in Terraria's conventions
        // (Y down, px/tick): projectile.Velocity is Projectile.velocity, Center is Projectile.Center, etc. No Y flips.
        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            projectile.Velocity *= 2f;                       // <BEHAVIOUR>
        }

        // Options in the config menu. Write straight into this instance (the menu edits a clone).
        public override void BuildConfigSection(StackPanel section)
        {
            AddNoOptionsText(section);
        }

        // Generated code: the SAME behaviour, as statements indented with 3 tabs, each ending in "\n".
        // Instant blocks: no time guard here. InstantActionBlock's sealed ToString() wraps this in TimelineGuard
        // (`if (elapsedTicks == <start tick>)`) for the timeline, and its sealed GenerateStatements(eventType)
        // returns it bare for other events, chains and delays. Numbers through GeneratedCodeFormat.Float.
        protected override string ActionStatements() =>
            $"\t\t\t{WeaponCompiler.ProjectileVelocityVariable} *= {GeneratedCodeFormat.Float(2f)};\n";
    }
}
```

Timed block (`TimedActionBlock`, Spawn only): override `ToString()` instead and write the window guard yourself,
with invariant tick numbers (FreezeBlock):
```csharp
public override string ToString()
{
    string startTick = ((int)(StartTime * WeaponCompiler.TicksPerSecond)).ToString(CultureInfo.InvariantCulture);
    string endTick = ((int)((StartTime + Duration) * WeaponCompiler.TicksPerSecond)).ToString(CultureInfo.InvariantCulture);
    return $"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} >= {startTick} && {WeaponCompiler.ElapsedTimeVariable} <= {endTick})\n\t\t\t{{\n"
         + $"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = Vector2.Zero;\n"
         + "\t\t\t}\n";
}
```

No registration call is needed: `ActionBlock` is a `ModTexturedType`, so tModLoader autoloads every concrete
subclass. ModType's `ILoadable.Load` calls `Load()` then `Register()`, and `ActionBlock.Register()` (sealed) calls
`ActionBlockLoader.Register(this)` once per class, which assigns `Type` (the list index) and loads the texture.
Later `Mod.SetupContent` calls `ActionBlock.SetupContent()` (sealed), which only calls `SetStaticDefaults()`, so put
template defaults (e.g. `StartTime`) there. The picker (`ActionBlockLoader.GetTemplates()`, one template per class)
shows it automatically.

### Adding a new block category (like `ImpactActionBlock`)
1. `Content/ActionBlocks/ActionBlock.cs`: add a `BlockUseType` value and an abstract subclass that seals `UseType`.
2. Give it its `SupportedEvents` (Content/Behavior/GraphEventType.cs; a new event also needs a hook, see
   behavior-graph.md). The previewer and the compiler run actions per event from `WorkshopValues.Behavior`, so an
   action on a non-Spawn event never runs on the timeline (which would switch gravity/drag off while "active").
3. `Content/CodeGeneration/WeaponCompiler.cs` (`GenerateProjectileCode`): emit the event's hook through
   `BehaviorCodeGenerator` (`behavior.GenerateEventMethod(signature, eventType)`, which writes nothing when the event
   has no links; OnTileCollide has its own `GenerateOnTileCollide` for the return-value votes). Put the hook
   signature string in `GeneratedCodeConstants`.
4. UI: `ActionBlockButton.BorderColorFor` (border colour), where it is shown (timed/instant: a lane marker in
   `TimelineBlockSlider.RefreshKnobs`; not time-based: skip it in `TimelineControlPanel.RebuildLanes` and show it
   elsewhere, like the impact strip), `ActionBlockConfigMenu.BuildTimingSection` (hide the timing sliders if it
   isn't time-based).

## Why it works / undocumented details
- `ActionBlock.Texture` (from `ModTexturedType`) is built from the namespace + class name, so the `.png` must sit
  next to the `.cs` and the namespace must match the folder. A missing texture silently falls back to
  `Assets/Textures/DefaultIcon` (ActionBlockLoader.Register).
- `ActionBlockLoader.CreateFreshInstance` uses `Clone()` (MemberwiseClone), so config properties are copied
  automatically. Override `OnCloned` only for mutable reference-type fields.
- Placed blocks live in the behaviour graph `WorkshopValues.Behavior` (each wrapped in an `ActionNode`, see
  behavior-graph.md); there is no separate block list. The previewer runs them on these shared instances: keep
  per-projectile state on `SimulatorProjectile`, not on the block.
- `ExecuteBehavior` only sees `IBehaviorProjectile` (Content/Behavior, see
  [projectile-facade.md](projectile-facade.md)): Velocity, Center, OwnerCenter, ImpactOldVelocity, ElapsedSeconds,
  RotationFollowsMotion, MoveBy, SwitchSprite, Kill. Everything is Y down, px/tick, as in Terraria, so the previewer
  logic and the generated code use the same numbers. A block that needs more adds a member to the facade (with its
  Terraria meaning) and implements it in `SimulatorProjectile`; never cast to `SimulatorProjectile`.
- Directions the user enters with a `CircularSlider` are counter-clockwise (Y up, as seen on screen). Convert them
  once when the block computes its vector, with `UserDirection.ToScreen` (Content/Workshop/UserDirection.cs), and
  use that one vector in both `ExecuteBehavior` and the generated code (SpeedBlock.GetVelocity,
  TeleportBlock.GetOffset). Round before converting, as those do.
- Code generation (`WeaponCompiler.GenerateProjectileCode` + `BehaviorCodeGenerator`): for each timeline (Spawn)
  action, `WeaponCompiler` first writes a `blockIsActiveThisFrame` window check that turns off the default
  gravity/drag (mirrors `SimulatorProjectile.AI`, which skips them while a block is current), then
  `BehaviorCodeGenerator.TimelineActionCode(block)`: instant blocks get `TimelineGuard` with `ActionStatements()` and
  whatever is chained after them nested inside; timed blocks get their `ToString()`. On other events, chains and
  delays the generator calls `ActionBlock.GenerateStatements(eventType)`: `ActionStatements()` for instant blocks,
  `ToString()` (the default) for impact blocks.
- `InstantActionBlock.TimelineGuard` truncates the start tick (`(int)(StartTime * 60)`), while the
  `blockIsActiveThisFrame` window in `WeaponCompiler` is written as the unrounded `StartTime * 60` (a double literal).
- Options: a public property with a constant default, edited in `BuildConfigSection` with `LinearSlider`
  (`new LinearSlider(0f, 0f, min, max, label)`, set `Value`, subscribe `ValueChanged`, `Decimals = 0` for whole
  numbers). Round the value when storing it so the previewer and generated code see the same number.
  Booleans: `Checkbox` (Content/UI/Components/Checkbox.cs: `new Checkbox(label, isChecked)` + `CheckedChanged`).
  Put related controls side by side in a `Row` (Row only sets Left/Width, so a child's Top still applies).
  Options too big for the config menu (e.g. a list + the sprite cutter) override
  `BuildConfigSection(StackPanel, IPopupHost)` and open a popup with `popupHost.ShowPopup(content)` (WorkshopWindow
  stacks it above the menu and closes it with the menu); see TransformBlock.
  Clone/CreateFreshInstance copy it automatically (MemberwiseClone). Examples: SpeedBlock, BounceBlock, and the
  impact trigger-limit row (ActionBlockConfigMenu.BuildTriggerLimitRow).
- Numbers in generated code are never interpolated with the current culture (a pt-BR locale writes `1,5f`, which
  doesn't compile). Float literals: `GeneratedCodeFormat.Float(value)` (invariant, shortest round-trip form, `f`
  suffix, never `-0f`); don't write a private copy in the block. Ints such as tick counts:
  `value.ToString(CultureInfo.InvariantCulture)`.
  Turn percentages into multipliers with `/ 100f`, not `* 0.01f` (0.01f is not exact in binary, so the product can print as a long literal; dividing gives the float nearest to the intended value).

## Common mistakes (compile but fail in-game)
- Changing `ExecuteBehavior` without the matching change in the generated code (`ActionStatements()` /
  `ToString()`), or the reverse: the previewer lies.
- Flipping Y in a block: the simulation is already Y down like Terraria. The only conversion is a user-entered
  counter-clockwise direction (`UserDirection.ToScreen`), done once where the vector is computed, not in
  `ExecuteBehavior` and again in the generated code.
- Casting the `IBehaviorProjectile` to `SimulatorProjectile`: works in the menu previewer, breaks once a real
  projectile implements the facade.
- Timed / impact block not overriding `ToString()`: the base prints `ActionBlock: <name>, ...` into the generated
  file. (Instant blocks can't: their `ToString()` is sealed; they implement `ActionStatements()`.)
- Instant block writing its own `elapsedTicks` guard in `ActionStatements()`: it is then guarded twice on the
  timeline and wrongly time-gated on other events.
- Registering the block by hand (or from `SetupContent`): it ends up in `ActionBlockLoader` twice.
- Namespace not matching the folder: the block shows the default icon.

## Real examples in this repo
- Content/ActionBlocks/ActionBlock.cs (base classes, BlockUseType)
- Content/ActionBlocks/ActionBlockLoader.cs (registration + textures, CreateFreshInstance)
- Content/ActionBlocks/Blocks/SpeedBlock.cs (instant, with options)
- Content/ActionBlocks/Blocks/FreezeBlock.cs (timed)
- Content/ActionBlocks/Blocks/TransformBlock.cs (instant; options open a popup through `IPopupHost`; its generated
  code calls a method the code generator writes, using an index the generator assigns before `ToString`)
- Content/ActionBlocks/Blocks/BounceBlock.cs (impact, with a slider option)
- Content/ActionBlocks/Blocks/SoundBlock.cs (instant, widens SupportedEvents to all events, RequiredUsings)
- Content/ActionBlocks/Blocks/TeleportBlock.cs (instant, written against the current `ActionStatements()` API)
- Content/CodeGeneration/WeaponCompiler.cs (GenerateProjectileCode), BehaviorCodeGenerator.cs (TimelineActionCode,
  GenerateOnTileCollide, GenerateEventMethod), GeneratedCodeFormat.cs (Float)
