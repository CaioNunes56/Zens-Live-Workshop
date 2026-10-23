using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Globalization;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.BlockPicker;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>
    /// The behaviour graph drawn as nodes and wires on a pan/zoom canvas: an advanced view of the same data as the
    /// timeline lanes and event strips (WorkshopValues.Behavior). Event nodes (the "when", with the hook they generate
    /// into) on the left, wired to their actions (the "what") in run order. Nodes light up while the previewer runs them
    /// (BehaviorActivity). Drag to pan, scroll to zoom, hover a node for details. Read-only.
    /// <para>The frame clips (OverflowHidden); the canvas is a child, because UIElement.Draw only scissor-clips the
    /// children, not the element's own DrawSelf (UIElement.cs.patch).</para>
    /// </summary>
    internal class BehaviorGraphView : UIElement
    {
        public BehaviorGraphView()
        {
            OverflowHidden = true;

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());
            background.IgnoresMouseInteraction = true;
            Append(background);

            Append(UIFactory.Create<GraphCanvas>(Dim.Fill(), Dim.Fill()));
        }

        /// <summary>Draws and handles input for the canvas, clipped by the frame.</summary>
        private sealed class GraphCanvas : UIElement
        {
            private const float MinZoom = 0.4f;
            private const float MaxZoom = 2f;
            /// <summary>Zoom change per scroll-wheel notch (ScrollWheelValue is 120 per notch).</summary>
            private const float ZoomPerWheelUnit = 0.1f / 120f;
            private const float NodeTitleScale = 0.75f;
            private const float NodeSubtitleScale = 0.6f;
            private const float NodeTextPadding = 6f;
            private const float HintTextScale = 0.65f;
            private const float HelpTextScale = 0.7f;
            private const float WireThickness = 2f;
            private const float MinWireThickness = 1f;
            private const int WireSegments = 16;
            /// <summary>How far the wire's bezier control points reach out horizontally, as a fraction of the horizontal distance.</summary>
            private const float WireCurvature = 0.5f;
            private const float HighlightBorder = 3f;
            private const string Ellipsis = "...";
            private const string NoActionsText = "no actions";
            private const string HelpText = "Drag to pan, scroll to zoom. Lit nodes are running in the previewer. Edit in the timeline view.";
            private static readonly Vector2 HelpTextOffset = new Vector2(8f, 6f);

            private static readonly Color EventColor = new Color(90, 70, 30);
            private static readonly Color HighlightColor = new Color(255, 240, 150);
            private static readonly Color WireColor = new Color(170, 170, 190);
            private static readonly Color TextColor = Color.White;
            private static readonly Color SubtitleColor = new Color(200, 200, 200);
            private static readonly Color HintColor = Color.Gray;
            private static readonly Color NotPreviewedColor = Color.Orange;

            private Vector2 _pan;
            private float _zoom = 1f;
            private bool _panning;
            private Vector2 _panStartMouse;
            private Vector2 _panStart;
            private GraphLayout _layout;

            public override void LeftMouseDown(UIMouseEvent evt)
            {
                base.LeftMouseDown(evt);
                _panning = true;
                _panStartMouse = Main.MouseScreen;
                _panStart = _pan;
            }

            public override void LeftMouseUp(UIMouseEvent evt)
            {
                base.LeftMouseUp(evt);
                _panning = false;
            }

            public override void ScrollWheel(UIScrollWheelEvent evt)
            {
                base.ScrollWheel(evt);

                // Zoom around the mouse: the canvas point under it stays under it.
                Vector2 canvasUnderMouse = ScreenToCanvas(Main.MouseScreen);
                _zoom = MathHelper.Clamp(_zoom + (evt.ScrollWheelValue * ZoomPerWheelUnit), MinZoom, MaxZoom);
                _pan = Main.MouseScreen - Origin - (canvasUnderMouse * _zoom);
            }

            public override void Update(GameTime gameTime)
            {
                base.Update(gameTime);

                // The release may happen outside the canvas (no LeftMouseUp here), so also stop when the button is up.
                if (_panning && !Main.mouseLeft)
                {
                    _panning = false;
                }

                if (_panning)
                {
                    _pan = _panStart + (Main.MouseScreen - _panStartMouse);
                }
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                // Rebuilt every frame: the graph view never caches the graph, so it always shows the current data.
                _layout = GraphLayout.Build(WorkshopValues.Behavior);

                foreach (GraphLink link in _layout.Links)
                {
                    DrawWire(spriteBatch, link);
                }

                foreach (KeyValuePair<GraphNode, RectangleF> entry in _layout.Bounds)
                {
                    DrawNode(spriteBatch, entry.Key, entry.Value);
                }

                foreach (EventNode emptyEvent in _layout.EmptyEvents)
                {
                    RectangleF bounds = _layout.Bounds[emptyEvent];
                    Vector2 hintPosition = CanvasToScreen(bounds.RightCenter + new Vector2(GraphLayout.ColumnGap, 0f));
                    Utils.DrawBorderString(spriteBatch, NoActionsText, hintPosition, HintColor, HintTextScale * _zoom, 0f, 0.5f);
                }

                Utils.DrawBorderString(spriteBatch, HelpText, Origin + HelpTextOffset, HintColor, HelpTextScale);

                if (IsMouseHovering)
                {
                    GraphNode hovered = _layout.NodeAt(ScreenToCanvas(Main.MouseScreen));
                    if (hovered != null)
                    {
                        Main.instance.MouseText(Tooltip(hovered));
                    }
                }
            }

            private Vector2 Origin => GetDimensions().Position();

            private Vector2 CanvasToScreen(Vector2 canvasPoint) => Origin + _pan + (canvasPoint * _zoom);

            private Vector2 ScreenToCanvas(Vector2 screenPoint) => (screenPoint - Origin - _pan) / _zoom;

            private Rectangle ScreenRectangle(RectangleF canvasBounds)
            {
                Vector2 topLeft = CanvasToScreen(canvasBounds.Position);
                Vector2 size = canvasBounds.Size * _zoom;
                return new Rectangle((int)topLeft.X, (int)topLeft.Y, (int)size.X, (int)size.Y);
            }

            private void DrawNode(SpriteBatch spriteBatch, GraphNode node, RectangleF bounds)
            {
                Rectangle rectangle = ScreenRectangle(bounds);
                float intensity = BehaviorActivity.Intensity(node);

                if (intensity > 0f)
                {
                    Rectangle glow = rectangle;
                    int border = (int)Math.Ceiling(HighlightBorder * _zoom);
                    glow.Inflate(border, border);
                    Utils.DrawInvBG(spriteBatch, glow, HighlightColor * intensity);
                }

                Color fill = node is ActionNode actionNode ? ActionBlockButton.BorderColorFor(actionNode.Action.UseType) : EventColor;
                Utils.DrawInvBG(spriteBatch, rectangle, Color.Lerp(fill, HighlightColor, intensity * 0.5f));

                float padding = NodeTextPadding * _zoom;
                float textLeft = rectangle.X + padding;

                if (node is ActionNode iconNode)
                {
                    int iconSize = (int)(rectangle.Height - (2f * padding));
                    Rectangle iconRectangle = new Rectangle((int)textLeft, (int)(rectangle.Y + padding), iconSize, iconSize);
                    spriteBatch.Draw(ActionBlockLoader.GetTexture(iconNode.Action.Type).Value, iconRectangle, Color.White);
                    textLeft += iconSize + padding;
                }

                float maxTextWidth = rectangle.Right - padding - textLeft;
                float titleY = rectangle.Y + (rectangle.Height * 0.33f);
                float subtitleY = rectangle.Y + (rectangle.Height * 0.72f);

                Utils.DrawBorderString(spriteBatch, Fit(Title(node), NodeTitleScale * _zoom, maxTextWidth), new Vector2(textLeft, titleY), TextColor, NodeTitleScale * _zoom, 0f, 0.5f);
                Color subtitleColor = node is EventNode eventNode && !GraphEventInfo.IsSimulatedInPreviewer(eventNode.EventType) ? NotPreviewedColor : SubtitleColor;
                Utils.DrawBorderString(spriteBatch, Fit(Subtitle(node), NodeSubtitleScale * _zoom, maxTextWidth), new Vector2(textLeft, subtitleY), subtitleColor, NodeSubtitleScale * _zoom, 0f, 0.5f);
            }

            /// <summary>A cubic bezier from the event's right edge to the action's left edge, drawn as short line segments.</summary>
            private void DrawWire(SpriteBatch spriteBatch, GraphLink link)
            {
                if (!_layout.Bounds.TryGetValue(link.From, out RectangleF from) || !_layout.Bounds.TryGetValue(link.To, out RectangleF to))
                    return;

                Vector2 start = CanvasToScreen(from.RightCenter);
                Vector2 end = CanvasToScreen(to.LeftCenter);
                float reach = Math.Abs(end.X - start.X) * WireCurvature;
                Vector2 control1 = start + new Vector2(reach, 0f);
                Vector2 control2 = end - new Vector2(reach, 0f);

                float intensity = BehaviorActivity.Intensity(link.To);
                Color color = Color.Lerp(WireColor, HighlightColor, intensity);
                float thickness = Math.Max(MinWireThickness, WireThickness * _zoom * (1f + intensity));

                Vector2 previous = start;
                for (int i = 1; i <= WireSegments; i++)
                {
                    Vector2 point = Bezier(start, control1, control2, end, i / (float)WireSegments);
                    DrawLine(spriteBatch, previous, point, color, thickness);
                    previous = point;
                }
            }

            private static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
            {
                float u = 1f - t;
                return (u * u * u * p0) + (3f * u * u * t * p1) + (3f * u * t * t * p2) + (t * t * t * p3);
            }

            /// <summary>A 1x1 pixel stretched to the segment's length and thickness and rotated onto it.</summary>
            private static void DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float thickness)
            {
                Vector2 delta = end - start;
                float length = delta.Length();
                if (length <= 0f)
                    return;

                float rotation = MathF.Atan2(delta.Y, delta.X);
                Vector2 origin = new Vector2(0f, 0.5f);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color, rotation, origin, new Vector2(length, thickness), SpriteEffects.None, 0f);
            }

            /// <summary>The text, cut with "..." so it fits <paramref name="maxWidth"/> at <paramref name="scale"/>.</summary>
            private static string Fit(string text, float scale, float maxWidth)
            {
                if (Measure(text, scale) <= maxWidth)
                    return text;

                for (int length = text.Length - 1; length > 0; length--)
                {
                    string candidate = text.Substring(0, length) + Ellipsis;
                    if (Measure(candidate, scale) <= maxWidth)
                        return candidate;
                }
                return string.Empty;
            }

            private static float Measure(string text, float scale) => FontAssets.MouseText.Value.MeasureString(text).X * scale;

            private static string Title(GraphNode node) => node switch
            {
                EventNode eventNode => GraphEventInfo.DisplayName(eventNode.EventType),
                ActionNode actionNode => actionNode.Action.BlockName,
                _ => string.Empty,
            };

            private static string Subtitle(GraphNode node)
            {
                if (node is EventNode eventNode)
                {
                    return GraphEventInfo.IsSimulatedInPreviewer(eventNode.EventType)
                        ? GraphEventInfo.HookName(eventNode.EventType)
                        : $"{GraphEventInfo.HookName(eventNode.EventType)}, not previewed";
                }

                if (node is not ActionNode actionNode)
                    return string.Empty;

                ActionBlock action = actionNode.Action;
                GraphLink link = WorkshopValues.Behavior.LinkInto(action);
                GraphEventType eventType = WorkshopValues.Behavior.EventOf(action) ?? action.DefaultEvent;

                if (eventType == GraphEventType.Spawn)
                {
                    return action is TimedActionBlock timed
                        ? $"{Seconds(timed.StartTime)} to {Seconds(timed.StartTime + timed.Duration)}"
                        : $"at {Seconds(action.StartTime)}";
                }

                if (link?.Limit != null && link.Limit.IsLimited)
                {
                    return link.Limit.DespawnAfterMaxTriggers
                        ? $"first {link.Limit.MaxTriggers}, then despawns"
                        : $"first {link.Limit.MaxTriggers} times";
                }

                return GraphEventInfo.CanRepeat(eventType) ? "every time" : "once";
            }

            private static string Seconds(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture) + "s";

            private static string Tooltip(GraphNode node) => node switch
            {
                EventNode eventNode => GraphEventInfo.IsSimulatedInPreviewer(eventNode.EventType)
                    ? $"{GraphEventInfo.DisplayName(eventNode.EventType)}: {GraphEventInfo.Description(eventNode.EventType)}. Generated into {GraphEventInfo.HookName(eventNode.EventType)}."
                    : $"{GraphEventInfo.DisplayName(eventNode.EventType)}: {GraphEventInfo.Description(eventNode.EventType)}. Generated into {GraphEventInfo.HookName(eventNode.EventType)}. {GraphEventInfo.NotSimulatedHint}.",
                ActionNode actionNode => $"{actionNode.Action.BlockName}: {actionNode.Action.InfoTag}",
                _ => string.Empty,
            };
        }
    }
}
