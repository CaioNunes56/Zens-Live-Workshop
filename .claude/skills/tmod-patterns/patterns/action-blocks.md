# Pattern: Creating a new action block (instant / timed / impact)

Status: DRAFT
Verified on: not yet tested in-game as a pattern (written from the repo's working blocks; compiles on tModLoader TML_2026_08, 2026-10-22)
Text re-checked against the current code on 2026-10-23 (Phase 0: shootSpeed, culture-safe numbers, single registration;
Phase 1 step 5: Y-down simulation, `ExecuteBehavior(IBehaviorProjectile)`; step 6: settings as parameters; step 9,
2026-10-24: each block declares its motion stage, motion-pipeline.md; 2026-11-12, Plans/NewBlocks.md steps 1-2: groups
Combat / Effects, GravityBlock, OrbitBlock = the first block with its own state slots).

## Use when
Adding a new behaviour the modder can place on the timeline: one class in `Content/ActionBlocks/Blocks/`
that both simulates the behaviour in the previewer (`ExecuteBehavior`) and writes the equivalent tModLoader
code (`ActionStatements()` for instant blocks, `ToString()` for timed and impact blocks).

Pick the base class by *when* the block runs:

| Base class | `UseType` | Runs in the previewer | Generated code | Guard written by |
|---|---|---|---|---|
| `InstantActionBlock` | `Instant` | once, on the tick `ElapsedTicks == StartTick` (on the timeline), or each time another event / chain reaches it | override `protected string ActionStatements()` (the `ToString()` is **sealed**) | the base class: `InstantActionBlock.TimelineGuard` (`elapsedTicks == start`) on the timeline, nothing elsewhere |
| `TimedActionBlock` | `Timed` | every tick from `StartTick` to `EndTick` (Spawn / timeline only) | override `ToString()` | the block itself, with `TimelineWindowGuard` (`elapsedTicks >= StartTick && <= EndTick`) |
| `ImpactActionBlock` | `Impact` | every time the projectile hits an edge of the previewer box | override `ToString()`: statements for `OnTileCollide(Vector2 oldVelocity)`, see [action-blocks-impact.md](action-blocks-impact.md) | none (the event is the guard) |

## Don't use when
- The behaviour is a global projectile setting (gravity, drag, lifetime): those are `WorkshopValues` fields set by
  a control panel and emitted directly by `WeaponCompiler`, not blocks.
- A block needs a hook other than `AI()` / `OnTileCollide`: that is a **new block category** (see below) and the
  hook's signature must be checked in tModLoader source first.

## Code
```csharp
// Content/ActionBlocks/Blocks/<NAME>Block.cs  + <NAME>Block.png (16x16) in the SAME folder
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior;              // IBehaviorProjectile
using ZensLiveWorkshop.Content.Behavior.Motion;       // MotionStage
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;            // FloatParameter, Parameter

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks   // must match the folder: the texture path comes from it
{
    internal class <NAME>Block : InstantActionBlock        // or TimedActionBlock / ImpactActionBlock
    {
        // Settings: each one declared ONCE (parameters.md). The config menu builds a control per parameter, Clone
        // copies the values, save/load / Tween / AI reach them by key. No settings = leave all of this out
        // (the menu shows "No options").
        private static readonly FloatParameter MultiplierParameter =
            new("Multiplier", "Multiplier", defaultValue: 2f, min: 0f, max: 5f) { StoredDecimals = 4 };   // <SETTING>
        private static readonly Parameter[] Declared = { MultiplierParameter };

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        // Key = property name. The setter normalizes (clamp + round), so previewer and codegen read the same number.
        public float Multiplier
        {
            get => Settings.Get(MultiplierParameter);
            set => Settings.Set(MultiplierParameter, value);
        }

        public override string InfoTag => "<one-line description shown in the config menu>";
        public override string BlockName => "<NAME> Block"; // picker hover text + config menu title

        // Where the velocity change goes in the per-tick motion pipeline (motion-pipeline.md). Leave it out (None) when
        // the block doesn't change the velocity (Sound, Transform, Teleport). Override = sets it (last word; an instant
        // override claims its tick: no gravity/drag/steering after it). Steering = adds to / blends it, after gravity.
        public override MotionStage MotionStage => MotionStage.Override;                              // <STAGE>

        // The block picker's section it is listed under (Content/ActionBlocks/BlockGroup.cs: Motion / Collision /
        // Appearance / Audio / Combat / Effects). Abstract: every block must say it. Not the same as the block category
        // (UseType).
        public override BlockGroup Group => BlockGroup.Motion;                                         // <GROUP>

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 1.5f;                                // default when picked (Timed: also Duration)
        }

        // Previewer: the same rule as the generated code, against the projectile facade, in Terraria's conventions
        // (Y down, px/tick): projectile.Velocity is Projectile.velocity, Center is Projectile.Center, etc. No Y flips.
        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            projectile.Velocity *= Multiplier;               // <BEHAVIOUR>
        }

        // No BuildConfigSection: the default builds the controls from DeclaredParameters.

        // Generated code: the SAME behaviour, as statements indented with 3 tabs, each ending in "\n".
        // Instant blocks: no time guard here. InstantActionBlock's sealed ToString() wraps this in TimelineGuard
        // (`if (elapsedTicks == <start tick>)`) for the timeline, and its sealed GenerateStatements(eventType)
        // returns it bare for other events, chains and delays. Setting values through Code(parameter): the literal, or
        // the automation lane's call when one is bound (automation-tracks.md).
        protected override string ActionStatements() =>
            $"\t\t\t{WeaponCompiler.ProjectileVelocityVariable} *= {Code(MultiplierParameter)};\n";
    }
}
```

Timed block (`TimedActionBlock`, Spawn only): override `ToString()` instead and start it with the base class's
window guard, so the previewer (`RunsOnTimelineTick`) and the generated code use the same ticks (FreezeBlock). A timed
Steering / Override block runs in its pipeline stage (after the timeline pass and the default forces), on exactly
those ticks; the generator moves its `ToString()` there, so write it the same way:
```csharp
public override MotionStage MotionStage => MotionStage.Override;   // Freeze: the last word, every tick of its window
// public override bool ReplacesDefaultForces => true;             // a Steering block that flies on its own (Recall)

public override string ToString()
{
    return TimelineWindowGuard   // "\t\t\tif (elapsedTicks >= StartTick && elapsedTicks <= EndTick)\n"
         + "\t\t\t{\n"
         + $"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = Vector2.Zero;\n"
         + "\t\t\t}\n";
}
```

Block with per-projectile state (OrbitBlock: angle, started flag, anchor; slots chosen by a setting): declare
`static readonly` slots, override `StateSlots`, use the facade in the previewer and `StateField` / `StateAssignment`
in the generated code (state-slots.md). `StateAssignment` returns a 3-tab statement: wrap it in
`GeneratedCodeFormat.Indent` once per extra nesting level (inside a timed block's `{ }`, inside an `if`):
```csharp
public static readonly StateSlot<int> HitsSlot = new("Hits");                 // <KEY>, initial value, StateSync
private static readonly StateSlot[] Slots = { HitsSlot };
public override IReadOnlyList<StateSlot> StateSlots => Slots;

public override void ExecuteBehavior(IBehaviorProjectile projectile) =>
    projectile.SetState(this, HitsSlot, projectile.GetState(this, HitsSlot) + 1);
protected override string ActionStatements() =>
    StateAssignment(HitsSlot, StateField(HitsSlot) + " + 1");                 // "\t\t\thitCounterBlock0Hits = hitCounterBlock0Hits + 1;\n"
```
A timed block that sets things up on its window's first tick keeps a "started" bool slot (OrbitBlock.StartedSlot): the
first tick of the window is the first run with it false, the same test both sides write (`if (!orbitBlock0Started)`).
A per-tick constant computed from settings (Orbit's angle step) is computed ONCE as a float in the block and written as
a literal (`GeneratedCodeFormat.Float`), so both sides add exactly the same number; for a negative constant write
`a - <Float(-x)>`, which is exactly `a + x` in IEEE floats.

A block that steers towards a target (Homing, Magnet, Orbit's Cursor centre) gets its point from
`TargetSelector.TryResolve` / `TargetSelector.Statements` and declares `StateSlots => TargetSelector.SlotsFor(kind)` and
`RequiredHelpers => TargetSelector.HelpersFor(kind)` (targets.md). `RequiredHelpers` (virtual, `GeneratedHelper`: key +
method source) is how any block asks for a method written once per generated file.

An instant block whose code depends on the hook it lands in (OnHitNPC's `target` / `damageDone`) overrides
`protected virtual string ActionStatements(GraphEventType eventType)` (default: `ActionStatements()`; the timeline passes
Spawn) and implements the abstract `ActionStatements()` as `ActionStatements(GraphEventType.Spawn)`. Enemy effects go
through `EnemyScope` (enemy-effects.md): Debuff, Lifesteal.

A block that holds the projectile still across ticks from an event (StickBlock) overrides `StartsMotionHold => true` and
writes the pipeline's hold slots (motion-pipeline.md, "Motion hold").

Every block on the timeline can repeat (timeline-repeat.md): its tick rules go through `TimelineSchedule` (never
`StartTick` / `EndTick` alone); a block where repeating makes no sense overrides `CanRepeatOnTimeline => false`.

A block that writes a shared owner's slot (GravityBlock: `MotionPipeline.GravityOnSlot`, owner
`MotionPipeline.DefaultForces`) uses the owner overloads: `projectile.GetState/SetState(MotionPipeline.DefaultForces,
MotionPipeline.GravityOnSlot, ...)` and `StateField(owner, slot)` / `StateAssignment(owner, slot, value)`; the generator
allocates that field only when a connected block needs it (motion-pipeline.md).

No registration call is needed: `ActionBlock` is a `ModTexturedType`, so tModLoader autoloads every concrete
subclass. ModType's `ILoadable.Load` calls `Load()` then `Register()`, and `ActionBlock.Register()` (sealed) calls
`ActionBlockLoader.Register(this)` once per class, which assigns `Type` (the list index) and loads the texture.
Later `Mod.SetupContent` calls `ActionBlock.SetupContent()` (sealed), which only calls `SetStaticDefaults()`, so put
template defaults (e.g. `StartTime`) there. The picker (`ActionBlockLoader.GetTemplates(group)`, one template per
class, under the block's `Group` header in `UI/BlockPicker/BlockGroupPicker`) shows it automatically; a group with no
blocks gets no header (`ActionBlockLoader.GroupsInUse`). A new group = a `BlockGroup` member (append it, members are
numbered 0.. in order) + its texts in `BlockGroupInfo.Label` / `Description`. Groups today: Motion, Collision,
Appearance, Audio, Combat, Effects (Combat and Effects added empty on 2026-11-12 for the coming Debuff / Lifesteal / Push
and Particles / Screen shake blocks; they show no header until a block uses them).

### Adding a new block category (like `ImpactActionBlock`)
1. `Content/ActionBlocks/ActionBlock.cs`: add a `BlockUseType` value and an abstract subclass that seals `UseType`.
2. Give it its `SupportedEvents` (Content/Behavior/GraphEventType.cs; a new event also needs a hook, see
   behavior-graph.md). The previewer and the compiler run actions per event from `WorkshopValues.Behavior`, so an
   action on a non-Spawn event never runs on the timeline.
3. `Content/CodeGeneration/WeaponCompiler.cs` (`GenerateProjectileCode`): emit the event's hook through
   `BehaviorCodeGenerator` (`behavior.GenerateEventMethod(signature, eventType)`, which writes nothing when the event
   has no links; OnTileCollide has its own `GenerateOnTileCollide` for the return-value votes). Put the hook
   signature string in `GeneratedCodeConstants`.
4. UI: `ActionBlockButton.BorderColorFor` (border colour), where it is shown (timed/instant: a lane marker in
   `TimelineBlockSlider.RefreshKnobs`; not time-based: skip it in `BehaviorTimelineView.Rebuild` and show it
   elsewhere, like the impact strip), `ActionBlockConfigMenu.BuildTimingSection` (hide the timing sliders if it
   isn't time-based).

## Why it works / undocumented details
- `ActionBlock.Texture` (from `ModTexturedType`) is built from the namespace + class name, so the `.png` must sit
  next to the `.cs` and the namespace must match the folder. A missing texture silently falls back to
  `Assets/Textures/DefaultIcon` (ActionBlockLoader.Register).
- `ActionBlockLoader.CreateFreshInstance` uses `Clone()`: MemberwiseClone plus a copy of `Settings` (the parameter
  values), so the clone's settings are independent. Override `OnCloned` only for other mutable reference-type fields.
- Placed blocks live in the behaviour graph `WorkshopValues.Behavior` (each wrapped in an `ActionNode`, see
  behavior-graph.md); there is no separate block list. The previewer runs them on these shared instances: never keep
  per-projectile state in a block field; declare a state slot (state-slots.md).
- `ExecuteBehavior` only sees `IBehaviorProjectile` (Content/Behavior, see
  [projectile-facade.md](projectile-facade.md)): Velocity, Center, OwnerCenter, ImpactOldVelocity, ElapsedTicks /
  ElapsedSeconds, RotationFollowsMotion, MoveBy, SwitchSprite, Kill, GetState / SetState. Everything is Y down, px/tick, as in Terraria, so the previewer
  logic and the generated code use the same numbers. A block that needs more adds a member to the facade (with its
  Terraria meaning) and implements it in `SimulatorProjectile`; never cast to `SimulatorProjectile`.
- Directions the user enters with a `CircularSlider` are counter-clockwise (Y up, as seen on screen). Declare them
  as a `DirectionParameter` and compute the vector once with `directionParameter.ToScreenVector(radians, length)`
  (rounds each component, then `UserDirection.ToScreen`); use that one vector in both `ExecuteBehavior` and the
  generated code (SpeedBlock.GetVelocity, TeleportBlock.GetOffset).
- Code generation (`WeaponCompiler.GenerateProjectileCode` + `BehaviorCodeGenerator` + `MotionPipelineCodeGenerator`):
  `BehaviorCodeGenerator.TimelineActionCode(block)` writes each timeline (Spawn) action: instant blocks get
  `TimelineGuard` with `ActionStatements()` and whatever is chained after them nested inside; timed blocks get their
  `ToString()`. The timeline pass writes the instant actions and the timed actions outside the motion stages; timed
  Steering / Override actions are written in their stage, after the default forces (motion-pipeline.md). On other
  events, chains and delays the generator calls `ActionBlock.GenerateStatements(eventType)`: `ActionStatements()` for
  instant blocks, `ToString()` (the default) for impact blocks; in AI() an instant override (Speed) is followed by
  `velocitySet = true;` (`MotionPipeline.ClaimsVelocity`), the runner's `BehaviorRunner.RunAction` records the same claim.
- **Motion stage** (`ActionBlock.MotionStage`, motion-pipeline.md): `None` (default: doesn't change the velocity; gravity
  and drag still apply on its tick: Sound, Transform, Teleport), `DefaultForces` (changes gravity/drag themselves:
  writes `MotionPipeline.GravityOnSlot`: GravityBlock), `Steering` (adds/blends: Recall), `Override` (sets:
  Speed, Freeze, Orbit), `Collision` (sealed for impact blocks: Bounce). `ReplacesDefaultForces` (default: Override blocks)
  turns gravity and drag off on the ticks the block runs; Recall sets it to keep its old "flies on its own" feel.
  A block's stage applies on exactly the ticks it runs (`TickRule`): an instant block at 0.333 s (tick 19.98) runs and
  owns tick 19, both sides.
- Options: declared parameters (see [parameters.md](parameters.md) for the types): `FloatParameter` (slider; set
  `StoredDecimals` so the stored value is rounded and the previewer and generated code see the same number,
  `DisplayDecimals` for the slider text), `IntParameter`, `BoolParameter` (checkbox), `OptionParameter<TEnum>` (a
  mode: option buttons, optional per-option description line), `DirectionParameter` (dial). Mode-dependent settings
  get `VisibleWhen = ModeParameter.IsAnyOf(...)`: the menu shows/hides them when the mode changes (Speed, Teleport).
  The default `BuildConfigSection` lays them out in declaration order. To react to an edit (e.g. play the
  sound), override it and subscribe: `BuildParameterControls(section).UserChanged += ...`; to mix standard and custom
  controls, build the section with `ParameterControls.Create` per parameter (SoundBlock, parameters.md).
  Options too big for the config menu (e.g. a list + the sprite cutter) declare a `CustomParameter<T>`, override
  `BuildConfigSection(StackPanel, IPopupHost)` and open a popup with `popupHost.ShowPopup(content)` (WorkshopWindow
  stacks it above the menu and closes it with the menu); see TransformBlock. Custom layouts of standard controls
  (side by side in a `Row`) use `ParameterControls.Create(parameter, settings)` per parameter, like the impact
  trigger-limit row (ActionBlockConfigMenu.BuildTriggerLimitRow).
- A setting's value in generated code always goes through `Code(parameter)` (or `Code(parameter, literal, derived)`
  for a value derived from it: radians, ticks, a percentage as a multiplier; `CommentValue` in comments;
  `IsAutomatedInCode` where the code's shape depends on the value), so an automation lane works in the export too and
  a block without one writes exactly the old literal (automation-tracks.md). A numeric setting whose value changes the
  code's shape opts out with `Automatable = false`.
- Numbers in generated code are never interpolated with the current culture (a pt-BR locale writes `1,5f`, which
  doesn't compile). Float literals: `GeneratedCodeFormat.Float(value)` (invariant, shortest round-trip form, `f`
  suffix, never `-0f`); don't write a private copy in the block. Ints such as tick counts:
  `value.ToString(CultureInfo.InvariantCulture)`.
  Turn percentages into multipliers with `/ 100f`, not `* 0.01f` (0.01f is not exact in binary, so the product can print as a long literal; dividing gives the float nearest to the intended value).

- Saved with the project (project-save-load.md): a block is saved by `ActionBlock.Key` (its class name, never the
  load-order `Type`) and recreated by `ActionBlockLoader.TryCreate(key)`; its Settings by key (nothing to add for a new
  parameter); outside Settings only StartTime, Duration (timed) and DisplayColor are saved. Keep every user-set value in
  a parameter, or add it to ProjectWriter.WriteNode / ProjectReader.ReadNode. Never rename a block class that shipped
  without a ProjectMigrations step.

## Common mistakes (compile but fail in-game)
- Hand-building sliders/checkboxes in `BuildConfigSection` or keeping a setting in a plain auto-property: the menu,
  Clone and save/load/Tween/AI by key then miss it, and rounding drifts between previewer and codegen. Declare it.
- A `VisibleWhen` that refers to the mode parameter declared below it: the block's static initializer throws. Declare
  the option first (parameters.md).
- Changing `ExecuteBehavior` without the matching change in the generated code (`ActionStatements()` /
  `ToString()`), or the reverse: the previewer lies.
- A block that changes the velocity but keeps `MotionStage.None`: gravity and drag still apply after it on its tick,
  and a Freeze no longer has the last word over it. Declare its stage.
- Flipping Y in a block: the simulation is already Y down like Terraria. The only conversion is a user-entered
  counter-clockwise direction (`UserDirection.ToScreen`), done once where the vector is computed, not in
  `ExecuteBehavior` and again in the generated code.
- Casting the `IBehaviorProjectile` to `SimulatorProjectile`: works in the menu previewer, breaks once a real
  projectile implements the facade.
- Calling `Dust.NewDust*`, `Main.instance.CameraModifiers` or other world members straight from `ExecuteBehavior`: go
  through `projectile.World` (behavior-world.md), or the menu previewer shows nothing and the arena camera swallows shakes.
- Generated statements declaring a local without their own `{ }` scope: two copies of the block reached in the same
  hook then declare it twice (compile error in the user's mod). Wrap the statements in a block (Particles: inside
  `if (!Main.dedServ) { ... }`).
- Timed / impact block not overriding `ToString()`: the base prints `ActionBlock: <name>, ...` into the generated
  file. (Instant blocks can't: their `ToString()` is sealed; they implement `ActionStatements()`.)
- Instant block writing its own `elapsedTicks` guard in `ActionStatements()`: it is then guarded twice on the
  timeline and wrongly time-gated on other events.
- Registering the block by hand (or from `SetupContent`): it ends up in `ActionBlockLoader` twice.
- Namespace not matching the folder: the block shows the default icon.

## Real examples in this repo
- Content/ActionBlocks/ActionBlock.cs (base classes, BlockUseType)
- Content/ActionBlocks/ActionBlockLoader.cs (registration + textures, CreateFreshInstance)
- Content/ActionBlocks/Blocks/SpeedBlock.cs (instant Override; mode option + visibility rules + DirectionParameter)
- Content/ActionBlocks/Blocks/RecallBlock.cs (timed Steering that ReplacesDefaultForces; float + bool parameters)
- Content/ActionBlocks/Blocks/FreezeBlock.cs (timed Override)
- Content/ActionBlocks/Blocks/TransformBlock.cs (instant; CustomParameter + own UI opening a popup through `IPopupHost`; its generated
  code calls a method the code generator writes, using an index the generator assigns before `ToString`)
- Content/ActionBlocks/Blocks/BounceBlock.cs (impact, one FloatParameter)
- Content/ActionBlocks/Blocks/SoundBlock.cs (instant, widens SupportedEvents to all events, RequiredUsings, plays on every edit; a user sound file exported with the mod: audio-files.md)
- Content/ActionBlocks/Blocks/TeleportBlock.cs (instant, written against the current `ActionStatements()` API)
- Content/ActionBlocks/Blocks/GravityBlock.cs (instant DefaultForces; narrows `SupportedEvents` to Timeline + On impact;
  writes the shared `MotionPipeline.GravityOnSlot`, Toggle reads it first)
- Content/ActionBlocks/Blocks/OrbitBlock.cs (timed Override with its own state slots, slot list depending on a setting,
  first-tick setup through a "started" slot, nested `StateAssignment` with `GeneratedCodeFormat.Indent`)
- Content/ActionBlocks/Blocks/ParticlesBlock.cs, ScreenShakeBlock.cs (Effects group, instant, all four events; act on
  the world through `projectile.World` (behavior-world.md), random only in visuals, generated code inside
  `if (!Main.dedServ)` with its own scoped locals; Particles: a `Dropdown` option whose member names are `DustID` field
  names, and a `VisibleWhen` reading a float parameter)
- Content/ActionBlocks/Blocks/SplashBurstBlock.cs (Combat; the shared splash rule; with a timeline repeat it pulses, which
  replaced the Damage Pulse Block on 2026-11-13; the removed Damage Pulse was
  a timed block that acts every N ticks of its window through a "next tick" state slot)
- Content/ActionBlocks/Blocks/DebuffBlock.cs, LifestealBlock.cs, PushBlock.cs (Combat group, On hit NPC first, `ActionStatements(eventType)`,
  EnemyScope's shared parameters appended to their own)
- Content/ActionBlocks/Blocks/SpinBlock.cs (instant, stage None, writes the facade's `Spin`; generated code depends on the
  physics mode: a comment in Simple physics, where the `_spin` field doesn't exist)
- Content/ActionBlocks/Blocks/WaveBlock.cs (2026-11-14; Effects, instant, all four events; an `IChildSpawner`: spawns a
  child projectile through `World.SpawnChild` on the owner's machine (child-projectiles.md); builds its own config
  section from `ParameterControls.Create` per visible parameter plus custom sprite rows, rebuilt through
  `DeferredUIActions` when "Deals damage" shows or hides the percents; parameters opted out of automation where the
  export has no ai slot left; the sprite choice is the shared `UI/SpritePicker/SpriteChoice.Open`, also used by Transform)
- Content/ActionBlocks/Blocks/FollowCursorBlock.cs (timed Override with a window end moment: `HasWindowEnd`,
  `OnWindowEnd`, `WindowEndStatements`; slots depending on two settings; shares OrbitBlock's `AngleStep` / `AngleStepTerm`)
- Content/ActionBlocks/Blocks/HomingBlock.cs, MagnetBlock.cs (timed Steering with a target from TargetSelector;
  Homing's `ReplacesDefaultForces` reads a setting; option descriptions tell that "Nearest enemy" needs the arena)
- Content/CodeGeneration/WeaponCompiler.cs (GenerateProjectileCode), BehaviorCodeGenerator.cs (TimelineActionCode,
  GenerateOnTileCollide, GenerateEventMethod), GeneratedCodeFormat.cs (Float)
