# Sprite selection menu (the sprite list after the selection cards)

Status: BUILT, tested in-game 2026-11-12 (works), on `feature/ui-redesign` as section 4 lists, after SelectionCards.
Deviations: the x2 rule (Q1) is "the doubled sheet fits the strip's height" (`texture.Height * 2 <= strip height - insets`,
i.e. under half the strip's usable height, so an upscaled sheet is never cropped by its own upscale); the sheet inset is
on all four sides, not only top-left; rows also override `UIElement.CompareTo` by file name so `UIList`'s own sort can't
reorder them; the texture cache was already `Previewer/PreviewTextureCache`, used as is.
Sketch: `Plans/SpriteSelectionCardsMenuDesign.png`
(`SpriteSelectionCardsExcalidrawFile.excalidraw`). Written by a `tmod-expert` (Fable) pass that read the code; the user
answered the open questions on 2026-11-12 (see "Decisions (the user)" below; they override the text further down where
the two differ).
Builds on `Plans/SelectionCards.md` (also not approved): this is the screen a leaf card (Weapons > Melee) opens.
Fixes TODOS.md's QA finding "large sprites are overflowing in the sprite selection menu. Cut them instead if they are
bigger than their container. The names of the files are very tiny too."

## Decisions (the user, 2026-11-12)

The open questions at the end, answered: the recommended answer for all of them except:

- **Q1, sheet scale**: take the alternative too: sheets whose height is under half the row are drawn at x2 (integer
  upscale, so small sprites aren't dots); everything else 1:1 from the top-left, 80 px rows, 8 px inset.
- **Q7, breadcrumb suffix**: keep it, worded "Select a sprite" ("Create > Weapons > Melee: Select a sprite"), not
  dropped. `Plans/SelectionCards.md` updated to match.

## What the sketch says

- A window titled "Sprites in //current path" (centred, smaller than the row text).
- A vertical list of rows, one per sprite file, full width. Measured in the Excalidraw file: the window is 690 x 715,
  a row 647 x 80, the name column ~115 px (18 %) with a vertical divider, the rest is the sheet.
- Each row: the file name on the left (wrapped on two lines in the sketch), a divider, then the sprite sheet drawn at
  its natural size from the top-left, "clips out whatever overflows": the first row's big sheet is cut at the row's
  bottom edge, the second row's small sprites (43 x 30, 62 x 57, 120 x 22 in the sketch) show whole.
- No Cancel button under the list and no back button inside this window (SelectionCards decision 7: the card window's
  header owns Back).

## Today's code (what the sketch replaces)

- `Content/UI/Windows/SpritePickerWindow.cs`: optional title, `UIList` + `UIScrollbar` of `SpriteSelectionCard`s,
  one per `WeaponCompiler.FetchUploadedWeaponSprites(class)` (= `*.png` in `Main.SavePath/ZensWeaponWorkshop/InputFolder/<class>`,
  the folders `ZensLiveWorkshop.SetupProductionDataFolders` creates on load). Clicking a card opens
  `SpriteCutterWindow` as a `ModalPopup` over the picker; Confirm -> `SpriteChosen(path, cut)`, Cancel -> back to the
  list. Optional Cancel button (`Cancelled`, `ICancellable` for Escape). Two owners: `ClassSelectionWindow`
  (-> `CreationSelectionWindow` once SelectionCards is built: stores the cut in `WorkshopValues.ProjectileSpriteCut`,
  raises its event, `WorkshopUIState.GetOutputDestination` follows) and `TransformBlock.OpenSpritePicker` (in a
  `PickerWidth x PickerHeight` popup panel = cutter size + padding, `showCancelButton: true`).
- `Content/UI/Windows/SpriteSelectionCard.cs`: a 60 px `UIPanel` with a 48 x 48 `UIImage` and the name at text scale
  0.45. Its problems are the QA finding: `UIImage` draws the texture at full size whatever the element's 48 px, nothing
  clips inside the card (only the `UIList` clips at its own edges), so big sheets spill over the neighbours; the name is
  tiny; the `Texture2D` loaded in `OnInitialize` is never disposed (one leak per card per opening).

## 1. Decisions this proposal makes (change them in the open questions)

1. **Keep `SpritePickerWindow` as the reusable list** (both owners keep working, the cutter flow is untouched): the
   change is a new row element, a header line and three states (empty, unreadable file, current sprite).
2. **The sheet is drawn 1:1, anchored top-left, cropped to the row**, never scaled down. A row is a recogniser ("is this
   the file I mean?"), the cutter is the viewer (whole sheet scaled to fit + grid). 1:1 in UI pixels is the size the
   sprite has in-game at 100 % UI scale, which is what the arena uses (`ArenaUIScale`); in the menu it follows the
   player's UI scale like everything else.
3. **Cropping by source rectangle, not by scissor** (option A below): no `OverflowHidden` needed, nothing unverified.
4. **One shared texture per file through `PreviewTextureCache`** (keyed by path + last write time, never disposed,
   survives file replacement) instead of a fresh `Texture2D` per card: the leak goes away and a re-exported PNG shows
   its new version on the next Refresh.
5. **Row height 80 px, name column 120 px** (the sketch's proportions at the arena's 940 px window), constants in the
   row class, no percentages: a narrower host (the Transform Block's 584 px popup) keeps a readable name column and only
   the sheet area shrinks.

## 2. UI pieces

New folder `Content/UI/SpritePicker/` (namespace `ZensLiveWorkshop.Content.UI.SpritePicker`); `SpritePickerWindow.cs`
moves there from `Windows/` (it is a reusable list, not a step window; the two owners update their `using`).

- **`SpriteFileRow : UIPanel`** (replaces `SpriteSelectionCard`; `WithPadding(0)`, height `RowHeight = 80`,
  width Fill). Inside, a `Row(0)` with `AutoHeight = false`, height Fill:
  - name: `UIText` at `NameTextScale` (~0.85, the config menus' size; the QA finding), width `NameColumnWidth = 120`,
    `VAlign 0.5`, left inset `NameInset`; the text is the file name without extension, shortened with "..." to the
    column (measured with `FontAssets.MouseText.Value.MeasureString` like `NumberField`/`TextInputBox` do) and the
    full file name shown as a tooltip on hover (`Main.instance.MouseText`, as `ActionBlockButton`). Measuring rather
    than `IsWrapped` because a `UIText` grows its own minimum width from its text (ui-factory-layout "common
    mistakes"), which would push a long name over the divider.
  - divider: `Row.InsertSpace(DividerWidth, withSeparator: true)` (the vertical `Separator` the `Row` already draws).
  - sheet: **`SheetPreviewStrip`** as the filling child (takes the remaining width).
  - under the name (second line, `SizeTextScale` ~0.6, grey): "W x H px" so a cropped sheet still tells its size.
  States: idle = `UIPanel` default colours; hover = `LabeledButton`'s hover background (brighter, same tones as the
  rest of the UI); current = `LabeledButton.SelectedBackground` (gold) when the row's file is the one in use (see
  `currentPath` below); unreadable = greyed text, the strip shows "Can't read this image" instead of a sheet, no click.
  Event `Selected(string path)` raised from `OnLeftClick` on the panel (ui-child-events); children have
  `IgnoresMouseInteraction = true` so the panel is the one click target (as `LabeledButton`).
- **`SheetPreviewStrip : UIElement`**: draws the texture at scale `SheetScale = 1` from its top-left corner plus
  `SheetInset` (8 px), showing only the part that fits: `visible = min(texture size, area size - inset)`;
  `spriteBatch.Draw(texture, new Rectangle(area.X + inset, area.Y + inset, visible.W, visible.H), new Rectangle(0, 0,
  visible.W, visible.H), Color.White)` (the `(Texture2D, Rectangle, Rectangle?, Color)` overload `FramePreview` uses).
  `OverrideSamplerState = SamplerState.PointClamp` like `SpriteSheetView`, so a later integer `SheetScale > 1` stays
  crisp. A null texture draws the "can't read" text. With a non-1 integer scale the source rectangle is
  `visible / scale`. No `OverflowHidden`, no scissor: the crop is in the draw call itself.
  - Options considered for the clipping, since the sketch's note is the whole point of the row:
    - **A. Source-rectangle crop (recommended)**: one `Draw` call, works inside any parent, nothing to verify beyond
      APIs already used in the repo. Trade-off: it only crops axis-aligned, unrotated draws, which is all a row needs.
    - B. `OverflowHidden` frame + the strip as a child (ui-clip-viewport, DRAFT): what the graph view does and uses
      in-game, but the pattern is unpromoted, the scissor restarts the SpriteBatch per row (one per visible row per
      frame) and nested scissors inside the `UIList`'s own clip are the UNVERIFIED part. Only worth it if rows later
      draw things a source rectangle can't crop (rotated frames, overlays).
    - C. Scale to fit the row (`TextureFit.FitInto`): contradicts the sketch (tall sheets become 1-2 px strips) and
      hides the one thing the 1:1 view gives, the true size. Rejected.
- **`SpritePickerWindow`** (changed, same public surface + two additions):
  - Header line (the sketch's title) as a `Row`: the title text filling the width, centred, `TitleTextScale`:
    "Sprites in {folder}" where `{folder}` is the input folder relative to `Main.SavePath`
    (`Path.GetRelativePath`, .NET: "ZensWeaponWorkshop\InputFolder\Melee"), full path as a hover tooltip; a
    **Refresh** `LabeledButton` at the right end that rescans the folder and rebuilds the rows. The existing `title`
    constructor argument becomes the line's text when given (Transform Block keeps "Sprite to transform into") and
    the folder line is added under it, or the folder line is the title when none is given (open question 6).
  - Rows: `UIList` + `UIScrollbar` as today (ui-scroll-grid says UIList for one item per row), `ListPadding =
    RowSpacing` (the sketch's ~10 px between rows). Rows are built by a `RebuildRows()` used by `OnInitialize` and
    Refresh (`_list.Clear()` then `Add` per file). File scan stays `WeaponCompiler.FetchUploadedWeaponSprites`,
    sorted by name (`Directory.GetFiles` order is not guaranteed).
  - Empty state: when there are no files, the list holds one non-clickable row-sized panel with
    "No .png files yet. Put your sprite sheets in {full path} and press Refresh." (`IsWrapped = true` as
    `FlowNodeConfigMenu` does, this text has room).
  - New optional constructor argument `string currentPath = null`: the file already in use, its row drawn as current
    (the card flow passes `WorkshopValues.RuntimeProjectileTexturePath` when re-entering the step, the Transform Block
    its `Sprite?.FilePath`).
  - Textures: `PreviewTextureCache.Get(path)` per row (null -> the unreadable state; today a bad PNG throws in
    `TextureFileLoader.Load` and takes the whole picker down). The cutter keeps loading and disposing its own copy for
    now (unchanged); switching it to the cache too is a one-line follow-up.
  - Click on a row -> `OpenSpriteCutter(path)` exactly as today (modal over the picker, Confirm -> `SpriteChosen`,
    Cancel -> the list as it was, scroll position kept because nothing is rebuilt).
- Sizes in both hosts (UI scale 100 % in the arena): `ArenaLeftPart` window = 50 % of the screen minus the 10 px
  margins = 940 x 1060 at 1080p, minus the card window's header row -> ~11 rows of 80 px + spacing visible, the sheet
  area ~780 px wide. `FullScreen` = 90 % x 80 % of the screen (1728 x 864 at 1080p): same rows, a wider sheet area
  (~1560 px) so most sheets show whole; the rows stay full width (a row per line reads fine; no need to cap the width).
  Transform Block popup: 584 x 584 inside the workshop window -> sheet area ~430 px, 4-5 rows; the cutter (560 x 560)
  still fits, which `SpritePickerWindow`'s doc already requires.

## 3. Fit with SelectionCards.md (and the conflicts)

- The card window's header row (Back button + breadcrumb) stays the only window header; the sprite picker's own title
  line sits under it, inside the content area, so the two say different things: the breadcrumb says where you are
  ("Create > Weapons > Melee"), the picker says which folder on disk to put files in ("Sprites in
  ZensWeaponWorkshop\InputFolder\Melee"). **Conflict 1**: SelectionCards gives the breadcrumb the suffix
  ": choose a sprite"; with the picker's own title that suffix is redundant. Recommended: drop it (open question 7).
  Decided (the user): keep it, worded ": Select a sprite".
- **Conflict 2, Back while the cutter is open**: the cutter is a `ModalPopup` appended to the picker, so it covers the
  picker only; the card window's header (a sibling in its `StackPanel`) stays clickable, and Back would pop the level
  under an open cutter (the popup goes with it, the cutter's texture is never disposed by its handler). Recommended
  rule: Back first does what Escape does, `ModalPopup.FindTopmost(this)?.TryCancel()` on the card window; only when
  nothing was open it pops a level. One rule for both keys, no structural change (open question 8).
- No Cancel button in the card flow (Back replaces it, as the sketch shows); the Transform Block popup keeps
  `showCancelButton: true`, it has no header.
- Leaving the picker and coming back (Back to the Weapons level, Melee again) builds a new picker, which rescans the
  folder: files dropped in between show without pressing Refresh.
- `TransformBlock.PickerTitle` keeps working; the Transform Block needs no other change besides the `using`.

## 4. Files

- Added: `Content/UI/SpritePicker/SpriteFileRow.cs`, `Content/UI/SpritePicker/SheetPreviewStrip.cs`.
- Moved: `Content/UI/Windows/SpritePickerWindow.cs` -> `Content/UI/SpritePicker/SpritePickerWindow.cs` (changed as in
  section 2).
- Changed: `Content/ActionBlocks/Blocks/TransformBlock.cs` (`using`, `currentPath: Sprite?.FilePath`);
  `Content/UI/Windows/ClassSelectionWindow.cs` or `CreationSelectionWindow.cs` if SelectionCards is built first
  (`using`, `currentPath`, the Back rule); `Content/CodeGeneration/WeaponCompiler.cs` (`FetchUploadedWeaponSprites`
  sorted); docs `CLAUDE.md` (the `UI/` listing: `SpritePicker/`), `TODOS.md` (the QA finding marked done);
  patterns: `ui-texture-fit-overlay.md` (a "draw 1:1 and crop with the source rectangle" section + the strip as a
  real example), `ui-modal-popup.md`, `ui-factory-layout.md`, `texture-file-io.md`, `ui-scroll-grid.md`
  (they name `SpritePickerWindow` / `SpriteSelectionCard` by path).
- Removed: `Content/UI/Windows/SpriteSelectionCard.cs`.
- No new pattern: the crop is a variant of ui-texture-fit-overlay, the list is the existing UIList use. The
  `PreviewTextureCache` reuse from the UI side is worth a line in `texture-file-io.md` ("Common mistakes: loading the
  file every time the list opens: use PreviewTextureCache").

Patterns: VERIFIED `in-game-ui.md` (both hosts, Escape); DRAFT `ui-factory-layout`, `ui-scroll-grid` (UIList
guidance), `ui-texture-fit-overlay`, `ui-modal-popup`, `ui-child-events`, `ui-dimension-timing`, `texture-file-io`,
`ui-group-box` (Row/StackPanel sizing notes); `ui-clip-viewport` only if option B is chosen.

Unproven in-game for this use (nothing invented): `OverrideSamplerState = SamplerState.PointClamp` (same UNVERIFIED
note as `SpriteSheetView`; irrelevant at scale 1); the `UIList`'s own clip cutting a row's `DrawSelf` cleanly at the
list's top/bottom edge while scrolling (vanilla `UIList` sets `OverflowHidden`, the `StackPanel` doc relies on it, the
action block picker and timeline lanes scroll fine, but no row has drawn a texture in `DrawSelf` yet); `UIText`
minimum-width behaviour (why the name is measured and shortened); `Main.instance.MouseText` from the main-menu
workshop (same note as SelectionCards); `Path.GetRelativePath` (.NET, not tModLoader; confirmed to exist in .NET 8).
Optional and UNVERIFIED: `Terraria.Utils.OpenFolder(string)` for an "Open folder" button (tModLoader's "Open Mod
Sources" button uses something like it; the name is from memory and must be checked in the dll before use).

## Open questions for the user (each with the recommended answer)

1. **Row height and sheet scale.** Recommended: 80 px rows (the sketch), the sheet at 1:1 from the top-left with an
   8 px inset. Alternative: integer upscale (x2) for sheets whose height is under half the row, so 16 px sprites
   aren't dots; costs one constant and the `visible / scale` source rectangle. Not recommended at first: 1:1 is
   simpler to reason about ("what you see is the in-game size at 100 % UI scale").
2. **Horizontal overflow: clip or scroll?** Recommended: clip (the sketch), no horizontal scrolling; the cutter is
   where the whole sheet is seen. A wide sheet shows its first frames, which is enough to recognise it.
3. **Long file names.** Recommended: one line at ~0.85 scale, shortened with "..." to the 120 px column, the full name
   as a hover tooltip; the "W x H px" line under it. Alternative: two wrapped lines like the sketch (needs a measured
   line breaker since `UIText.IsWrapped` can't be bounded to the column reliably); more code for names that are rarely
   that long.
4. **Empty folder.** Recommended: one message row "No .png files yet. Put your sprite sheets in {full path} and press
   Refresh." plus the Refresh button in the header. Alternative: just an empty list (today), which looks broken.
5. **Hover and current look.** Recommended: hover = brighter panel (the `LabeledButton` tones); the sprite already in
   use (re-entering the step, or a Transform Block that has one) drawn gold like a selected `LabeledButton`; no other
   persistent selection, since a click opens the cutter at once. Alternative: no "current" state (one argument less).
6. **"Current path": full or relative?** Recommended: relative to `Main.SavePath` ("Sprites in
   ZensWeaponWorkshop\InputFolder\Melee"), the full path as a hover tooltip; the full path is ~100 characters and
   doesn't fit the arena half at a readable size. Later nice-to-have: an "Open folder" button (UNVERIFIED API above).
   For the Transform Block popup, the given title ("Sprite to transform into") on the line and the folder as a second,
   smaller line.
7. **Breadcrumb suffix** (SelectionCards: "Create > Weapons > Melee: choose a sprite"). Recommended: drop ": choose a
   sprite", the picker's "Sprites in ..." line says it.
8. **Back while the cutter is open.** Recommended: Back cancels the cutter first (same as Escape), a second Back pops
   the level. Alternative: host the cutter popup over the whole card window (covers Back) by giving the picker an
   `IPopupHost`; more wiring and the Transform Block path would differ.
9. **Refresh when files change.** Recommended: a Refresh button + a rescan every time the picker is (re)built; the
   texture cache picks up replaced files by their write time. Alternative: a `FileSystemWatcher` (.NET) that
   auto-refreshes; its events arrive on another thread, so the rebuild must go through `DeferredUIActions.Enqueue`,
   and the watcher needs disposing with the picker. Possible later, not needed to remove the test loop today.
10. **Sheets with huge dimensions** (a 2048 x 2048 sheet). Recommended: load them anyway (the cutter needs the texture
    regardless), the row shows the top-left corner and the "W x H px" line says how big it is; they stay in the cache
    (VRAM) until the game closes. Alternative: a `MaxPreviewPixels` cap above which the row shows "too large to
    preview (W x H)" and loads nothing until clicked; only needed if someone drops photos in the folder.
11. **Unreadable files** (a .png that isn't one, locked by another program). Recommended: the row stays in the list,
    greyed, "Can't read this image" in the strip, not clickable; today the picker crashes. Alternative: skip the file
    silently (the user then wonders where it went).
12. **Folder move** of `SpritePickerWindow` into `Content/UI/SpritePicker/`. Recommended: yes, with the two new
    classes next to it (mirrors SelectionCards' `Content/UI/SelectionCards/`). Alternative: keep it in `Windows/` and
    put the row and strip there too (no `using` changes).
13. **Sorting.** Recommended: by file name, ordinal ignore case. Alternative: newest first (helps "the file I just
    exported"), but the order would change under the user's feet on every Refresh.
