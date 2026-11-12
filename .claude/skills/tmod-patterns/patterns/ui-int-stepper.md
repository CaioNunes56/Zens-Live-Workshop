# Pattern: Integer input with - / + buttons (IntStepper)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-14)

## Use when
The user picks a small integer (counts, columns, rows) where exact values matter.

## Don't use when
- A continuous value or a wide range: LinearSlider (Content/UI/Components/LinearSlider.cs).
- On/off: the Checkbox component (Content/UI/Components).

## Code
```csharp
IntStepper columns = new IntStepper("Columns", <INITIAL>, <MIN>, <MAX>);
columns.ValueChanged += value => <APPLY>(value);   // raised only when the user changes it
row.InsertChild(columns);                           // fixed pixel size, works in Row / StackPanel
int current = columns.Value;
columns.SetValue(3);                                // clamped; raises ValueChanged if it changed
```

## Why it works / undocumented details
- Built only from components already in the repo: a Stack Row of a label (UIText), two LabeledButtons and the
  value text. No new tModLoader API.
- The value is clamped to [Min, Max] in one place (SetValue), so callers never see an out-of-range value.

## Common mistakes (compile but fail in-game)
- A Max that depends on data (e.g. sheet size) computed before the data is loaded: compute it when you create the
  stepper.

## Real examples in this repo
- Content/UI/Components/IntStepper.cs, used in Content/UI/SpriteCutter/SpriteCutterWindow.cs (DRAFT)
- Content/UI/Components/ParameterControls.cs: the control of an `IntParameter` declared with
  `Control = IntControl.Stepper` (parameters.md; no current parameter uses it). For large ranges or exact values use
  `IntControl.Field` (NumberField, ui-text-input.md).
