# Pattern: A titled section of controls (GroupBox)

Status: VERIFIED
Verified on: tested in-game by the user on 2026-11-11 (tModLoader 2026.9), menu and arena (item stats step 2). Earlier note: Compiles on tModLoader TML_2026_09 (2026-11-11). Plain repo UI code: the only
vanilla members are `UIText`, `TextureAssets.MagicPixel` and `SpriteBatch.Draw`, used the same way as `Separator`.

## Use when
A panel has several groups of controls that belong together (the Stats panel: Combat, Use, Item, Shop, Projectile):
each group gets a coloured header bar with its title and a body you fill like a StackPanel.

## Don't use when
- A single list of controls: a plain `StackPanel`.
- Controls side by side without a title: a `Row`.

## Code
```csharp
GroupBox group = new GroupBox("Combat");                       // padding = GroupBox.DefaultPadding (6) around the body
new ParameterEditor(group.Body, settings, ParameterEditor.ControlGap, only: WeaponState.CombatParameters,
    popupHost, fillWidth: true);                                // or group.InsertChild(control) / group.InsertSpace(px)
group.SetTitle("Use  (3.0 swings/s)");                          // any time, e.g. from the owner's Update

// Either: size it yourself (wide row: every group as tall as the panel)
row.InsertChild(group.WithSize(Dim.Of(-gapShare, share), Dim.Fill()));
// Or: exactly as tall as its content (tall layout: rows of two, Row.AutoHeight takes the tallest)
group.WithWidth(Dim.Of(-gapShare, share));
group.FitHeight();                                              // Height = HeaderHeight + 2 * padding + Body.ContentHeight
row.InsertChild(group);                                         // AFTER FitHeight: Row.AutoHeight reads Height.Pixels on insert
```

## Why it works / undocumented details
- The body is a `StackPanel` placed under the header, sized `Fill(-2 * padding)` x `Fill(-(HeaderHeight + 2 * padding))`,
  so it follows whatever size the box gets.
- `FittedHeight` uses `StackPanel.ContentHeight` (children's pixel heights + `ChildGap` between them), which works right
  after the children are inserted, before any layout pass (ui-container-insertchild.md).
- The title's pixel height is only known after layout: `Recalculate` centres it on the header bar.
- `Append` / `RemoveAllChildren` are `[Obsolete(error)]` like StackPanel/Row (ui-container-insertchild.md).

- StackPanel keeps its children in insertion order: its inner UIList has `ManualSortMethod = _ => { }` (2026-11-14).
  UIList sorts by CompareTo on every Add and UIElement.CompareTo is 0 for all, which List.Sort only leaves in order
  for 16 items or fewer; tModLoader's UIList docs (UIList.TML.cs) give this empty sort for lists filled in order.

- Hand-drawn border (2026-11-18, DRAFT, not tested in-game): DrawSelf insets the header and body fills by the
  border's thickness - 1 and then draws `ArtBorderStyle.Current` around the whole box (ui-art-border.md); the title is
  centred on the part of the header the border leaves. The border (6 px) fits inside `DefaultPadding` (6).

## Common mistakes (compile but fail in-game)
- Calling `FitHeight` before filling the body, or a ParameterEditor rebuild (a `VisibleWhen` change) that changes
  the content height: the box keeps its old height and clips (the body's list hides overflow). Call `FitHeight` again
  and recalculate the parent. The Stats panel's groups have no `VisibleWhen` rules today.
- Children with percent heights: they don't count in `ContentHeight`.

## Real examples in this repo
- Content/UI/Components/Layout/GroupBox.cs
- Content/UI/ControlPanels/ItemStatsPanel.cs (wide row in the menu, two per row in the arena)
