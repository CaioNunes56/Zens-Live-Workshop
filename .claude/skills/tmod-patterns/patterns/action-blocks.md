# Pattern: Creating a new action block (instant / timed / impact)

Status: DRAFT
Verified on: not yet tested in-game as a pattern (written from the repo's working blocks; compiles on tModLoader TML_2026_08, 2026-10-22)

## Use when
Adding a new behaviour the modder can place on the timeline: one class in `Content/ActionBlocks/Blocks/`
that both simulates the behaviour in the previewer (`ExecuteBehavior`) and writes the equivalent tModLoader
code (`ToString`).

Pick the base class by *when* the block runs:

| Base class | `UseType` | Runs in the previewer | Generated code goes into |
|---|---|---|---|
| `InstantActionBlock` | `Instant` | once, the tick `TimeElapsed >= StartTime` | `AI()`, guarded by `elapsedTicks == start` (the block writes the guard) |
| `TimedActionBlock` | `Timed` | every tick from `StartTime` to `StartTime + Duration` | `AI()`, guarded by `elapsedTicks >= start && <= end` (the block writes the guard) |
| `ImpactActionBlock` | `Impact` | every time the projectile hits an edge of the previewer box | `OnTileCollide(Vector2 oldVelocity)`: see [action-blocks-impact.md](action-blocks-impact.md) |

## Don't use when
- The behaviour is a global projectile setting (gravity, drag, lifetime): those are `WorkshopValues` fields set by
  a control panel and emitted directly by `WeaponCompiler`, not blocks.
- A block needs a hook other than `AI()` / `OnTileCollide`: that is a **new block category** (see below) and the
  hook's signature must be checked in tModLoader source first.

## Code
```csharp
// Content/ActionBlocks/Blocks/<NAME>Block.cs  + <NAME>Block.png (16x16) in the SAME folder
using System.Text;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Previewer;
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

        // Previewer. Simulation convention: Y points UP (generated code: Y down, flip Y when writing it).
        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            projectile.CurrentVelocity *= 2f;                // <BEHAVIOUR>
        }

        // Options in the config menu. Write straight into this instance (the menu edits a clone).
        public override void BuildConfigSection(StackPanel section)
        {
            AddNoOptionsText(section);
        }

        // Generated code: the SAME behaviour, as statements indented with 3 tabs, ending in "\n".
        // Instant blocks: no time guard here, InstantActionBlock adds it on the timeline (other events run it bare).
        // Timed blocks override ToString() and write their own `elapsedTicks >= start && <= end` guard.
        protected override string ActionStatements() =>
            $"\t\t\t{WeaponCompiler.ProjectileVelocityVariable} *= 2f;\n";
    }
}
```

No registration call is needed: `ActionBlock` is a `ModTexturedType`, tModLoader autoloads every concrete
subclass and `SetupContent` calls `ActionBlockLoader.Register(this)`, which also loads the texture. The picker
(`ActionBlockLoader.GetTemplates()`) shows it automatically.

### Adding a new block category (like `ImpactActionBlock`)
1. `Content/ActionBlocks/ActionBlock.cs`: add a `BlockUseType` value and an abstract subclass that seals `UseType`.
2. Give it its `SupportedEvents` (Content/Behavior/GraphEventType.cs; a new event also needs a hook, see
   behavior-graph.md). The previewer and the compiler run actions per event from `WorkshopValues.Behavior`, so an
   action on a non-Spawn event never runs on the timeline (which would switch gravity/drag off while "active").
3. `Content/CodeGeneration/WeaponCompiler.cs`: emit the event's hook from `Behavior.ActionLinks(event)` (only when
   it has actions). Put the hook signature string in `GeneratedCodeConstants`.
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
- The previewer runs blocks on the shared instances in `WorkshopValues.SelectedActionBlocks`: keep per-projectile
  state on `SimulatorProjectile`, not on the block.
- `WeaponCompiler` writes `block.ToString()` verbatim. Timed/instant blocks write their own time guard; the
  compiler adds a separate `blockIsActiveThisFrame` check that turns off the default gravity/drag while any timed or
  instant block is in its window (mirrors `SimulatorProjectile.AI`, which skips gravity while a block is current).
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
- Float literals: use `CultureInfo.InvariantCulture` (see SpeedBlock.FloatLiteral). A pt-BR locale would write `1,5f`.
  Turn percentages into multipliers with `/ 100f`, not `* 0.01f` (0.01f is not exact in binary, so the product can print as a long literal; dividing gives the float nearest to the intended value).

## Common mistakes (compile but fail in-game)
- Changing `ExecuteBehavior` without the matching change in `ToString()` (or the reverse): the previewer lies.
- Forgetting the Y flip: the simulation's Y is up, Terraria's is down.
- Not overriding `ToString()`: the base prints `ActionBlock: <name>, ...` into the generated file.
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
- Content/CodeGeneration/WeaponCompiler.cs (GenerateProjectileCode, GenerateOnTileCollide)
