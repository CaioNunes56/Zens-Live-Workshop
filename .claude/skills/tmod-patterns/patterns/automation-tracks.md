# Pattern: Automation tracks (a parameter's value over the projectile's age)

Status: DRAFT
Verified on: not yet tested in-game. Compiles on tModLoader TML_2026_09 (2026-11-14). Checked headless (scratchpad
`gencheck`): without automation the generated projectile and item are byte-identical to HEAD 60a99b6 in 5 scenarios
(every block's numeric settings, splash stats, simple and rigid body; en-US = pt-BR); with automation the previewer's
splash radius and gravity per tick equal a verbatim copy of the generated helper (0 mismatches over 120 ticks).
Design and status: Plans/AutomationTracks.md.

## Use when
- A setting should change while the projectile flies (the black hole's growing splash radius, gravity that switches,
  a Speed block whose speed depends on when it runs): bind an automation lane to the parameter.
- Adding a new numeric parameter (block, stat): it is automatable by default, so its generated code MUST go through
  the emitter (below), or the declaration must opt out with `Automatable = false`.
- Writing any parameter value into generated code.

## Don't use when
- State that changes because of what happened (counters, a stored aim): state slots (state-slots.md).
- A value read once at launch (the launch speed, launch spin): a lane would only ever use its first point; opt out.
- Bool / option parameters: not automatable (a step lane is an open question).
- A value whose size switches the generated code's SHAPE is NOT a reason to opt out: write the general form when it is
  automated (`IsAutomatedInCode`): Bounce always writes its multiplication, Follow Cursor decides instant / braking at
  run time on a `followSpeed` local, Particles decides the full circle on a `particleSpread` local. A value baked into
  a shared helper becomes the helper's argument (the splash percent: `SplashDamage.CallArguments`), a value baked into a
  static table becomes per projectile. (Transform facing was automatable that way until 2026-11-14; opted out: a sprite always points the same way, the user's call.)

## Code
```csharp
// 1. Declaration: Float / Int parameters are automatable unless they opt out.
public static readonly FloatParameter SplashRadiusParameter = new("SplashRadius", "Splash radius (px)", 0f, 0f, 400f) { StoredDecimals = 0 };
public static readonly FloatParameter LifetimeParameter = new(...) { Automatable = false };   // the lanes' time axis itself

// 2. Binding (the UI does it through Workshop.AutomationTargets: Candidates / Lanes / Bind / Unbind)
settings.SetAutomation(parameter, new AutomationCurve(level));   // 5 points, flat; null removes
settings.IsAutomated(parameter); settings.GetAutomation(parameter); settings.Automations;
curve.MovePoint(index, time, level);   // time = fraction of the lifetime, level 0..1; first/last keep time 0/1

// 3. Reading: nothing to do in blocks. Inside a clock every Settings.Get gives the lane's value at that age.
using (AutomationClock.At(projectile.ElapsedTicks, projectile.LifetimeTicks)) { ... }   // BehaviorRunner does it per hook
settings.GetBase(parameter);   // the control's value even inside a clock (e.g. the base a launch damage is scaled by)

// 4. Generated code: EVERY parameter value goes through the one emitter (ActionBlock helpers wrap it).
$"... * {Code(StrengthParameter)};"                                       // literal, or StrengthAutomation0(elapsedTicks)
Code(TurnDegreesParameter, GeneratedCodeFormat.Float(TurnRadians), degrees => $"MathHelper.ToRadians({degrees})");   // derived
Code(DurationSecondsParameter, DurationTicks.ToString(CultureInfo.InvariantCulture), GeneratedParameterValue.RoundedTicks);
CommentValue(RangeParameter, range);                                       // "automated" in comments
if (IsAutomatedInCode(EnergyParameter)) ...                                // code whose shape depends on the value
GeneratedParameterValue.Float(settings, parameter);                        // outside blocks (stats, motion constants)
```
Generated, per automated parameter (once, after the other helpers; `AutomationAt` once per file):
```csharp
private static readonly float[] SplashRadiusAutomation1Times = { 0f, 0.2f, 0.3f, 0.9f, 1f };
private static readonly float[] SplashRadiusAutomation1Values = { 0f, 40f, 160f, 280f, 400f };
private float SplashRadiusAutomation1(int ageTicks)
{
    float value = AutomationAt(SplashRadiusAutomation1Times, SplashRadiusAutomation1Values, ageTicks / (float)LifeTime);
    return MathF.Round(Math.Clamp(value, 0f, 400f), 0);
}
// AI(): splashRadius = SplashRadiusAutomation1(elapsedTicks);   motion: private float Gravity => GravityAutomation0(LifeTime - Projectile.timeLeft);
```

## Why it works / undocumented details
- Plain C#, no tModLoader API: the generated code uses Math / MathF / MathHelper and the projectile's own fields.
- One rule, `AutomationCurve.ValueAt`: progress = age / (float)lifetime; point values `min + level * (max - min)` (the
  generated table holds exactly these floats, printed round-trip by GeneratedCodeFormat.Float); linear between the
  two points around the progress (`RawValueAt` = generated `AutomationAt`, same operations in the same order); then the
  parameter's normalization (Float: clamp, round to StoredDecimals; Int: `MathF.Round`, clamp). Same inputs, same
  float operations: the same number on every side.
- The age per hook: AI = `elapsedTicks`; OnTileCollide / OnHitNPC = `LifeTime - Projectile.timeLeft` (the same value:
  timeLeft only drops after them); OnKill = `LifeTime - timeLeft` (its parameter: Projectile.Kill zeroed
  Projectile.timeLeft). `GeneratedAutomation.InHook` sets it; `BehaviorCodeGenerator.GenerateEventMethod` and the AI
  section of `WeaponCompiler` do.
- Why a clock instead of passing the projectile to every read: blocks read their settings through properties
  (`Settings.Get`) inside `ExecuteBehavior`; the clock makes all of them per projectile at once, and the UI, the
  timeline and the code generator (outside a clock) keep reading the base value.
- The lane lives in the owner's `ParameterSet` (cloned with it: a block's config draft keeps its lane, same `Order`),
  so a removed block takes its lane with it and the lanes need no list of their own (`AutomationTargets.Lanes()`).
- Stats the projectile owns are written every AI tick before the graph walk (Workshop.StatAutomation; hosts:
  SimulatorProjectile, RealProjectileFacade.ApplyAutomatedStats; generated: StatAutomationCodeGenerator): splash
  radius (even from a base of 0: the generator then writes the field and SplashAround), damage = launch damage x lane
  / base (at least 1, not while 0 after Stick to enemy), knockback likewise (the lane's value over a base of 0).
- Stuck in an enemy (2026-11-14 retest fix): Projectile.damage is 0, so the damage lane writes the enemy hold's held
  damage instead (`MotionPipeline.HeldDamageSlot`, what Splash Burst strikes with); generated only when the projectile
  has the enemy hold's fields (`else if (motionEnemyHold0Enemy != 0)`).
- Visibility (2026-11-14): a VisibleWhen rule that reads an automated parameter shows its controls whatever the rule
  says (`ParameterSet.IsVisible` records the rule's reads): the value changes during the flight.
- Multiplayer: nothing to sync, every machine computes the value from the projectile's age (damage only counts on
  the owner's).
- Bound control: `UI.Components.AutomationLock` (attached by ParameterControls to every automatable parameter's
  control) sets `IgnoresMouseInteraction` on the control while bound (its whole subtree takes no mouse,
  ui-hit-testing.md), draws a dark overlay and shows "Automated on the timeline" (hover tested with ContainsPoint,
  since the control no longer hovers).

- UI (2026-11-14 step 2): the "+ Automation" picker is two-step (`AutomationTargets.CandidatesByOwner` -> owner list,
  then that owner's values beside it, in one panel the anchored ModalPopup keeps inside the window); a point is edited
  by double-click (`AutomationPointEditor`: Time (s) / Value `DecimalField`s; a drag starts after
  `DragThresholdPixels`, so clicks don't move it). Owners are named by `BehaviorGraph.DisplayNameOf` (the block's
  `Label`, or its name with "#2").

- Saved with the project (project-save-load.md): each lane inside its ParameterSet's `automation` with its 5
  `[time, level]` points and a `rank` (its place in Order order). Restored at the end of reading, by rank, with
  `AutomationCurve.FromPoints` (normalizes like MovePoint; MovePoint can't restore points one by one because it holds
  each time between its current neighbours), so the lanes list keeps its order.

## Common mistakes (compile but fail in-game)
- A new block writing `GeneratedCodeFormat.Float(Strength)` instead of `Code(StrengthParameter)`: the previewer and
  the arena follow the lane, the exported mod doesn't. Grep new blocks for `GeneratedCodeFormat.Float(` on a setting.
- A derived value whose generated formula doesn't do the previewer property's float operations in the same order
  (e.g. `v * 0.01f` vs `v / 100f`): off by an ulp, then drifting.
- Reading a value meant to be the user's base (a scale divisor) inside a clock with `Get`: it is the automated one;
  use `GetBase`.
- Reading an automated setting from host code outside the runner without a clock (e.g. a new per-tick stat): it reads
  the base value. Wrap it in `AutomationClock.At(age, lifetime)`.
- Known sign-of-zero difference: a Speed / Teleport vector with an automated length can come out as -0 where the
  previewer has +0 (FloatParameter.Round normalizes -0); it only matters for exactly axis-aligned directions.

## Real examples in this repo
- Content/Parameters/Automation/AutomationCurve.cs, AutomationClock.cs; Content/Parameters/ParameterSet.cs (storage, Get, GetBase)
- Content/CodeGeneration/GeneratedParameterValue.cs (the emitter), GeneratedAutomation.cs (helpers, hook ages), StatAutomationCodeGenerator.cs
- Content/Workshop/AutomationTargets.cs (what can be bound), StatAutomation.cs, MotionSettings.cs
- Content/Behavior/BehaviorRunner.cs (Clock in every hook)
- Content/ActionBlocks/ActionBlock.cs (Code / IsAutomatedInCode / CommentValue); every block in ActionBlocks/Blocks
- Content/UI/Timeline/AutomationLane.cs, AutomationCurveTrack.cs, AutomationPicker.cs; Content/UI/Components/AutomationLock.cs
