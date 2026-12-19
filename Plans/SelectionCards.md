# Selection cards (replaces the class selection window)

Status: BUILT, tested in-game 2026-11-12 (works). Sketch: `Plans/SelectionCardsDesign.png`
(`SelectionCardsExcalidrawFile.excalidraw`). Written by a `tmod-expert` (Fable) pass that read the code; the user
answered its questions and approved it; built on `feature/ui-redesign` as section 4 lists (pattern `ui-selection-cards.md`,
DRAFT). Deviations from the text below: the breadcrumb suffix is ": Select a sprite" (decided in
`Plans/SpriteSelectionMenu.md`); Back = `ModalPopup.FindTopmost(window)?.TryCancel()` first (the sprite cutter), then
one level up (SpriteSelectionMenu section 3, conflict 2); at the root the hidden Back button leaves an empty space of
its width so the breadcrumb doesn't jump between levels.

## Decisions (the user, 2026-11-12)

1. **Both hosts**: one card-selection step for the main-menu workshop (`WorkshopUILayout.FullScreen`) and the arena
   (`ArenaLeftPart`), replacing today's class selection everywhere (overrides StageMode decision 4 for this window).
2. **Upcoming cards**: not clickable, "Coming soon" tooltip on hover. Upcoming = Boss, Biomes, Other, and under
   Weapons: Ranged, Magic, Summon (black until finished, even though Ranged/Magic can be picked today). Only
   Weapons -> Melee is active.
3. **Card art**: vanilla sprites for now; the user replaces them with their own art later.
4. **Process**: proposal first, code after approval.
5. **Menu, right side** at the card step: left empty for now (the menu's previewer only exists in the workshop window).
6. **Upcoming look**: black card, the art as a barely visible dark silhouette, label in grey.
7. **Back arrow**: hidden at the top level (nothing to undo there).
8. **Boss art**: the trophy item (`ItemID.EyeofCthulhuTrophy`), not the NPC sprite.
- Keep the HUD button ("Test in world"); `ArenaUIDesign.PNG`'s "ESC to test in world" box is outdated (StageMode decision 2).

## 1. Category tree as data

New folder `Content/Workshop/Categories/` (namespace `ZensLiveWorkshop.Content.Workshop.Categories`):

- `CreationCategory`: one card / tree node, immutable: `Key` (stable string, e.g. `"Weapons"`, `"Weapons.Melee"`),
  `Label` (English), `Art` (`CardArt`), `AccentColor` (card background while active), `Upcoming` (bool),
  `Children` (`IReadOnlyList<CreationCategory>`, empty for a leaf), `WeaponClass` (`SupportedWeaponClass?`: what a
  leaf sets; null on non-leaves and upcoming nodes).
- `CardArt`: which picture, as data, no UI types: `CardArt.Item(int itemId)` now, `CardArt.ModTexture(string path)`
  later for the user's art. Resolved to an `Asset<Texture2D>` only by `TextureFetcher`.
- `CreationCatalog`: `static readonly CreationCategory Root`, the whole tree in one declaration:

```
Root
  Weapons  (active)
    Melee   (active, leaf -> SupportedWeaponClass.Melee)
    Ranged  (upcoming)
    Magic   (upcoming)
    Summon  (upcoming)
  Boss     (upcoming)
  Biomes   (upcoming)
  Other    (upcoming)
```

- Turning Boss on later = drop `Upcoming` and give it children or a leaf. A new leaf kind (boss, biome) = one more
  nullable leaf property plus one `case` where the window handles a leaf.
- `SupportedWeaponClass` stays (Melee, Ranged, Magic): their folders and codegen keep working, only the cards are
  upcoming. Summon is NOT added to the enum (member names are folder names created on mod load).
- Leaf selected = today's click: `WorkshopValues.SelectedWeaponClass = leaf.WeaponClass.Value`, then that class's
  `SpritePickerWindow` opens in the same place; its `SpriteChosen` sets `WorkshopValues.ProjectileSpriteCut` and the
  window's event goes to `WorkshopUIState.GetOutputDestination`. The output-folder step and the rest are unchanged.

## 2. UI pieces

New folder `Content/UI/SelectionCards/`:

- **`SelectionCard : UIPanel`** (padding 0). `DrawSelf` (after base): art fitted with `TextureFit.FitInto`
  (whole-number upscale), a label bar = child `UIPanel` across the lower part (~62-80% of the height, art continues
  below) with a centred `UIText`; bar and text `IgnoresMouseInteraction = true`. States: active idle =
  `BackgroundColor = AccentColor`, art white; active hover = brighter + gold border (`LabeledButton` colours);
  upcoming = black background, art tinted near-black (silhouette), grey label, no highlight, hover
  `Main.instance.MouseText("Coming soon")`, click does nothing. Event `Selected(CreationCategory)` from `LeftClick`
  only when active (ui-child-events).
- **`SelectionCardGrid : UIElement`**: one level = one node's `Children`. `ScrollRefreshingGrid` (`UIGrid`) +
  `UIScrollbar` (option B; rejected: fixed 2 x 2 percent layout, StackPanel rows). Sizing (constants in the class):
  ~~`Columns = 2`; `cardWidth = clamp(..., 140, 300)`; `cardHeight = cardWidth * 1.1`; grid top-left.~~ Changed after
  the first in-game look (the user, 2026-11-12: "take the entire space", no empty chunk on the right): the cards fill
  the whole area; the column count is the one whose cells are closest to the 1.1 shape (wide menu window: 1 row of 4;
  arena half: 2 x 2); min 140 x 140, below that rows keep 140 px and scroll; no max.
- **`Content/UI/Windows/CreationSelectionWindow : UIElement`** (replaces `ClassSelectionWindow`): background `UIPanel`
  with a `StackPanel`: header `Row` (back button + path title: "Create" / "Create > Weapons" /
  "Create > Weapons > Melee: Select a sprite"; wording decided by the user in `Plans/SpriteSelectionMenu.md` Q7), then the content area: a `SelectionCardGrid` or the
  `SpritePickerWindow`. Navigation = `Stack<CreationCategory>`: non-leaf click pushes + rebuilds; leaf click sets the
  class and shows the sprite picker; Back pops one level (sprite picker -> Weapons level -> root); hidden at the root.
  Back button = `LabeledButton("<", ...)` (no arrow texture in the repo yet). Event `SpriteSelected(string path)`
  (today's `CardSelected`), wired in `WorkshopUIState` as now.
- Layouts: no layout parameter, `WorkshopUIState.SizeWindow` places it. Arena: left 0.5 of the screen (~940 px at
  1080p: two 300 px cards; the 560 x 560 sprite cutter still fits). Menu: 90% x 80% window, cards capped, top-left,
  right part empty (decision 5).

## 3. Card art (vanilla items, via `Main.instance.LoadItem` + `TextureAssets.Item`, as in `TextureFetcher`)

| Card | Texture |
|---|---|
| Weapons | `ItemID.TerraBlade` |
| Boss | `ItemID.EyeofCthulhuTrophy` |
| Biomes | `ItemID.WorldGlobe` |
| Other | `ItemID.GoldChest` |
| Melee | `ItemID.NightsEdge` |
| Ranged | `ItemID.Megashark` |
| Magic | `ItemID.WaterBolt` |
| Summon | `ItemID.StardustDragonStaff` |

ItemID names from memory; the compiler checks them.

## 4. Files

- Added: `Content/Workshop/Categories/CreationCategory.cs`, `CardArt.cs`, `CreationCatalog.cs`;
  `Content/UI/SelectionCards/SelectionCard.cs`, `SelectionCardGrid.cs`; `Content/UI/Windows/CreationSelectionWindow.cs`;
  pattern `ui-selection-cards.md` (DRAFT) + its SKILL.md row.
- Changed: `Content/UI/WorkshopUIState.cs` (`_classMenu` field/type, event name, doc), `Content/UI/TextureFetcher.cs`
  (`GetCardArt(CardArt)` replaces `GetMenuCreationCardTexture`); comments in `WorkshopValues.cs`,
  `SpritePickerWindow.cs`, `TimelineControlPanel.cs`, `ActionBlockPicker.cs`, `SupportedWeaponClass.cs`; docs
  `CLAUDE.md`, `TODOS.md` (Ranged/Magic line), `Plans/StageMode.md` (decisions 4/5 note); patterns naming
  `ClassSelectionWindow`: `ui-clip-viewport.md`, `ui-child-events.md`, `ui-scroll-grid.md`, `ui-factory-layout.md`,
  `code-generation.md`, `parameters.md`.
- Removed: `Content/UI/Windows/ClassSelectionWindow.cs`.

Patterns: VERIFIED `in-game-ui.md`, `ui-group-box.md`; DRAFT `ui-factory-layout`, `ui-scroll-grid`,
`ui-texture-fit-overlay`, `ui-item-button-clicks`, `ui-child-events`, `ui-dimension-timing`,
`ui-container-insertchild`.

Unproven in-game for this use (nothing invented): `OverrideSamplerState = SamplerState.PointClamp` for crisp art;
`UIGrid` insertion order / per-frame `Recalculate`; drawing a texture tinted near-black as a silhouette;
`Main.instance.MouseText` from the main-menu workshop (used there by `ActionBlockButton`); the eight ItemID names.
Possible follow-ups (not in scope): Escape = back in the arena, a click sound, the real boss NPC sprite.
