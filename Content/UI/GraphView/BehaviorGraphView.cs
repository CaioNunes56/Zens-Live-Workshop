using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.BlockPicker;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>
    /// The behaviour graph drawn and edited as nodes and wires on a pan/zoom canvas: an advanced view of the same data
    /// as the timeline lanes and event strips (WorkshopValues.Behavior). Event nodes (the "when", with the hook they
    /// generate into) are wired to actions and flow nodes (Delay, Branch, Repeat). Nodes light up while the previewer runs them
    /// (BehaviorActivity).
    /// <para>Editing: drag from an output pin onto a node to wire it (nodes that can't take the wire are greyed, and the
    /// reason is shown); drag a node to move it; click a node to edit it; right-click a node to delete it; right-click an
    /// input pin to disconnect it; "+ Delay" / "+ Branch" / "+ Repeat" add flow nodes. Changes to actions and flow-node settings are
    /// only requested (events below); wiring, moving and adding flow nodes change the graph directly and raise
    /// <see cref="GraphChanged"/>, so the owner refreshes its other views.</para>
    /// <para>The frame clips (OverflowHidden); the canvas is a child, because UIElement.Draw only scissor-clips the
    /// children, not the element's own DrawSelf (UIElement.cs.patch).</para>
    /// </summary>
    internal class BehaviorGraphView : UIElement
    {
        private const float ToolbarButtonWidth = 90f;
        private const float ToolbarButtonHeight = 26f;
        private const float ToolbarTextScale = 0.75f;
        private const float ToolbarGap = 6f;
        private const float ToolbarMargin = 8f;
        private const int ToolbarButtonCount = 3;
        private const float ToolbarWidth = (ToolbarButtonCount * ToolbarButtonWidth) + ((ToolbarButtonCount - 1) * ToolbarGap);

        private readonly GraphCanvas _canvas;

        /// <summary>Click on an action node: open its settings (the config menu). Nothing has been changed yet.</summary>
        public event Action<ActionBlock> ActionEditRequested;

        /// <summary>Right-click on an action node: delete it. Nothing has been removed yet.</summary>
        public event Action<ActionBlock> ActionDeleteRequested;

        /// <summary>Click on a flow node: open its settings. Nothing has been changed yet.</summary>
        public event Action<FlowNode> FlowNodeEditRequested;

        /// <summary>The graph was changed here (wired, disconnected, moved, flow node added or removed).</summary>
        public event Action GraphChanged;

        public BehaviorGraphView()
        {
            OverflowHidden = true;

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());
            background.IgnoresMouseInteraction = true;
            Append(background);

            _canvas = new GraphCanvas(this).WithSize(Dim.Fill(), Dim.Fill());
            Append(_canvas);

            // Appended after the canvas: drawn on top and hit first by the mouse.
            Row toolbar = new Row(ToolbarGap).WithWidth(Dim.Px(ToolbarWidth))
                .WithPosition(Dim.Of(-(ToolbarWidth + ToolbarMargin), 1f), Dim.Px(ToolbarMargin));
            LabeledButton addDelay = new LabeledButton("+ Delay", ToolbarButtonWidth, ToolbarButtonHeight, ToolbarTextScale);
            addDelay.OnLeftClick += (evt, element) => AddFlowNode(new DelayNode());
            LabeledButton addBranch = new LabeledButton("+ Branch", ToolbarButtonWidth, ToolbarButtonHeight, ToolbarTextScale);
            addBranch.OnLeftClick += (evt, element) => AddFlowNode(new BranchNode());
            LabeledButton addRepeat = new LabeledButton("+ Repeat", ToolbarButtonWidth, ToolbarButtonHeight, ToolbarTextScale);
            addRepeat.OnLeftClick += (evt, element) => AddFlowNode(new RepeatNode());
            toolbar.InsertChild(addDelay);
            toolbar.InsertChild(addBranch);
            toolbar.InsertChild(addRepeat);
            Append(toolbar);
        }

        /// <summary>Adds an unconnected flow node in the middle of the visible canvas, ready to be wired.</summary>
        private void AddFlowNode(FlowNode node)
        {
            node.CanvasPosition = _canvas.VisibleCenter - (new Vector2(GraphLayout.NodeWidth, GraphLayout.NodeHeight) / 2f);
            WorkshopValues.Behavior.AddFlowNode(node);
            GraphChanged?.Invoke();
        }

        /// <summary>Draws and handles input for the canvas, clipped by the frame.</summary>
        private sealed class GraphCanvas : UIElement
        {
            private enum Gesture
            {
                None,
                Panning,
                PressingNode,
                DraggingNode,
                Wiring,
            }

            private const float MinZoom = 0.4f;
            private const float MaxZoom = 2f;
            /// <summary>Zoom change per scroll-wheel notch (ScrollWheelValue is 120 per notch).</summary>
            private const float ZoomPerWheelUnit = 0.1f / 120f;
            /// <summary>The mouse must move this far (screen px) before a pressed node starts moving, so clicks never move it.</summary>
            private const float DragThresholdPixels = 4f;
            private const float NodeTitleScale = 0.75f;
            private const float NodeSubtitleScale = 0.6f;
            private const float NodeTextPadding = 6f;
            private const float PinLabelScale = 0.55f;
            private const float PinLabelGap = 4f;
            private const float HintTextScale = 0.65f;
            private const float HelpTextScale = 0.65f;
            private const float MessageTextScale = 0.8f;
            private const double MessageSeconds = 2.5;
            private const float WireThickness = 2f;
            private const float MinWireThickness = 1f;
            private const int WireSegments = 16;
            /// <summary>How far the wire's bezier control points reach out horizontally, as a fraction of the horizontal distance.</summary>
            private const float WireCurvature = 0.5f;
            private const float MinWireReach = 30f;
            private const float HighlightBorder = 3f;
            private const float DraftOpacity = 0.55f;
            private const float RejectedOpacity = 0.3f;
            private const string Ellipsis = "...";
            private const string NoActionsText = "no actions";
            private const string DraftsTitle = "Not connected (never runs): wire these to an event";
            private const string ConnectHint = "Release to connect";
            private const string EmptyGraphText = "Nothing happens yet: pick a block on the left to add an action, or add a Delay / Branch / Repeat and wire it from an event.";
            private const float EmptyGraphTextScale = 0.8f;
            private const string HelpText = "Drag from a pin to wire. Click a node to edit, right-click to delete, right-click an input pin to disconnect. Drag empty space to pan, scroll to zoom.";
            private static readonly Vector2 HelpTextOffset = new Vector2(8f, 10f);
            private static readonly Vector2 MessageOffset = new Vector2(8f, -8f);

            private static readonly Color HighlightColor = new Color(255, 240, 150);
            private static readonly Color WireColor = new Color(170, 170, 190);
            private static readonly Color DraftColor = Color.Gray;
            private static readonly Color FlowNodeColor = new Color(70, 70, 130);
            /// <summary>Repeat nodes stand out from the other flow nodes: they are the only ones that run things more than once.</summary>
            private static readonly Color RepeatNodeColor = new Color(50, 110, 105);
            private static readonly Color TextColor = Color.White;
            private static readonly Color SubtitleColor = new Color(200, 200, 200);
            private static readonly Color HintColor = Color.Gray;
            private static readonly Color NotPreviewedColor = Color.Orange;
            private static readonly Color MessageColor = Color.Orange;
            private static readonly Color AcceptColor = Color.LimeGreen;

            private static readonly Stopwatch MessageClock = Stopwatch.StartNew();

            private readonly BehaviorGraphView _owner;
            private Vector2 _pan;
            private float _zoom = 1f;
            private Gesture _gesture;
            private Vector2 _pressMouse;
            private Vector2 _panStart;
            private GraphNode _pressedNode;
            private Vector2 _pressedNodeStart;
            private GraphNode _wireFrom;
            private int _wirePin;
            private string _message;
            private double _messageTime;
            private GraphLayout _layout;

            public GraphCanvas(BehaviorGraphView owner)
            {
                _owner = owner;
            }

            /// <summary>The canvas point in the middle of what is currently visible.</summary>
            public Vector2 VisibleCenter => ScreenToCanvas(GetDimensions().Center());

            private BehaviorGraph Graph => WorkshopValues.Behavior;

            public override void LeftMouseDown(UIMouseEvent evt)
            {
                base.LeftMouseDown(evt);
                if (_layout == null)
                    return;

                Vector2 canvasPoint = ScreenToCanvas(Main.MouseScreen);
                _pressMouse = Main.MouseScreen;

                if (_layout.TryGetOutputPinAt(canvasPoint, out GraphNode pinNode, out int pin))
                {
                    _gesture = Gesture.Wiring;
                    _wireFrom = pinNode;
                    _wirePin = pin;
                    return;
                }

                GraphNode node = _layout.NodeAt(canvasPoint);
                if (node != null)
                {
                    _gesture = Gesture.PressingNode;
                    _pressedNode = node;
                    _pressedNodeStart = _layout.Bounds[node].Position;
                    return;
                }

                _gesture = Gesture.Panning;
                _panStart = _pan;
            }

            public override void RightClick(UIMouseEvent evt)
            {
                base.RightClick(evt);
                if (_layout == null)
                    return;

                Vector2 canvasPoint = ScreenToCanvas(Main.MouseScreen);
                GraphNode inputNode = _layout.InputPinAt(canvasPoint);
                if (inputNode != null && Graph.LinkInto(inputNode) != null)
                {
                    Graph.Disconnect(inputNode);
                    _owner.GraphChanged?.Invoke();
                    return;
                }

                switch (_layout.NodeAt(canvasPoint))
                {
                    case ActionNode actionNode:
                        _owner.ActionDeleteRequested?.Invoke(actionNode.Action);
                        break;
                    case FlowNode flowNode:
                        Graph.RemoveNode(flowNode);
                        _owner.GraphChanged?.Invoke();
                        break;
                    case EventNode:
                        ShowMessage("Events can't be deleted: every behaviour starts at one");
                        break;
                }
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

                // Every gesture ends on release, wherever the mouse is (LeftMouseUp only fires over the element).
                if (_gesture != Gesture.None && !Main.mouseLeft)
                {
                    FinishGesture();
                    return;
                }

                Vector2 delta = Main.MouseScreen - _pressMouse;
                switch (_gesture)
                {
                    case Gesture.Panning:
                        _pan = _panStart + delta;
                        break;
                    case Gesture.PressingNode:
                        if (delta.Length() >= DragThresholdPixels)
                            _gesture = Gesture.DraggingNode;
                        break;
                    case Gesture.DraggingNode:
                        _pressedNode.CanvasPosition = _pressedNodeStart + (delta / _zoom);
                        break;
                }
            }

            // Runs from Update, inside the parents' loops over their children: the owner's callbacks open
            // menus and rebuild views, so they go through DeferredUIActions instead of being invoked here.
            private void FinishGesture()
            {
                Gesture finished = _gesture;
                _gesture = Gesture.None;
                BehaviorGraphView owner = _owner;

                switch (finished)
                {
                    case Gesture.PressingNode:
                        // A click: edit the node.
                        if (_pressedNode is ActionNode actionNode)
                            DeferredUIActions.Enqueue(() => owner.ActionEditRequested?.Invoke(actionNode.Action));
                        else if (_pressedNode is FlowNode flowNode)
                            DeferredUIActions.Enqueue(() => owner.FlowNodeEditRequested?.Invoke(flowNode));
                        break;

                    case Gesture.DraggingNode:
                        DeferredUIActions.Enqueue(() => owner.GraphChanged?.Invoke());
                        break;

                    case Gesture.Wiring:
                        GraphNode target = _layout?.NodeAt(ScreenToCanvas(Main.MouseScreen)) ?? _layout?.InputPinAt(ScreenToCanvas(Main.MouseScreen));
                        if (target != null && target != _wireFrom)
                        {
                            if (Graph.Connect(_wireFrom, _wirePin, target, out string reason))
                                DeferredUIActions.Enqueue(() => owner.GraphChanged?.Invoke());
                            else
                                ShowMessage(reason);
                        }
                        break;
                }

                _pressedNode = null;
                _wireFrom = null;
            }

            private void ShowMessage(string message)
            {
                _message = message;
                _messageTime = MessageClock.Elapsed.TotalSeconds;
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                // Rebuilt every frame: the view never caches the graph, so it always shows the current data.
                _layout = GraphLayout.Build(Graph);
                Vector2 mouseCanvas = ScreenToCanvas(Main.MouseScreen);
                GraphNode wireTarget = _gesture == Gesture.Wiring ? (_layout.NodeAt(mouseCanvas) ?? _layout.InputPinAt(mouseCanvas)) : null;

                if (_layout.DraftsTop.HasValue)
                {
                    Vector2 titlePosition = CanvasToScreen(new Vector2(GraphLayout.Margin, _layout.DraftsTop.Value));
                    Utils.DrawBorderString(spriteBatch, DraftsTitle, titlePosition, HintColor, HintTextScale * _zoom);
                }

                foreach (GraphLink link in _layout.Links)
                {
                    DrawWire(spriteBatch, link);
                }

                foreach (KeyValuePair<GraphNode, RectangleF> entry in _layout.Bounds)
                {
                    float opacity = 1f;
                    if (_gesture == Gesture.Wiring && entry.Key != _wireFrom && !Graph.CanConnect(_wireFrom, _wirePin, entry.Key, out _))
                        opacity = RejectedOpacity;
                    DrawNode(spriteBatch, entry.Key, entry.Value, opacity);
                }

                foreach (EventNode emptyEvent in _layout.EmptyEvents)
                {
                    RectangleF bounds = _layout.Bounds[emptyEvent];
                    Vector2 hintPosition = CanvasToScreen(bounds.RightCenter + new Vector2(GraphLayout.ColumnGap, 0f));
                    Utils.DrawBorderString(spriteBatch, NoActionsText, hintPosition, HintColor, HintTextScale * _zoom, 0f, 0.5f);
                }

                if (_gesture == Gesture.Wiring && _wireFrom != null && _layout.Bounds.ContainsKey(_wireFrom))
                {
                    Vector2 start = CanvasToScreen(_layout.OutputPinPosition(_wireFrom, _wirePin));
                    DrawCurve(spriteBatch, start, Main.MouseScreen, ChainColor(_wireFrom), Math.Max(MinWireThickness, WireThickness * _zoom));

                    if (wireTarget != null && wireTarget != _wireFrom)
                    {
                        Main.instance.MouseText(Graph.CanConnect(_wireFrom, _wirePin, wireTarget, out string reason) ? ConnectHint : reason);
                    }
                }
                else if (IsMouseHovering && _gesture == Gesture.None)
                {
                    GraphNode hovered = _layout.NodeAt(mouseCanvas);
                    if (hovered != null)
                    {
                        Main.instance.MouseText(Tooltip(hovered));
                    }
                }

                CalculatedStyle dimensions = GetDimensions();
                Utils.DrawBorderString(spriteBatch, HelpText, Origin + HelpTextOffset, HintColor, HelpTextScale);

                bool graphIsEmpty = true;
                foreach (GraphNode node in Graph.Nodes)
                {
                    if (node is not EventNode)
                    {
                        graphIsEmpty = false;
                        break;
                    }
                }
                if (graphIsEmpty)
                {
                    Utils.DrawBorderString(spriteBatch, EmptyGraphText, dimensions.Center(), SubtitleColor, EmptyGraphTextScale, 0.5f, 0.5f);
                }

                if (_message != null && MessageClock.Elapsed.TotalSeconds - _messageTime < MessageSeconds)
                {
                    Vector2 messagePosition = new Vector2(dimensions.X, dimensions.Y + dimensions.Height) + MessageOffset;
                    Utils.DrawBorderString(spriteBatch, _message, messagePosition, MessageColor, MessageTextScale, 0f, 1f);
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

            /// <summary>Colour of the chain a node belongs to: its root event's colour, grey for drafts.</summary>
            private Color ChainColor(GraphNode node)
            {
                GraphEventType? root = Graph.RootEvent(node);
                return root.HasValue ? EventColor(root.Value) : DraftColor;
            }

            private static Color EventColor(GraphEventType eventType) => eventType switch
            {
                GraphEventType.Spawn => new Color(70, 160, 70),
                GraphEventType.TileImpact => Color.OrangeRed,
                GraphEventType.HitNPC => Color.Crimson,
                GraphEventType.Death => Color.MediumPurple,
                _ => DraftColor,
            };

            private void DrawNode(SpriteBatch spriteBatch, GraphNode node, RectangleF bounds, float opacity)
            {
                Rectangle rectangle = ScreenRectangle(bounds);
                bool isDraft = node is not EventNode && Graph.RootEvent(node) == null;
                float alpha = opacity * (isDraft ? DraftOpacity : 1f);
                float intensity = BehaviorActivity.Intensity(node);

                if (intensity > 0f)
                {
                    Rectangle glow = rectangle;
                    int border = (int)Math.Ceiling(HighlightBorder * _zoom);
                    glow.Inflate(border, border);
                    Utils.DrawInvBG(spriteBatch, glow, HighlightColor * intensity);
                }

                Color fill = node switch
                {
                    EventNode eventNode => Color.Lerp(EventColor(eventNode.EventType), Color.Black, 0.45f),
                    ActionNode actionNode => ActionBlockButton.BorderColorFor(actionNode.Action.UseType),
                    RepeatNode => RepeatNodeColor,
                    _ => FlowNodeColor,
                };
                Utils.DrawInvBG(spriteBatch, rectangle, Color.Lerp(fill, HighlightColor, intensity * 0.5f) * alpha);

                float padding = NodeTextPadding * _zoom;
                float textLeft = rectangle.X + padding;

                if (node is ActionNode iconNode)
                {
                    int iconSize = (int)(rectangle.Height - (2f * padding));
                    Rectangle iconRectangle = new Rectangle((int)textLeft, (int)(rectangle.Y + padding), iconSize, iconSize);
                    spriteBatch.Draw(ActionBlockLoader.GetTexture(iconNode.Action.Type).Value, iconRectangle, Color.White * alpha);
                    textLeft += iconSize + padding;
                }

                float maxTextWidth = rectangle.Right - padding - textLeft;
                float titleY = rectangle.Y + (rectangle.Height * 0.33f);
                float subtitleY = rectangle.Y + (rectangle.Height * 0.72f);

                Utils.DrawBorderString(spriteBatch, Fit(Title(node), NodeTitleScale * _zoom, maxTextWidth), new Vector2(textLeft, titleY), TextColor * alpha, NodeTitleScale * _zoom, 0f, 0.5f);
                Color subtitleColor = node is EventNode eventSubtitle && !GraphEventInfo.IsSimulatedInPreviewer(eventSubtitle.EventType) ? NotPreviewedColor : SubtitleColor;
                Utils.DrawBorderString(spriteBatch, Fit(Subtitle(node), NodeSubtitleScale * _zoom, maxTextWidth), new Vector2(textLeft, subtitleY), subtitleColor * alpha, NodeSubtitleScale * _zoom, 0f, 0.5f);

                DrawPins(spriteBatch, node, alpha);
            }

            private void DrawPins(SpriteBatch spriteBatch, GraphNode node, float alpha)
            {
                Color pinColor = ChainColor(node) * alpha;
                if (node.HasInputPin)
                {
                    DrawPin(spriteBatch, CanvasToScreen(_layout.InputPinPosition(node)), pinColor);
                }

                for (int pin = 0; pin < node.OutputPinCount; pin++)
                {
                    Vector2 position = CanvasToScreen(_layout.OutputPinPosition(node, pin));
                    DrawPin(spriteBatch, position, pinColor);

                    if (node is BranchNode)
                    {
                        string label = pin == BranchNode.TruePin ? "yes" : "no";
                        Vector2 labelPosition = position + new Vector2((GraphLayout.PinHalfSize + PinLabelGap) * _zoom, 0f);
                        Utils.DrawBorderString(spriteBatch, label, labelPosition, SubtitleColor * alpha, PinLabelScale * _zoom, 0f, 0.5f);
                    }
                }
            }

            private void DrawPin(SpriteBatch spriteBatch, Vector2 center, Color color)
            {
                int half = (int)Math.Max(2f, GraphLayout.PinHalfSize * _zoom);
                Rectangle square = new Rectangle((int)center.X - half, (int)center.Y - half, half * 2, half * 2);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, square, color);
            }

            /// <summary>A wire from the source node's output pin to the target's input pin, in the chain's colour.</summary>
            private void DrawWire(SpriteBatch spriteBatch, GraphLink link)
            {
                Vector2 start = CanvasToScreen(_layout.OutputPinPosition(link.From, link.FromPin));
                Vector2 end = CanvasToScreen(_layout.InputPinPosition(link.To));

                float intensity = BehaviorActivity.Intensity(link.To);
                Color color = Color.Lerp(Color.Lerp(WireColor, ChainColor(link.From), 0.5f), HighlightColor, intensity);
                float thickness = Math.Max(MinWireThickness, WireThickness * _zoom * (1f + intensity));
                DrawCurve(spriteBatch, start, end, color, thickness);
            }

            /// <summary>A cubic bezier leaving <paramref name="start"/> to the right and entering <paramref name="end"/> from the left, as short segments.</summary>
            private void DrawCurve(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color, float thickness)
            {
                float reach = Math.Max(MinWireReach * _zoom, Math.Abs(end.X - start.X) * WireCurvature);
                Vector2 control1 = start + new Vector2(reach, 0f);
                Vector2 control2 = end - new Vector2(reach, 0f);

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
                FlowNode flowNode => flowNode.DisplayName,
                _ => string.Empty,
            };

            private string Subtitle(GraphNode node)
            {
                switch (node)
                {
                    case EventNode eventNode:
                        return GraphEventInfo.IsSimulatedInPreviewer(eventNode.EventType)
                            ? GraphEventInfo.HookName(eventNode.EventType)
                            : $"{GraphEventInfo.HookName(eventNode.EventType)}, not previewed";

                    case DelayNode delay:
                        return $"{Seconds(delay.DelaySeconds)} later";

                    case BranchNode branch:
                        return FlowNodeText.Describe(branch);

                    case RepeatNode repeat:
                        return FlowNodeText.Describe(repeat);

                    case ActionNode actionNode:
                        return ActionSubtitle(actionNode);

                    default:
                        return string.Empty;
                }
            }

            private string ActionSubtitle(ActionNode actionNode)
            {
                ActionBlock action = actionNode.Action;
                GraphLink link = Graph.LinkInto(actionNode);
                if (link == null)
                    return "not connected";
                if (link.From is not EventNode eventNode)
                    return "right after the node before it";

                if (eventNode.EventType == GraphEventType.Spawn)
                {
                    string when = action is TimedActionBlock timed
                        ? $"{Seconds(timed.StartTime)} to {Seconds(timed.StartTime + timed.Duration)}"
                        : $"at {Seconds(action.StartTime)}";
                    // The timeline repeat lives on this link (Plans/TimelineRepeat.md): shown here so the graph stays the
                    // visible source of truth (cut to the node by Fit like every subtitle).
                    TimelineRepeat.Schedule schedule = action.TimelineSchedule;
                    if (!schedule.IsRepeating)
                        return when;
                    string every = Seconds(schedule.Every / (float)TickRule.TicksPerSecond);
                    return schedule.Count == TimelineRepeat.Schedule.Forever
                        ? $"{when}, again every {every}"
                        : $"{when}, again every {every} ({schedule.Count} in all)";
                }

                if (link.Limit != null && link.Limit.IsLimited)
                {
                    return link.Limit.DespawnAfterMaxTriggers
                        ? $"first {link.Limit.MaxTriggers}, then despawns"
                        : $"first {link.Limit.MaxTriggers} times";
                }

                return GraphEventInfo.CanRepeat(eventNode.EventType) ? "every time" : "once";
            }

            private static string Seconds(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture) + "s";

            private static string Tooltip(GraphNode node) => node switch
            {
                EventNode eventNode => GraphEventInfo.IsSimulatedInPreviewer(eventNode.EventType)
                    ? $"{GraphEventInfo.DisplayName(eventNode.EventType)}: {GraphEventInfo.Description(eventNode.EventType)}. Generated into {GraphEventInfo.HookName(eventNode.EventType)}."
                    : $"{GraphEventInfo.DisplayName(eventNode.EventType)}: {GraphEventInfo.Description(eventNode.EventType)}. Generated into {GraphEventInfo.HookName(eventNode.EventType)}. {GraphEventInfo.NotSimulatedHint}.",
                ActionNode actionNode => $"{actionNode.Action.BlockName}: {actionNode.Action.InfoTag}. Click to edit, right-click to delete.",
                FlowNode flowNode => $"{FlowNodeText.Explain(flowNode)} Click to edit, right-click to delete.",
                _ => string.Empty,
            };
        }
    }
}
