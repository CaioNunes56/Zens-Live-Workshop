# Pattern: Typing text or a number into a box (vanilla UISearchBar)

Status: VERIFIED
Verified on: tested in-game by the user on 2026-11-11 (tModLoader 2026.9), menu and arena: typing, Enter / Escape / click-outside, range clamp, no hotbar switch or chat while typing, Damage reaching the dummy and the export. Earlier note: Compiles on tModLoader TML_2026_09 (2026-11-11). Every vanilla member below was
checked in the installed tModLoader.dll (2026.9) with a metadata/IL reader (scratchpad `metacheck`, 2026-11-11):
existence, visibility, signatures, and which members each method body uses. That says what the code calls, not that it
behaves as described here in our two hosts.

## Use when
The user types a value: a number with a large range or an exact value (Damage), later a name. In parameters: declare
`IntParameter(...) { Control = IntControl.Field }` and the menus build a `NumberField` (ParameterControls).

## Don't use when
- Small ranges where a slider or "- value +" is quicker: `LinearSlider` / `IntStepper` (`IntControl.Slider` / `Stepper`).
- tModLoader's own `Terraria.ModLoader.UI.UIFocusInputTextField` / `UIInputTextField`: they exist but are
  **internal** (NotPublic in the IL), so a mod can't use them.

## Code
```csharp
// Content/UI/Components/TextInputBox.cs (abridged): a UIPanel holding the vanilla bar
_bar = new UISearchBar(LocalizedText.Empty, textScale).WithSize(Dim.Fill(), Dim.Fill()); // (LocalizedText hint, float scale)
_bar.IgnoresMouseInteraction = true;                 // the panel is the click target
_bar.OnContentsChanged += OnContentsChanged;         // Action<string>: filter here, SetContents(filtered, true) re-raises it
_bar.OnEndTakingInput += () => _endPending = true;   // Action: Enter, Escape, or our own ToggleTakingText
_bar.OnCanceledTakingInput += () => _cancelPending = true;   // Action: Escape (raised after OnEndTakingInput)
_bar.SetContents(_text, true);                       // (string contents, bool forced)
Append(_bar);
OnLeftClick += (evt, element) => { if (!_bar.IsWritingText) _bar.ToggleTakingText(); };  // start typing (calls Main.clrInput)

public override void Update(GameTime gameTime)
{
    base.Update(gameTime);
    bool mouseDown = Main.mouseLeft;                 // a press elsewhere ends the typing like Enter
    if (mouseDown && !_mouseWasDown && _bar.IsWritingText && !IsMouseHovering)
        _bar.ToggleTakingText();
    _mouseWasDown = mouseDown;

    if (_cancelPending) { _cancelPending = _endPending = false; SetText(_text); }      // Escape: old text back
    else if (_endPending) { _endPending = false; Committed?.Invoke(_typedText); }    // owner parses, clamps, SetText(kept)

    if (_bar.IsWritingText)
        TextInputFocus.Claim(this);                  // the hosts' Escape keys leave it alone
}

// Each UI host, once per UI update, BEFORE its own key checks and the UI update:
TextInputFocus.BeginUpdate();
if (!TextInputFocus.BlocksEscape && <escape pressed>) { <host's Escape action> }
```
`NumberField` (label + `TextInputBox`): digits only (and '-' if Min < 0), `MaxLength` = digits of Min/Max, red border
while the typed number is out of range, on commit `int.TryParse(InvariantCulture)`, clamp, `ValueChanged` if it
changed, then show the kept value (empty or unreadable = the old value).

## Why it works / undocumented details
From the IL of `Terraria.GameContent.UI.Elements.UISearchBar` (public):
- `DrawSelf`, while `isWritingText`: sets `PlayerInput.WritingText = true`, `Main.instance.HandleIME()`,
  `string typed = Main.GetInputText(actualContents)`; if `Main.inputTextEnter` -> `ToggleTakingText()`; else if
  `Main.inputTextEscape` -> `ToggleTakingText()` + `OnCanceledTakingInput`; then `SetContents(typed)` in every case, and
  `Main.instance.DrawWindowsIMEPanel(...)` under the box. **So the text input happens in Draw**, and an event handler
  that changes the contents (e.g. a revert on cancel) is overwritten by that last `SetContents`: record the end/cancel
  in the events and act in the next `Update` (what TextInputBox does).
- `Update`: sets `PlayerInput.WritingText` and `Main.CurrentInputTextTakerOverride` (to itself, while typing).
  `Main.DoUpdate` resets the override early each frame and `Main.DoUpdate_HandleChat` / `OpenPlayerChat` read it, so
  Enter shouldn't open the chat while our box types (UNVERIFIED in-game). A detached box stops setting it: no stale state.
- `ToggleTakingText()`: flips `isWritingText`, shows the caret (`UITextBox.ShowInputTicker`), calls `Main.clrInput()`
  when starting, raises `OnStartTakingInput` / `OnEndTakingInput`.
- `LeftMouseDown` only calls the base: the bar never starts typing on its own. Vanilla's bestiary
  (`UIBestiaryTest.Click_SearchArea`) toggles it from its panel's click and, in its `Update`, stops it when something
  else was clicked: we do the same with the `Main.mouseLeft` press edge.
- There is no public getter for the contents (`actualContents` is private; only `HasContents`): keep the last text
  from `OnContentsChanged`.
- `SetContents` trims the shown text to the bar's current width (`TrimDisplayIfOverElementDimensions`), which is zero
  before the first layout pass: TextInputBox sets the text again in `Recalculate`.
- Hotkeys while typing: `PlayerInput.UpdateInput` runs `KeyboardInput` (which reads `PlayerInput.WritingText`) and then
  resets `WritingText` to false; our UI update / draw sets it again for the next frame's `KeyboardInput`. Vanilla's
  bestiary search relies on the same, so number keys shouldn't switch hotbar slots while typing in a world (UNVERIFIED;
  in the arena `StagePlayer.HoldWorkshopWeapon` puts the weapon back in the hand anyway).
- `TextInputFocus` (ours): a field claims it in every `Update` while typing, the host moves the claim into `IsTyping`
  in `BeginUpdate`, so a field removed while typing (panel switched) just stops claiming. `BlocksEscape` also stays
  true until the Escape that ended the typing is released, because the menu host checks the key LEVEL
  (`Keyboard.GetState().IsKeyDown`) and would otherwise close the workshop on the next frame.

## Common mistakes (compile but fail in-game)
- A box too narrow for its text (the user's bug, 2026-11-11: 32 px coin boxes): `TrimDisplayIfOverElementDimensions` drops
  characters from what is SHOWN until the inner UITextBox's MinWidth (text width + that box's own left/right padding) fits
  the bar, so only the narrowest digits stayed visible. Size narrow boxes with `TextInputBox.WidthToShow(sample)` (reads
  the inner box's padding, measures with FontAssets.MouseText) or `NumberField(..., boxWidth: null)` (fits Max's digits
  in the widest digit). Fix tested in-game 2026-11-11: works.
- Reverting or reformatting the text inside `OnEndTakingInput` / `OnCanceledTakingInput`: the bar's `SetContents(typed)`
  runs right after and puts the typed text back.
- Forgetting the host's `TextInputFocus.BeginUpdate()` / `BlocksEscape` guard: Escape cancels the typing AND closes the
  workshop (menu) or the top popup (arena).
- Expecting the bar to start typing when clicked: it doesn't (see above).
- UNVERIFIED: the bar's own layout inside a 28 px box (UITextBox padding, vertical centring of the text).

## Real examples in this repo
- Content/UI/Components/TextInputBox.cs, NumberField.cs, TextInputFocus.cs
- Content/UI/Components/ParameterControls.cs (`IntControl.Field` -> NumberField)
- Content/Workshop/WeaponState.cs (`DamageParameter`), shown by Content/UI/ControlPanels/ItemStatsPanel.cs
- Content/UI/WorkshopMenuSystem.cs, Content/UI/WorkshopWorldUISystem.cs (Escape guards)
- Added 2026-11-11 (step 2, tested in-game 2026-11-11: works; the mechanism above is unchanged): `NumberField(label, value, min,
  max, boxWidth)` and `NumberField.LabelColor`; Content/UI/Components/CoinPriceField.cs (four narrow NumberFields,
  `IntControl.Coins`) for the sell price.
- Added 2026-11-14 (not tested in-game; same mechanism): Content/UI/Components/DecimalField.cs (NumberField's twin for
  floats: digits, '.', '-' when Min < 0, invariant parse, clamp + round to `Decimals`, `SetValue` / `SetRange`,
  `Enabled` false = box ignores the mouse + dark overlay), used by the automation point popup.
- Added 2026-11-11 (step 3, tested in-game 2026-11-11: works; same mechanism): Content/UI/Components/TextField.cs (label + a
  TextInputBox filling the line, `ValueChanged(string)`, `SetValue`), the control of a `TextParameter` (the weapon's
  Name: letters, spaces, ' and - are typed, so in a world more keys than digits must stay away from keybinds).
