# Pattern: Choosing one of many options from a list (Dropdown)

Status: VERIFIED
Verified on: tested in-game by the user on 2026-11-11 (tModLoader 2026.9), menu and arena (item stats step 2). Earlier note: Compiles on tModLoader TML_2026_09 (2026-11-11). No new tModLoader API: built
from repo components (`LabeledButton`, `StackPanel`, `ModalPopup`, `IPopupHost`, `ICancellable`, `DeferredUIActions`).
`Terraria.GameContent.UI.ItemRarity.GetColor(int)` (the rarity colours) is public static in tModLoader.dll 2026.9
(metadata, and it compiles); its result (it pulses with `Main.mouseTextColor`) is not checked in-game.

## Use when
An option with too many choices for a row of buttons (the 13 rarities). In parameters: an `OptionParameter` with
`Presentation = OptionPresentation.Dropdown` (and optionally `OptionColors`), shown by a `ParameterEditor` /
`ParameterControls.Create` that has an `IPopupHost`.

## Don't use when
- 2-4 options: `OptionToggle` (all visible, one click).
- No popup host is available: ParameterControls falls back to the `OptionToggle` row by itself.

## Code
```csharp
Dropdown dropdown = new Dropdown(label, optionLabels, selectedIndex, buttonWidth, popupHost, index => colorOrNull);
dropdown.SelectionChanged += index => ...;

// Inside Dropdown: open the list under the button
DropdownList list = new DropdownList(_options, SelectedIndex, _buttonWidth, _optionColor);   // UIPanel, ICancellable
list.Picked += index => Close(list, index);
list.Cancelled += () => Close(list, null);                      // Escape (arena) or a click outside (ModalPopup anchored)
_popupHost.ShowPopupAt(list, _button.GetDimensions().ToRectangle());

private void Close(DropdownList list, int? picked) => DeferredUIActions.Enqueue(() =>
{
    _popupHost.ClosePopup(list);                               // never removed inside its own click event
    if (picked.HasValue) Select(picked.Value);
});

// A panel whose controls are built before the window hands it its host (OnInitialize runs on Activate, WorkshopWindow
// sets IPopupHostUser.PopupHost right after): give the controls a relay that asks for the host when they open
private sealed class PopupHostRelay : IPopupHost { ... _panel.PopupHost?.ShowPopupAt(content, anchor) ... }
```

## Why it works / undocumented details
- The list is shown by the window (`WorkshopWindow.ShowPopupAt` -> anchored `ModalPopup`, ui-modal-popup.md), so it
  is drawn over everything and isn't clipped by the small panel (the menu's 200 px Stats panel); it opens upward when
  there is no room below.
- The anchored popup's full-size transparent backdrop takes every click outside the list (and over the button itself),
  so a second click on the button closes the list instead of opening another one.
- Option colours are read every frame (`Update`), so pulsing colours stay live.
- In the arena, Escape cancels the topmost popup (`WorkshopWorldUISystem`, `ICancellable`); in the menu, Escape still
  closes the whole workshop, as with every popup there.

## Common mistakes (compile but fail in-game)
- Closing the popup directly from the option's click handler: removing elements during their own event (ui-child-events.md).
- An enum with a negative member: options and labels shift (parameters.md, Common mistakes).

## Real examples in this repo
- Content/UI/Components/Dropdown.cs (Dropdown + DropdownList)
- Content/Workshop/WeaponState.cs (`RarityParameter`), Content/UI/ControlPanels/ItemStatsPanel.cs (`PopupHostRelay`)
