# Automation tracks (black hole step 3, prototype)

Black hole weapon step 3 (Plans/BlackHole.md "Step 3"), the automation-track answer to the Tween idea
(Plans/NewBlocks.md 3.2). Branch `feature/new-blocks`, started from 60a99b6 (2026-11-14). Not committed: the user tests
in-game first.

## Agreed design (the user's answers)

- **Lanes:** automation lanes in the Behaviour panel's timeline view (`UI/Timeline/BehaviorTimelineView`), under the
  block lanes, added with a "+ Automation" button. Each lane is bound to ONE parameter. The time axis is the
  projectile's lifetime (same scale as the block lanes). The value is `min + y * (max - min)` over the parameter's
  range (top = max, bottom = min), then the parameter's normal rounding / normalization.
- **Points:** a new lane starts with 5 points joined by straight lines. Points drag up/down AND sideways but can't pass
  their neighbours; the first and last stay on the lifetime's start and end and only move up/down. No other curve
  shapes, no adding/removing points (prototype). A lane can be removed (like the block lanes' remove button).
- **What can be bound:** a flag on the parameter, `Parameter.Automatable`: true by default for Float/Int parameters,
  false for every other kind. Opt out: lifetime, pierce, use time, crit chance, rarity, sell price, scale. Owners are
  reached through `IConfigurable.Settings`. The picker lists: projectile stats (`ProjectileStats`), weapon stats (ONLY
  Damage + Knockback), the Motion panel values (they become Parameters on a configurable owner first, without changing
  how the Motion panel looks or behaves) and every placed block's numeric parameters ("<block name>: <parameter
  label>"). Not the previewer control panel. A lane binds to (owner instance, parameter key); a removed block takes its
  lane with it.
- **One value, three places:** each projectile reads the value at ITS OWN age (`ElapsedTicks`), identically in the
  menu previewer, the arena interpreter and the exported code. Generated code: a small helper per lane (the
  `GeneratedHelper` mechanism) with the points as constants, called where the value is used. Every place that bakes a
  parameter value into generated code as a literal goes through ONE shared emitter, so a projectile without
  automation exports byte-identical code to before. Nothing to sync in multiplayer (a pure function of age).
- **Bound control:** while bound, the parameter's normal control is greyed out (not editable), hover hint
  "Automated on the timeline".
- **Not in scope:** save/load (see "Save/load later").
- Most important use: the splash radius growing during flight. The generator writes the `splashRadius` field and the
  splash helper when the radius is automated, even when the stat's base is 0.

## Implementation decisions (this agent)

- **Where the curve lives:** in the owner's `ParameterSet`, next to the value (`SetAutomation(parameter, curve)`,
  `GetAutomation`, `IsAutomated`). So "owner instance + key" is the set itself, a removed block's curve goes with the
  block, and the config menu's clone (`ParameterSet.Clone` copies the curve) keeps it when the edited copy replaces the
  original. The lanes are not stored anywhere else: the view lists every automated parameter of the bindable owners
  (`Parameters/Automation/AutomationTargets`), in the order the lanes were added (`AutomationCurve.Order`).
- **Points:** 5 `(Time, Level)` pairs, Time = fraction of the lifetime (0..1, so a lifetime change keeps the shape),
  Level = 0..1 of the range. A new lane starts flat at the parameter's current value.
- **The value at an age (one rule, `AutomationCurve.ValueAt`):** progress = `ageTicks / (float)lifetimeTicks`; each
  point's raw value `min + level * (max - min)`; linear between the two points around the progress; then Float =
  clamp + round to `StoredDecimals`, Int = `MathF.Round` then clamp. The generated helper writes the same float
  operations with the point values as round-trip literals, so both sides compute the same number.
- **Reading it per projectile, without touching every block:** `AutomationClock` holds "the age of the projectile
  being run" while a hook runs (`using AutomationClock.At(age, lifetime)`), and `ParameterSet.Get` returns the curve's
  value while a clock is set (base value otherwise: UI, codegen, timeline). `BehaviorRunner` sets it in each hook
  (`IBehaviorProjectile.LifetimeTicks` added); the hosts set it around what they read outside the runner (the
  interpreter's splash strike in OnHitNPC, the per-tick stat updates). `ParameterSet.GetBase` reads the base value
  inside a clock (damage / knockback scaling).
- **Per-projectile stats** (`Workshop/StatAutomation`): at the start of each AI tick, before the graph walk, the host
  writes the automated values the projectile owns: splash radius (`projectile.SplashRadius`; generated
  `splashRadius = ...;`), damage (`Projectile.damage` = launch damage x automated / base, at least 1, skipped while 0
  after Stick to enemy) and knockback (`Projectile.knockBack` = launch knockback x automated / base, or the automated
  value when the base is 0). Launch damage / knockback = the projectile's values on its first AI tick. The previewer
  only has the radius (no NPCs).
- **Motion values:** `Workshop/MotionSettings` (`IConfigurable`: Gravity, Speed, AirDrag, Weight, Stability,
  LaunchSpin, the slider ranges and the old starting values), `WorkshopValues.Gravity` etc. become properties
  delegating to it, the Motion panel keeps its LinearSliders and writes through them. Generated: `private const float
  Gravity = 0.1f;` becomes `private float Gravity => GravityAutomation0(...);` when automated (same for AirDrag; the
  rigid body's derived DragCoefficient / SpinDamping / masses / inertias become computed members only then).
- **Generated code:** `CodeGeneration/GeneratedParameterValue` is the one emitter (`Float`, `Int`, derived values,
  comment text); `GeneratedAutomation` (one per `GenerateProjectileCode`) names the helpers (`{Key}Automation{n}`),
  collects them as `GeneratedHelper`s and writes them once after the other helpers, plus the shared
  `AutomationAt` interpolation helper. The age expression follows the hook (AI: `elapsedTicks`; OnKill:
  `(LifeTime - timeLeft)`; elsewhere `(LifeTime - Projectile.timeLeft)`).
- **Opt-outs.** The user's: lifetime, pierce, use time, crit, rarity, price, scale. Also out for now: Motion Speed and
  Launch spin (read once at launch, when the age is 0: a lane would only ever use its first point); bool / option /
  dropdown parameters (step lanes are an open question for the user); timeline repeat, trigger limit, flow nodes and
  conditions. Every other number is automatable, block parameters included (2026-11-14 follow-up, the user: "Any
  active parameter should be automatable even the ones in an action block"): a value whose size switches the
  generated code's shape writes the general form when automated (Follow speed, Particles spread), the splash percent
  becomes an argument of SplashAround, a Transform's facing is written per projectile at the switch.
- **UI:** `UI/Timeline/AutomationLane` (a Row like `TimelineLane`: name box, curve track, remove button; taller track,
  `BehaviourPanelLayout.AutomationTrackHeight`), `AutomationCurveTrack` (scale ticks, polyline, 5 handles, drag with
  the ui-drag-handle pattern, value bubble while dragging), "+ Automation" button as the last item of the lanes list,
  `AutomationPicker` popup (anchored, scrolls when long). The greyed control: `UI/Components/AutomationLock` attached by
  `ParameterControls` to every automatable parameter's control (reactive: checks every frame), and by the Motion panel
  to its sliders.

## Steps

1. Plan file (this).
2. Parameters core: `Parameter.Automatable`, opt-outs, `Parameters/Automation/` (`AutomationCurve`,
   `AutomationClock`), `ParameterSet` automation storage + clock-aware `Get` + `GetBase` + clone.
3. `MotionSettings` + `WorkshopValues` delegation + Motion panel writes through it (looks and behaves the same).
4. Runtime: `IBehaviorProjectile.LifetimeTicks`, the clock in `BehaviorRunner`'s hooks, `StatAutomation` per-tick
   stats in `SimulatorProjectile` and `InterpreterProjectile`/`RealProjectileFacade`, clock around the interpreter's
   splash strike.
5. Codegen: `GeneratedParameterValue` + `GeneratedAutomation`, motion members, splash field / per-tick stats, every
   block's literals through the emitter (or opted out), hook age expressions.
6. Byte-identical check: headless harness, before DLL (HEAD) vs after, non-automated scenarios; plus an automated
   scenario compared with the previewer's values.
7. Bindings: `AutomationTargets` (picker entries, lanes in order, labels).
8. UI: automation lanes, curve track, "+ Automation" picker, remove; greyed controls (ParameterControls, Motion panel).
9. Docs: patterns (parameters.md, code-generation.md, projectile-facade.md, behavior-runner.md, new
   `automation-tracks.md` DRAFT + SKILL.md row), CLAUDE.md architecture, this file's status.

## Blocks: what each numeric parameter does when automated

Every numeric block value goes through `ActionBlock.Code(...)` (CodeGeneration.GeneratedParameterValue); derived
values carry the C# twin of the property's formula:

| Block | Automatable values (generated form when automated) | Opted out |
|---|---|---|
| Speed | Speed (`new Vector2(MathF.Round(cos * v, 4), -MathF.Round(sin * v, 4))`), Multiplier | - |
| Teleport | Distance (blink: plain; by offset: the same vector form) | - |
| Spin | Spin | - |
| Homing | Turn speed (`MathHelper.ToRadians(v)`), Range (FindNearestEnemy's argument) | - |
| Magnet | Strength (`-v` when repelling), Range | - |
| Orbit | Radius, Turns per second (`(+-1f * v * 2pi / 60)`), Catch-up speed | - |
| Follow Cursor | Radius, Turns per second, Max speed, Follow speed (automated: a `followSpeed` local, instant / braking decided at run time, same formulas) | - |
| Recall | Return speed (also the catch radius `MathF.Max(catch, v)`), Turn sharpness (`v / 100f`) | - |
| Screen Shake | Strength, Vibrations, Duration (`Math.Max(1, (int)MathF.Round(v * 60))`), Range | - |
| Particles | Amount, Speed, Size, Spread (automated: a `particleSpread` local, full circle or not decided at run time) | - |
| Bounce | Energy (`(v / 100f)`; the multiplication is always written when automated) | - |
| Stick | Seconds (wait ticks) | - |
| Stick to enemy | Seconds (wait ticks), Depth | - |
| Debuff | Duration (`(int)MathF.Round(v * 60)`), Radius (EnemyScope: `v * v`) | - |
| Push | Strength, Radius | - |
| Lifesteal | Amount, Share (%) | - |
| Transform | - | Art points / facing (opted out 2026-11-14, the user: a sprite always has the same facing; the automated path was removed) |

Stats: the splash percent is automatable too (automated: `SplashAround(target, damage, splashPercent)`, each call
passing the lane's value at its hook's age, OnKill's included; the interpreter's OnHitNPC strike runs inside a clock).
The splash style / percent are shown when the radius is above 0 OR automated.

Flow nodes, conditions, the timeline repeat and the trigger limit opt out (the picker doesn't offer them).

Follow-up check (2026-11-14, the user asked why block parameters can't be bound): headless, blocks placed on the
timeline and on each strip event (impact, hit NPC, death) all reach `AutomationTargets.Candidates()` (the graph the
timeline edits is `WorkshopValues.Behavior`); the picker's list scrolls past 360 px. What was missing were only the
opted-out values above, now automatable. A parameter hidden by its block's current mode (VisibleWhen, e.g. Follow
Cursor's radius in Follow mode, Debuff's radius on "The enemy hit") is not offered until the mode shows it.

## UI step 2 (2026-11-14, agreed with the user)

- **Block labels:** every action block has a `Label` (`ActionBlock.LabelParameter`, a TextParameter in its
  ParameterSet, first in the list: Clone / CopyFrom / undo / set by key carry it), typed at the top of its config menu.
  Empty = `BehaviorGraph.DisplayNameOf`: the block name, "#2"... when the type is placed more than once. Shown: the
  picker's owner list and the lanes ("Label: Value"), the timeline needle hover (name, then START / STOP time), the
  lane's active-box hover (every block's name), the strip button hover. Never written into generated code except the
  lane helpers' comments (automated weapons only), so non-automated exports stay byte-identical.
- **Two-step picker:** `AutomationPicker` = one panel with the owner list (`AutomationTargets.CandidatesByOwner`:
  owners with nothing left aren't listed) and, after a click, the owner's values beside it; the anchored ModalPopup
  clamps the wider panel inside the window. Escape (`Cancel`) closes the value list first, a click outside
  (`IOutsideClickCancellable.CancelFromOutsideClick`, new, called by ModalPopup's backdrop) closes both.
- **Point popup:** double-click a point (`AutomationCurveTrack`: a press drags only after 3 px, so clicks never move
  it) -> `AutomationPointEditor` under the point: Time (s) (between the neighbours, inside the lifetime; greyed on the
  first / last) and Value (the parameter's range and normalization), both `DecimalField`s (NumberField's twin with
  decimals: NumberField's value is an int; same TextInputBox, so the same typing focus and Escape block). A box applies
  on Enter (or a click on the other box); Done keeps; Escape / a click outside puts the point back.

## Save/load later (not in scope)

Block labels: nothing extra, `Label` is an ordinary parameter (key "Label", a string) saved with the block's other
settings by key; an old save without it loads the empty default (= the block name).

Per automated parameter: the owner's identity (stats: "Projectile" / "Weapon" / "Motion"; a block: its node's
identity in the saved graph, the same one the graph's links use), the parameter key, `Order`, and the 5 points
(`Time`, `Level`, invariant floats). On load: find the owner, `TryFind(key)`, check `Automatable`, then
`SetAutomation` with the points clamped into 0..1 and sorted by time (first = 0, last = 1). A parameter that is no
longer automatable drops its lane (log it).

## Status / what's left

- [x] 1. Plan file.
- [x] 2. Parameters core (Automatable + opt-outs, AutomationCurve, AutomationClock, ParameterSet storage / Get / GetBase / Clone).
- [x] 3. MotionSettings (WorkshopValues.Gravity... delegate; Motion panel unchanged, still writes through them). Air drag starts at 0.8 (was 0, below its slider).
- [x] 4. Runtime: IBehaviorProjectile.LifetimeTicks, clock in every runner hook, StatAutomation (SimulatorProjectile: radius; RealProjectileFacade.ApplyAutomatedStats: radius, damage, knockback).
- [x] 5. Codegen: GeneratedParameterValue (the one emitter) + GeneratedAutomation (helpers, hook ages) + StatAutomationCodeGenerator; motion members, splash field, every block (table above).
- [x] 6. Byte-identical check: scratchpad `gencheck` (5 scenarios: empty simple / rigid, every block + splash stats in both modes, second option set; projectile + item code) before (HEAD 60a99b6) vs after: identical, en-US = pt-BR. Automated scenario: previewer radius and gravity = verbatim copy of the generated helper, 0 mismatches over 120 ticks.
- [x] 7. AutomationTargets (Workshop): All / Candidates (automatable, unbound, visible) / Lanes (by Order) / Bind (flat at the current value) / Unbind / LabelOf (generated comments).
- [x] 8. UI: AutomationLane + AutomationCurveTrack + AutomationPicker + "+ Automation" row (BehaviorTimelineView, TimelineControlPanel), LaneHoverPanel (shared with TimelineLane), OrderedListItem (lanes list order), AutomationLock (ParameterControls + Motion panel sliders). Room check in the agent's report.
- [x] 9. Docs: new pattern automation-tracks.md (DRAFT) + SKILL.md row; parameters.md, action-blocks.md, code-generation.md, projectile-facade.md, behavior-runner.md, in-world-interpreter.md, previewer-simulation.md, behavior-graph.md; CLAUDE.md architecture.

- [x] 10. UI step 2: block labels, two-step picker, point popup (see "UI step 2"). gencheck: identical except the main
  session's concurrent stick-to-enemy fix (HeldDamageSlot); automated scenario 0 mismatches.

- [x] 11. Retest fixes (2026-11-14, after WIP a125391): a damage lane keeps the held damage of a projectile stuck in an
  enemy following it (Splash Burst while stuck); VisibleWhen rules that read an automated value show their controls
  (ParameterSet.IsVisible); the Stats panel's splash settings in their own "Splash" group with the style as a dropdown
  (the percent was below the Projectile group's visible part in the menu's 200 px panel); the block config menu 480 x
  up to 760 px (fits its host), both sections scrolling with minimums.

Left / to check in-game (2026-11-14): everything above is built and compiles, nothing tested in-game. Uncertain: the
drag feel of the 5 points in an 81 px lane (the menu's Behaviour panel is 200 px tall: the lanes list scrolls); the
picker's position when it opens upward near the screen's bottom; the greyed overlay over a NumberField (Damage). Not
done: save/load (above), adding/removing points, other curve shapes, automation of the opted-out values.
