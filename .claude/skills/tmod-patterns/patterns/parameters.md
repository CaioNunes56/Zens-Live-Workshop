# Pattern: Settings as parameters (blocks, flow nodes, trigger limits)

Status: DRAFT
Verified on: not yet tested in-game. Compiles on tModLoader TML_2026_08 (2026-10-23). Checked headless: generated
code byte-identical to the hand-written settings (en-US and pt-BR, values set through the properties and by key),
previewer trace identical, and 158 checks of the mechanics (scratchpad `paramtest`, see "Checking" below). The config
menus built from parameters have NOT been looked at in-game yet. Step 8 (2026-10-24): `ChoiceParameter`, the Branch
conditions' settings on the conditions, the Repeat node (196 paramtest checks).
2026-11-18: standard "one source per setting" (the user, pre-release review finding F1: the Motion panel's sliders had
their own copies of the ranges, so raising Launch Spin's max in `MotionSettings` didn't reach the slider). Section
"One source per setting" below; the Motion panel now builds its sliders through `ParameterControls`. Not tested
in-game yet.

## Use when
Something the modder configures has settings: an action block's options, a flow node's numbers, a link's trigger
limit, and later weapon stats, physics, class profiles, conditions. Declare each setting once as a parameter; the
config menu, cloning, and access by key (save/load, Tween, AI tuning, undo) all come from that declaration.

## Don't use when
- State that changes while the projectile flies (counters, timers, targets): that is per-projectile state on
  `SimulatorProjectile` / generated fields (behavior-graph.md; state slots are step 7 of ARCHITECTURE_REVIEW.md).
- Values the code generator computes (`TransformBlock.ExportSpriteIndex`): plain properties.
- The timeline timing (`ActionBlock.StartTime`, `TimedActionBlock.Duration`) and `DisplayColor`: still plain
  properties with the menu's own coupled start/end sliders (not parameters yet; see "Not covered").

## Code
```csharp
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Parameters;

internal class TeleportBlock : InstantActionBlock
{
    public enum TeleportMode { BlinkForward, ByOffset, ToOwner }   // member names = stable stored values

    // 1. Descriptors: static readonly, in menu order. The option comes FIRST: the VisibleWhen rules below call
    //    ModeParameter.IsAnyOf(...) while the static fields initialize (in textual order).
    private static readonly OptionParameter<TeleportMode> ModeParameter =
        new("Mode", "Mode", TeleportMode.BlinkForward, "Blink forward", "By offset", "To owner")   // one label per member
        {
            OptionWidth = 125f,                                                        // the narrowest one button may be: options widen to fit their labels (ui-text-fit.md)
            OptionDescriptions = new[] { "Jumps ahead along its direction of travel", null, "Jumps to the center of the player" },
        };

    private static readonly FloatParameter DistanceParameter =
        new("Distance", "Distance (pixels)", defaultValue: 80f, min: 0f, max: 400f)
        {
            StoredDecimals = 0,          // rounding applied when stored: previewer and codegen read the same number
            DisplayDecimals = 0,         // slider text only
            VisibleWhen = ModeParameter.IsAnyOf(TeleportMode.BlinkForward, TeleportMode.ByOffset),
        };

    private static readonly DirectionParameter DirectionRadiansParameter =
        new("DirectionRadians", "Direction", defaultRadians: 0f) { VisibleWhen = ModeParameter.IsAnyOf(TeleportMode.ByOffset) };

    private static readonly Parameter[] Declared = { ModeParameter, DistanceParameter, DirectionRadiansParameter };

    // 2. Hand them to the base class.
    protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

    // 3. Properties backed by the block's Settings: ExecuteBehavior and the generated code read these as before.
    //    Key = the property name.
    public float Distance
    {
        get => Settings.Get(DistanceParameter);
        set => Settings.Set(DistanceParameter, value);              // normalized: clamped + rounded
    }
    // ... Mode, DirectionRadians the same way

    // User direction -> Y-down vector, rounded the same way everywhere (no private Round/UserDirection copy).
    private Vector2 GetOffset() => DirectionRadiansParameter.ToScreenVector(DirectionRadians, Distance);

    // 4. No BuildConfigSection: ActionBlock's default builds one control per visible parameter (ParameterEditor).
}
```

Flow nodes and conditions declare the same way (`protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;`
on `FlowNode` / `BehaviorCondition`, conditions.md); `TriggerLimit` keeps its descriptors `public static` so the config menu's side-by-side row can call
`ParameterControls.Create(TriggerLimit.MaxTriggersParameter, limit.Settings)`.

Generic access (any `IConfigurable`: ActionBlock, FlowNode, TriggerLimit):
```csharp
ParameterSet settings = block.Settings;
foreach (Parameter p in settings.Parameters) { p.Key; p.Label; settings.GetValue(p); settings.IsVisible(p); }
if (!settings.TrySetValue("Distance", 120.0, out string error)) Log(error);   // double/int/string/enum name accepted
settings.Changed += change => undo.Push(change);   // change.Set, .Parameter, .OldValue, .NewValue
ParameterSet draft = settings.Clone();             // values only, no subscribers
settings.CopyFrom(draft);                          // same declaration only; raises Changed per differing value
```

Reacting to edits in the menu (e.g. play the chosen sound):
```csharp
public override void BuildConfigSection(StackPanel section)
{
    BuildParameterControls(section).UserChanged += parameter => ExecuteBehavior(null);
}
```

Standard controls next to a custom one (SoundBlock: source toggle + vanilla options or a file stepper). The
`ParameterEditor` owns its whole panel, so build the section yourself with `ParameterControls.Create(parameter,
Settings, userChanged)` per parameter and rebuild it through `DeferredUIActions.Enqueue` when a change alters the layout
(`section.Clear()`, build, `section.Activate()`, `section.Recalculate()`), as the editor does.

Custom UI (TransformBlock): declare a `CustomParameter<T>` for values without a standard control (it still gets a
key, copying and set-by-key) and override `BuildConfigSection(StackPanel, IPopupHost)` as before, writing through the
properties. Reuse `ParameterControls.DialRadius` / `DialLabelSpace` and `ParameterEditor.ControlGap` / `NoteTextScale`
so custom sections look like generated ones.

## Types (Content/Parameters/)
| Parameter | Value | Normalization (every write) | Control (UI.Components.ParameterControls) |
|---|---|---|---|
| `FloatParameter(key, label, default, min, max)` | float | NaN/inf -> default; clamp [Min, Max]; round to `StoredDecimals` (-0 -> 0) | `LinearSlider` (`DisplayDecimals`) |
| `IntParameter(key, label, default, min, max)` | int | clamp; fractional input rounded | `Control = IntControl.Slider` (default): `LinearSlider` with 0 decimals; `Stepper`: `IntStepper`; `Field`: `NumberField` typed box (ui-text-input.md); `Coins`: `CoinPriceField` (a copper amount as p/g/s/c boxes) |
| `BoolParameter(key, label, default)` | bool | - ("true"/"false" text accepted) | `Checkbox` |
| `OptionParameter<TEnum>(key, label, default, labels...)` | enum | undefined -> default; name (any case) or member number accepted | `OptionToggle` (`OptionWidth` = minimum option width), + wrapped description line; `Presentation = Dropdown` + a popup host: `Dropdown` (`OptionWidth` = its minimum width, `OptionColors`) |
| `DirectionParameter(key, label, defaultRadians)` | float radians, user view (CCW, Y up) | wrapped into [0, 2pi] | `CircularSlider` (24 px label space above) |
| `CustomParameter<T>(key, label, default)` | any immutable T | none (T or null) | none: the owner builds it |
| `TextParameter(key, label, default)` | string | keeps only `AllowedCharacter`s, trims, cuts to `MaxLength`, empty -> default | `TextField` typed box (ui-text-input.md) |
| `ChoiceParameter(key, label, defaultKey, choices)` | string: the chosen option's key | unknown key -> default; a registered key in any case is accepted (stored as registered) | `OptionToggle` (`OptionWidth`), like an enum option |

- `FloatParameter.DynamicMax` (`Func<float>`): upper bound that follows another setting (the "after N seconds"
  condition's `Seconds` uses the lifetime); the declared max stays the smallest upper bound.
- `ChoiceParameter`: an option list known only at run time (`Func<IReadOnlyList<ParameterChoice>>`, read on every use:
  registered content such as the Branch conditions, later targets). `ParameterChoice` = key, label, optional
  description line. Use `OptionParameter<TEnum>` when the options are a fixed enum.
- `Hint = "..."` (any parameter): shown next to the mouse while it is over the control (`ParameterControls` attaches a
  `HoverHint`, which calls `Main.instance.MouseText` from DrawSelf: that call draws at once, so never from Update; an
  automatable parameter gets an `AutomationLock` instead, which shows the hint, or "Automated on the timeline" and
  greys the control out while a lane is bound).
  For warnings that need no room in the layout, e.g. the Lifetime slider's "moves your timeline blocks".
- A rule that reads an AUTOMATED parameter of its set (automation-tracks.md) never hides: `IsVisible` records which values
  the rule read (through `Get` / `GetValue`) and returns true when one of them follows a lane. Read the dependency
  through the set (not a captured value), or the record misses it.
- `VisibleWhen` can be any rule over the set, e.g. `values => !values.Get(UntilDeathParameter)` (RepeatNode hides
  `Times` while "Until the projectile dies" is checked).
- Every action block's set starts with `ActionBlock.LabelParameter` (key "Label", TextParameter, empty default = the
  block's name: `BehaviorGraph.DisplayNameOf`), added by `ActionBlock.Settings` to the block's `DeclaredParameters` (one
  combined list per declaration, so clones share it and `CopyFrom` works). The config menu shows it at its top;
  `BuildParameterControls` shows only `DeclaredParameters`. A block's own key must never be "Label".
- `Automatable` (any parameter; true by default for Float / Int, false for every other kind; `Automatable = false`
  opts out): an automation lane can bind it (automation-tracks.md). Then `Get<T>` / `GetValue` give the lane's value
  while an `AutomationClock` is set (a projectile's code runs), `GetBase<T>` the control's value; outside a clock both
  are the base. A Float / Int parameter's generated code goes through `ActionBlock.Code(...)` /
  `GeneratedParameterValue` (never `GeneratedCodeFormat.Float(Property)` directly).
- `ParameterSet` (one per owner, created lazily with the defaults): `Get/Set<T>` (typed, for properties),
  `GetValue/TrySetValue` (by descriptor or key), `IsVisible`, `Changed`, `Clone` (copies the automation lanes too),
  `CopyFrom` (values only), `ResetToDefaults`; automation: `SetAutomation`, `GetAutomation`, `IsAutomated`,
  `Automations`, `GetBase`.
- `ParameterEditor` (UI.Components): fills a StackPanel in declaration order. Spacing: `ControlGap` (6 px) between
  two value controls, nothing after an option toggle unless the owner passes `optionGap` (FlowNodeConfigMenu: 10),
  24 px label space before a dial. "No options" when nothing is shown. Rebuilds the panel (deferred, see below) when a
  change alters which parameters are visible or an option description.

## Why it works / undocumented details
- Plain C#, no tModLoader API involved (the UI side uses the repo's own widgets).
- Descriptors are static and immutable, values are per owner. So `ActionBlock.Clone()` (MemberwiseClone) only has to
  replace `_settings` with `Settings.Clone()`; `FlowNode.CloneSettings()` does the same. The clone gets no `Changed`
  subscribers, so a draft never notifies the original's listeners.
- Validation happens in the declaration: `new ParameterSet(...)` throws for a duplicate key or a default that its own
  rule would change, and keys must be identifiers. A descriptor from another declaration is refused even with the
  same key (`ReferenceEquals` check), so a typo'd field can't read someone else's slot.
- `Changed` only fires when the stored (normalized) value differs, also for writes from properties, by key and
  through `CopyFrom`. `ParameterChange.OldValue` is enough to undo (`change.Set.TrySetValue(change.Parameter, change.OldValue, ...)`).
- The editor's rebuild goes through `DeferredUIActions.Enqueue` (ui-child-events.md): the change may come from a
  slider's `Update` or from the toggle whose click is still being handled, and removing elements there breaks the
  update loop. The old blocks rebuilt a separate "mode area"; one deferred rebuild of the whole panel replaces that.
- Flattening the old fixed-height "mode areas" into one panel keeps every control at the same position: StackPanel
  is a UIList, and a nested list started at the same y with the same ListPadding.
- Localization (later, ARCHITECTURE_REVIEW 5.7): the key is the stable part. Planned keys:
  `Mods.ZensLiveWorkshop.{OwnerType}.{Key}.Label`, `.Options.{EnumMember}.Label` / `.Description`. `Label` and the
  option texts stay as the English fallback. Nothing in code builds these keys yet.
- Save/load (built 2026-11-14, pattern project-save-load.md, DRAFT): `Saving.SettingsCodec` writes every value of
  every ParameterSet by key in declaration order (`ParameterSet.GetBaseValue`: never a lane's value; enums by member
  name, ChoiceParameter by its key), defaults included, and its automation lanes; reading goes through
  `TrySetValue`, which clamps old values into the current ranges (unknown keys and refused values are reported).
  A new parameter is saved with no extra code. `CustomParameter` values need a codec in SettingsCodec: today
  `ProjectileSprite` (SpriteCodec) and `CustomParameter<string> { HoldsFilePath = true }` (a user file, copied into the
  project: the Sound Block's File); any other custom type is NOT saved until its codec is added.

## One source per setting (standard, the user, 2026-11-18)
- A setting's label, default, range and decimals live ONLY in its `Parameter` declaration, written as named constants
  at the top of the class that owns it (`MotionSettings.MaxLaunchSpin`, `DefaultWeight`...), next to each other. To
  change a default or a range, a developer edits that one place.
- Every control for a setting is built from the parameter: `ParameterControls.Create(parameter, ownerSettings)` (one
  control, e.g. a panel with its own layout) or `ParameterEditor` (a whole set laid out). That gives the range, label,
  decimals and current value from the declaration, writes on change (`ValueChanged` -> `ParameterSet.Set`, so
  normalized and `Changed` raised), and attaches the `AutomationLock` when the parameter is automatable.
- A panel keeps only its layout and its own rules about the control: cast the result to its type when it needs one
  (`(LinearSlider)ParameterControls.Create(...)` for a FloatParameter, to set `.Enabled`: ProjectileMotionPanel.CreateSlider).
- Elsewhere, read a range from the descriptor (`parameter.Min` / `.Max`, `AutomationMin` / `AutomationMax`), never
  from a copy of the number.

```csharp
// ProjectileMotionPanel: the slider follows MotionSettings.LaunchSpinParameter's range, label and decimals.
ParameterSet flight = WorkshopValues.Motion.Settings;
_launchSpinSlider = CreateSlider(MotionSettings.LaunchSpinParameter, flight);

private static LinearSlider CreateSlider(FloatParameter parameter, ParameterSet values) =>
    ((LinearSlider)ParameterControls.Create(parameter, values)).WithWidth(Dim.Fill());
```

## Common mistakes (compile but fail in-game)
- Building a setting's control by hand (`new LinearSlider(0f, 0f, -0.5f, 0.5f, "Launch Spin")`): the copy of the range,
  label and decimals drifts from the parameter (the Launch Spin max changed in `MotionSettings`, the slider stayed at
  0.5). Use `ParameterControls.Create`.
- Writing a control's value back by polling it in `Update` (`WorkshopValues.Gravity = _gravitySlider.Value;` every
  frame): the control becomes the value's owner and overwrites any other writer one frame later (opening a project
  without a rebuild, undo/redo, another player's edit). Write on the control's change event (ParameterControls does).
- Declaring a parameter whose `VisibleWhen` uses `ModeParameter.IsAnyOf(...)` ABOVE `ModeParameter`: the static
  initializer calls `IsAnyOf` on null, so the block's type initializer throws (TypeInitializationException) the first
  time its parameters are used. Put the option first.
- Renaming a key (or an enum member of an option) after release: saved projects and AI prompts lose that value.
  Keys are the property names today (one exception: BranchNode's `Condition` key is the `ConditionKey` property,
  because `Condition` is the condition object); keep them when renaming the property.
- A default that isn't normalized (e.g. 1.25 with `StoredDecimals = 1`, or outside [min, max]): `ParameterSet`
  throws on first use of the block.
- Storing a mutable object in a `CustomParameter`: clones share it. Store immutable values (ProjectileSprite is).
- Writing a property directly in a custom control without going through the setter (e.g. a private field): the value
  skips normalization and `Changed`.
- Expecting the editor to refresh when code (not the user) changes a value while the menu is open: it only reacts to
  its own controls.
- Two derived values that must agree (Transform's sprite facing and `Facing`): derive one from the other in the
  property getter (TransformBlock.Sprite), so a set by key can't leave them out of step.

- An enum with a negative member in an `OptionParameter`: `Enum.GetValues` (the order the options and their labels
  are matched in) sorts by the UNSIGNED value, so `Gray = -1` comes last and every label is off by one. Number the
  members 0, 1, 2... and convert where the real value is needed (`WeaponRarity.ToItemRare()`).

## Weapon and projectile stats (item stats panel, steps 1-2, 2026-11-11)
`WeaponState` (`WorkshopValues.CurrentWeapon`) and `ProjectileStats` (`WorkshopValues.ProjectileSettings`) are
`IConfigurable` like a block: `public static readonly` descriptors, `Settings => _settings ??= new ParameterSet(Declared)`,
properties that read/write through it. `WorkshopValues.SwingInterval` and `WorkshopValues.Lifetime` are static
properties delegating to `WeaponState.UseTime` / `ProjectileStats.Lifetime`, so their old readers didn't change.
- Weapon: Damage (`IntControl.Field`), CritChance, Knockback, UseTime, AutoReuse, BladeHits, Scale, Rarity
  (`OptionParameter<WeaponRarity>`, `Presentation = OptionPresentation.Dropdown`, `OptionColors` =
  `ItemRarity.GetColor(rarity.ToItemRare())`), SellPrice (copper, `IntControl.Coins`). Defaults = the values the
  generated item had before. Groups for the Stats panel: `WeaponState.CombatParameters`, `UseParameters`,
  `ItemParameters`, `ShopParameters` (`Declared` is their concatenation).
- Readers: `ItemDefinition` (in-world RuntimeItem), `WeaponCompiler.GenerateWeaponCode` (through `ItemDefinition`
  too), the menu previewer (use time, scale). All three agree by construction.
- `ItemStatsPanel` builds one `GroupBox` per group with `new ParameterEditor(group.Body, settings, ParameterEditor.ControlGap,
  only: <group>, popupHost, fillWidth: true)`.
- Step 3 (2026-11-11, tested in-game 2026-11-11: works): Name (`TextParameter`, in the Item group, letters/digits/space/'/-,
  max 32; the in-world display name and, through `GeneratedIdentifiers.ToClassName`, the generated class/file name;
  the Item group shows "Class name: X" under its editor when they differ: the editor gets its own StackPanel inside
  the group, sized to `ContentHeight`, so the note line can sit after it). Class: `WeaponState.Class` is a plain
  settable property, set by `WorkshopValues.SelectedWeaponClass`'s setter (a leaf selection card), not a parameter. Pierce:
  `ProjectileStats.Pierce` (1..20) + `InfinitePierce` (bool), both always shown (no `VisibleWhen`: a rebuild would
  change the group's height after `FitHeight`), `Penetrate` = -1 when infinite.

Editor / controls options added for it:
- `ParameterEditor(panel, values, optionGap, only, popupHost, fillWidth)`: `only` = show this subset, in this order;
  `popupHost` = lets dropdown options open their list; `fillWidth` = sliders fill the panel's width.
- `ParameterControls.Create(parameter, values, userChanged, popupHost)`: `IntControl.Coins` -> `CoinPriceField`
  (four NumberFields p/g/s/c, the value in copper); an `IOptionParameter` with `Presentation == Dropdown` AND a
  popup host -> `Dropdown` (ui-dropdown.md); without a host it falls back to the `OptionToggle` row.
- Block config menus have a host (2026-11-12): `ActionBlock.BuildConfigSection(StackPanel, IPopupHost)` keeps the
  menu's host while it runs and `BuildParameterControls` hands it to the `ParameterEditor`, so a block's Dropdown
  parameter (ParticlesBlock's particle list) opens its list, also from blocks that only override
  `BuildConfigSection(StackPanel)` (SoundBlock). Before, block menus always showed the button row.
- `IOptionParameter.Presentation` / `OptionColor(index)` (`OptionParameter.OptionColors`: `Func<TEnum, Color>`, read
  every frame; `ChoiceParameter` has the presentation, no colours).

## Not covered yet
- `StartTime` / `Duration` / `DisplayColor` (timeline timing has coupled start/end sliders in ActionBlockConfigMenu).
- Class settings (`WorkshopValues`) are not parameters yet. The Motion panel's flight values are
  (`MotionSettings`, `WorkshopValues.Motion`, 2026-11-14, for the automation lanes): Gravity, Speed, AirDrag,
  Weight, Stability, LaunchSpin; `WorkshopValues.Gravity`... delegate to it. Since 2026-11-18 the panel builds its six
  sliders with `ParameterControls.Create` (its own three-column layout, no ParameterEditor) instead of its own
  LinearSliders written back every frame.

## Checking (scratchpad harnesses, see behavior-graph.md "Checking codegen")
- `codegen3 <dll> <culture> bykey` sets every block, flow-node and trigger-limit setting through
  `Settings.TrySetValue(key, ...)` instead of the properties: its output must equal the property run.
- `paramtest <dll>` (compiles against a copy of the mod DLL; public API + reflection for internal block types):
  defaults, clamping/rounding/conversion by key, Clone independence, Changed, visibility rules, flow nodes, limits,
  the condition registry and choice, per-condition values, Repeat. It registers the conditions by reflection first.

## Real examples in this repo
- Content/Parameters/*.cs (descriptors, ParameterSet, IConfigurable)
- Content/UI/Components/ParameterControls.cs, ParameterEditor.cs
- Content/ActionBlocks/ActionBlock.cs (DeclaredParameters, Settings, default BuildConfigSection, Clone)
- Content/ActionBlocks/Blocks/TeleportBlock.cs, SpeedBlock.cs (options + visibility + DirectionParameter),
  RecallBlock.cs (float + bool), SoundBlock.cs (own section: ParameterControls.Create + CustomParameter file stepper), TransformBlock.cs (CustomParameter + own UI)
- Content/Behavior/GraphNodes.cs (DelayNode; BranchNode: ChoiceParameter + one condition instance per key, Clone/CopyFrom
  of owned settings; RepeatNode: bool + VisibleWhen rule), TriggerLimit.cs
- Content/Behavior/Conditions/*.cs (a condition's own parameters; ElapsedAtLeastCondition: DynamicMax)
- Content/UI/GraphView/FlowNodeConfigMenu.cs, Content/UI/BlockConfig/ActionBlockConfigMenu.cs (BuildTriggerLimitRow)
- Content/UI/ControlPanels/ProjectileMotionPanel.cs (single controls from ParameterControls.Create in its own layout,
  cast to LinearSlider), ItemStatsPanel.cs (ParameterEditor per group)
