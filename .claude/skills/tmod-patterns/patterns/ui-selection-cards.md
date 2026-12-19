# Pattern: Selection cards (a tree of choices as card levels with a breadcrumb)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_09, 2026-11-12). Built from Plans/SelectionCards.md.

## Use when
The user picks what to create from a tree of categories (Weapons > Melee, later Boss, Biomes...), one level of big
picture cards at a time, with upcoming choices shown but not pickable, and a leaf opening the next step in place.

## Don't use when
- A flat list of a few text options: `Dropdown` (ui-dropdown.md) or `OptionToggle`.
- One item per row with a lot of text: `UIList` rows (SpritePicker/SpriteFileRow.cs).
- Adding a choice to the EXISTING tree: edit `CreationCatalog.Root` only (below), no UI code.

## Code
```csharp
// 1. The tree is data (Content/Workshop/Categories/): no UI types, so it can be saved, listed and tested.
public static readonly CreationCategory Root = new CreationCategory(RootKey, RootLabel, CardArt.Item(ItemID.HammerStatue), OtherAccent, children: new[]
{
    new CreationCategory("Weapons", "Weapons", CardArt.Item(ItemID.TerraBlade), WeaponsAccent, children: new[]
    {
        new CreationCategory("Weapons.Melee", "Melee", CardArt.Item(ItemID.NightsEdge), MeleeAccent, weaponClass: SupportedWeaponClass.Melee),   // leaf
        new CreationCategory("Weapons.Ranged", "Ranged", CardArt.Item(ItemID.Megashark), RangedAccent, upcoming: true),                          // "Coming soon"
    }),
    new CreationCategory("Boss", "Boss", CardArt.Item(ItemID.EyeofCthulhuTrophy), BossAccent, upcoming: true),
});
// CardArt.Item(itemId) now, CardArt.ModTexture("ZensLiveWorkshop/Content/Assets/<PLACEHOLDER>") for own art later;
// only TextureFetcher.GetCardArt(art) turns it into an Asset<Texture2D> (Main.instance.LoadItem + TextureAssets.Item,
// or ModContent.Request<Texture2D>).

// 2. A card = a UIPanel that draws its art after the panel and owns a label bar child (SelectionCards/SelectionCard.cs)
SetPadding(0f);
OverrideSamplerState = SamplerState.PointClamp;                          // crisp whole-number upscale (UNVERIFIED, as SpriteSheetView)
_labelBar = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Pct(LabelBarBottom - LabelBarTop)).WithTop(Dim.Pct(LabelBarTop)).WithPadding(0f);
_labelBar.IgnoresMouseInteraction = true;                                // the card is the one click/hover target
label.IgnoresMouseInteraction = true;
public override void LeftClick(UIMouseEvent evt) { base.LeftClick(evt); if (!Category.Upcoming) Selected?.Invoke(Category); }
protected override void DrawSelf(SpriteBatch spriteBatch)
{
    BackgroundColor = upcoming ? Color.Black : hovered ? accent * HoverBrightness : accent;
    BorderColor = hovered && !upcoming ? LabeledButton.SelectedBackground : Color.Black;
    if (upcoming && hovered) Main.instance.MouseText("Coming soon");
    base.DrawSelf(spriteBatch);                                          // panel first, art on top, the bar child last
    Rectangle area = GetInnerDimensions().ToRectangle(); area.Inflate(-ArtInset, -ArtInset);
    spriteBatch.Draw(_art.Value, TextureFit.FitInto(area, w, h, out _), upcoming ? UpcomingArtTint : Color.White);
}

// 3. One level = a scroll grid whose cards fill the whole area (SelectionCards/SelectionCardGrid.cs, ui-scroll-grid)
public override void Recalculate()
{
    base.Recalculate();                                                  // grid size valid from here (ui-dimension-timing)
    CalculatedStyle area = _grid.GetInnerDimensions();
    // Tries 1..n columns (cards >= MinCardWidth wide), rows share the height (>= MinCardHeight, else they scroll),
    // keeps the column count whose cell shape is closest to CardAspect: |log(h / w / CardAspect)|. Floored sizes,
    // so cols * w + (cols - 1) * CardGap <= width and UIGrid never wraps a row early.
    ChooseCardSize(_cards.Count, area.Width, area.Height, out float cardWidth, out float cardHeight);
    foreach (SelectionCard card in _cards) card.WithSize(Dim.Px(cardWidth), Dim.Px(cardHeight));
    _grid.Recalculate();
}

// 4. The window: a Stack<CreationCategory> is the whole navigation state (Windows/CreationSelectionWindow.cs)
private void Rebuild()                      // header + content rebuilt per level: a StackPanel can't swap one child
{
    _layout.Clear();
    _layout.InsertChild(BuildHeader());     // Row: Back (LabeledButton "<", or an empty space of its width at the root) + breadcrumb UIText
    _layout.InsertSpace(ContentGap);
    UIElement content = ShowingSpriteList ? BuildSpritePicker(Current) : BuildCardGrid(Current);
    _layout.InsertFillingChild(content.WithWidth(Dim.Fill()));
    _layout.Activate();
    _layout.Recalculate();
}
private void Enter(CreationCategory c) { if (c.IsLeaf) WorkshopValues.SelectedWeaponClass = c.WeaponClass.Value; _path.Push(c); Rebuild(); }
private void GoBack()
{
    if (ModalPopup.FindTopmost(this)?.TryCancel() == true) return;      // what Escape does first (the sprite cutter)
    if (_path.Count == 0) return;
    _path.Pop(); Rebuild();
}
// Breadcrumb: "Create" + " > " + each level's Label, + ": Select a sprite" while the leaf's sprite list is shown.
```

## Why it works / undocumented details
- Rebuilding from a click handler is safe: `LeftClick` runs before the Update pass (ui-child-events); never rebuild from
  `Update` (collection modified).
- `UIElement.Activate()` initialises each element once (`OnInitialize` guard), so re-activating the StackPanel after a
  rebuild only initialises the new children.
- A leaf's next step (the sprite picker) is the StackPanel's filling child; a popup it opens (`ModalPopup` appended to
  the picker) covers the picker only, and the inner UIList's OverflowHidden clips it to the content area: the content
  area must be at least the popup's size (SpriteCutterWindow 560 x 560).
- Upcoming cards: black panel, art drawn with a near-black tint (only the outline shows), grey label; the click handler
  checks `Upcoming` instead of hiding the card, so the layout is the same for both.
- `UIPanel.BackgroundColor` / `BorderColor` are public fields set every frame in `DrawSelf` (as LabeledButton, TextInputBox).

- A leaf can open something other than a creation: `CreationCategory.OpensProjects` (the "My projects" card, first at
  the root) shows the saved projects list (`UI/Projects/ProjectPickerWindow`) in place of the sprite list (DRAFT,
  2026-11-14). A card's label shrinks to fit its bar in `SelectionCard.Recalculate` (`TextShortener.LargeWidth`: the
  large font is FontAssets.DeathText, as tModLoader's UIAutoScaleTextTextPanel measures it).

## Common mistakes (compile but fail in-game)
- Sizing the cards in the constructor: the grid's width is 0 before the first layout pass; do it in `Recalculate`.
- Appending the label bar before `base.DrawSelf`'s art: children always draw after `DrawSelf`, so the bar is over the art
  by construction; draw the art in `DrawSelf`, not as a `UIImage` child (which would cover the bar and ignores the size).
- Reading `WeaponClass` on an upcoming leaf: it is null by construction (`CreationCategory` clears it), check `Upcoming` first.

## Real examples in this repo
- Content/Workshop/Categories/CreationCategory.cs, CardArt.cs, CreationCatalog.cs (the data)
- Content/UI/SelectionCards/SelectionCard.cs, SelectionCardGrid.cs; Content/UI/Windows/CreationSelectionWindow.cs;
  Content/UI/TextureFetcher.cs (`GetCardArt`); wired in Content/UI/WorkshopUIState.cs (`SpriteSelected`)
