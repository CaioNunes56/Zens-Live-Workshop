# Pattern: UI canvas with pan/zoom, nodes and wires (SpriteBatch drawing)

Status: DRAFT
Verified on: not yet tested in-game. Compiles on tModLoader TML_2026_08 (2026-10-23). The APIs were checked by
reflection on the shipped FNA.dll / tModLoader.dll, and the clipping in `UIElement.cs.patch`.

## Use when
A UI area draws free-form content (boxes, lines, text) that the user pans and zooms, clipped to the area: the
behaviour graph view.

## Don't use when
- Content made of real UI elements laid out in rows/columns: UIList / UIGrid / StackPanel / Row.

## Code
```csharp
internal class <VIEW> : UIElement
{
    public <VIEW>()
    {
        OverflowHidden = true;                                             // clips the CHILDREN only
        Append(UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()));         // background (IgnoresMouseInteraction = true)
        Append(UIFactory.Create<Canvas>(Dim.Fill(), Dim.Fill()));          // draws + input, clipped
    }

    private sealed class Canvas : UIElement
    {
        private Vector2 _pan; private float _zoom = 1f;
        private Vector2 Origin => GetDimensions().Position();
        private Vector2 CanvasToScreen(Vector2 p) => Origin + _pan + p * _zoom;
        private Vector2 ScreenToCanvas(Vector2 p) => (p - Origin - _pan) / _zoom;

        public override void ScrollWheel(UIScrollWheelEvent evt)               // zoom around the mouse
        {
            base.ScrollWheel(evt);
            Vector2 under = ScreenToCanvas(Main.MouseScreen);
            _zoom = MathHelper.Clamp(_zoom + evt.ScrollWheelValue * <ZOOM_PER_UNIT>, <MIN>, <MAX>);
            _pan = Main.MouseScreen - Origin - under * _zoom;
        }
        // pan: LeftMouseDown remembers mouse + pan; Update applies the delta while Main.mouseLeft (ui-drag-handle)

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Utils.DrawInvBG(spriteBatch, rectangle, color);                                     // box
            Utils.DrawBorderString(spriteBatch, text, position, color, scale, anchorX, anchorY); // text
            // line segment: 1x1 MagicPixel stretched and rotated
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color,
                MathF.Atan2(d.Y, d.X), new Vector2(0f, 0.5f), new Vector2(d.Length(), thickness), SpriteEffects.None, 0f);
        }
    }
}
```

### Editing gestures (one gesture at a time, ended in Update on release)
- `LeftMouseDown`: an output pin within `PinHitRadius` starts **wiring**; a node body starts **pressing** (becomes
  **dragging** after a few pixels, so clicks never move it); empty space starts **panning**.
- `Update`: `if (gesture != None && !Main.mouseLeft) Finish()`. A release outside the element never reaches
  `LeftMouseUp`, so one finish path handles everything: a press without move is a click (edit), a drag stores
  `CanvasPosition`, and a wire is connected if `CanConnect` allows (otherwise the reason shows for a few seconds).
- While wiring, nodes that can't take the wire are drawn faded, and the tooltip over a target says "Release to
  connect" or the reason. `RightClick`: on an input pin it disconnects, on a node it deletes.
- Toolbar buttons are siblings appended after the canvas (drawn on top, hit first), not part of the panned content.

## Why it works / undocumented details
- `UIElement.Draw` (TmodRepo `patches/tModLoader/Terraria/UI/UIElement.cs.patch`) calls `DrawSelf` first. Only then,
  when `OverflowHidden`, it restarts the SpriteBatch with a scissor rectangle (intersected with the current one)
  and draws the children. So an element's own `DrawSelf` is NOT clipped, and its children are. Put the drawing
  in a child.
- `SpriteBatch.Draw(Texture2D, Vector2, Rectangle?, Color, float rotation, Vector2 origin, Vector2 scale,
  SpriteEffects, float)` exists in the shipped FNA.dll (checked by reflection). Origin (0, 0.5) on a 1x1 source
  centers the line on its thickness.
- `Utils.DrawBorderString(SpriteBatch, string, Vector2, Color, float scale, float anchorx, float anchory, int
  maxCharactersDisplayed)` (last parameters optional, ExampleMod calls it with 4 and with named arguments) and
  `Utils.DrawInvBG(SpriteBatch, Rectangle, Color)` were checked by reflection on tModLoader.dll.
- Text fitting: `FontAssets.MouseText.Value.MeasureString(text).X * scale` (as in PlayerPreviewer).
- Keep canvas coordinates as floats (a RectangleF struct) and convert to screen `Rectangle`s only when drawing;
  int rectangles round badly under zoom.
- Curves: sample a cubic bezier into ~16 segments; that is smooth enough at UI sizes.

## Common mistakes (compile but fail in-game)
- Drawing in the frame's own `DrawSelf`: not clipped, so it spills over neighbouring UI.
- Panning on `LeftMouseDown` without the `!Main.mouseLeft` release check in Update: a release outside the canvas
  leaves it panning.

## Real examples in this repo
- Content/UI/GraphView/BehaviorGraphView.cs, GraphLayout.cs, FlowNodeConfigMenu.cs (DRAFT)
