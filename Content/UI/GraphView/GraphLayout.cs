using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>
    /// Where each node of the behaviour graph sits on the graph view's canvas (canvas pixels, before pan and zoom), and
    /// where its pins are. Nodes the user dragged keep their <see cref="GraphNode.CanvasPosition"/>; the others are
    /// placed automatically as a tree: the event nodes in a column on the left (every event, empty ones too, so the
    /// user sees every "when"), what follows each node in the next column, in run order. Drafts (not reached from an
    /// event) go in a "Not connected" area below.
    /// </summary>
    internal sealed class GraphLayout
    {
        public const float NodeWidth = 170f;
        public const float NodeHeight = 38f;
        /// <summary>Horizontal space between two columns (the wires run through it).</summary>
        public const float ColumnGap = 70f;
        /// <summary>Vertical space between two stacked nodes.</summary>
        public const float RowGap = 8f;
        /// <summary>Extra vertical space between two events' trees, and before the drafts area.</summary>
        public const float GroupGap = 22f;
        public const float Margin = 20f;
        /// <summary>Top margin under the view's toolbar and help line.</summary>
        public const float TopMargin = 44f;
        /// <summary>Half the side of a pin square, and how far around it a click still counts.</summary>
        public const float PinHalfSize = 5f;
        public const float PinHitRadius = 10f;

        /// <summary>The event order of the event column: timeline first, then the hooks in the order they usually happen.</summary>
        public static readonly GraphEventType[] EventOrder =
        {
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.HitNPC,
            GraphEventType.Death,
        };

        private readonly Dictionary<GraphNode, RectangleF> _bounds = new();

        public IReadOnlyDictionary<GraphNode, RectangleF> Bounds => _bounds;

        /// <summary>Every link whose two ends are placed, drawn as wires.</summary>
        public IReadOnlyList<GraphLink> Links { get; private set; } = Array.Empty<GraphLink>();

        /// <summary>The empty events, to show a "no actions" hint next to them.</summary>
        public IReadOnlyList<EventNode> EmptyEvents { get; private set; } = Array.Empty<EventNode>();

        /// <summary>Top of the "Not connected" area (canvas Y), or null when there are no drafts.</summary>
        public float? DraftsTop { get; private set; }

        public static GraphLayout Build(BehaviorGraph graph)
        {
            GraphLayout layout = new GraphLayout();
            List<EventNode> emptyEvents = new List<EventNode>();
            float y = TopMargin;

            foreach (GraphEventType eventType in EventOrder)
            {
                EventNode eventNode = graph.Event(eventType);
                layout.Place(eventNode, 0, y);
                if (!graph.LinksFrom(eventNode, GraphNode.ThenPin).Any())
                {
                    emptyEvents.Add(eventNode);
                }

                int rows = layout.PlaceChildren(graph, eventNode, 1, y);
                y += RowsHeight(rows) + GroupGap;
            }

            List<GraphNode> draftRoots = graph.Nodes
                .Where(node => node is not EventNode && graph.LinkInto(node) == null)
                .ToList();
            if (draftRoots.Count > 0)
            {
                layout.DraftsTop = y;
                y += GroupGap;
                foreach (GraphNode draft in draftRoots)
                {
                    layout.Place(draft, 0, y);
                    int rows = layout.PlaceChildren(graph, draft, 1, y);
                    y += RowsHeight(rows) + RowGap;
                }
            }

            layout.Links = graph.Links.Where(link => layout._bounds.ContainsKey(link.From) && layout._bounds.ContainsKey(link.To)).ToList();
            layout.EmptyEvents = emptyEvents;
            return layout;
        }

        /// <summary>The node whose box contains <paramref name="canvasPoint"/> (the topmost drawn one), or null.</summary>
        public GraphNode NodeAt(Vector2 canvasPoint)
        {
            GraphNode found = null;
            foreach (KeyValuePair<GraphNode, RectangleF> entry in _bounds)
            {
                if (entry.Value.Contains(canvasPoint))
                    found = entry.Key;
            }
            return found;
        }

        /// <summary>Canvas position of output <paramref name="pin"/>: on the right edge, the pins spread evenly down it.</summary>
        public Vector2 OutputPinPosition(GraphNode node, int pin)
        {
            RectangleF bounds = _bounds[node];
            float step = bounds.Height / (node.OutputPinCount + 1);
            return new Vector2(bounds.X + bounds.Width, bounds.Y + (step * (pin + 1)));
        }

        /// <summary>Canvas position of the input pin: the middle of the left edge.</summary>
        public Vector2 InputPinPosition(GraphNode node) => _bounds[node].LeftCenter;

        /// <summary>The output pin within reach of <paramref name="canvasPoint"/>, if any.</summary>
        public bool TryGetOutputPinAt(Vector2 canvasPoint, out GraphNode node, out int pin)
        {
            foreach (GraphNode candidate in _bounds.Keys)
            {
                for (int i = 0; i < candidate.OutputPinCount; i++)
                {
                    if (Vector2.Distance(OutputPinPosition(candidate, i), canvasPoint) <= PinHitRadius)
                    {
                        node = candidate;
                        pin = i;
                        return true;
                    }
                }
            }
            node = null;
            pin = 0;
            return false;
        }

        /// <summary>The node whose input pin is within reach of <paramref name="canvasPoint"/>, or null.</summary>
        public GraphNode InputPinAt(Vector2 canvasPoint) =>
            _bounds.Keys.FirstOrDefault(node => node.HasInputPin && Vector2.Distance(InputPinPosition(node), canvasPoint) <= PinHitRadius);

        private static float RowsHeight(int rows) => (Math.Max(1, rows) * (NodeHeight + RowGap)) - RowGap;

        private static float ColumnX(int column) => Margin + (column * (NodeWidth + ColumnGap));

        /// <summary>Places a node in a column/row slot, unless the user dragged it somewhere.</summary>
        private void Place(GraphNode node, int column, float y)
        {
            Vector2 position = node.CanvasPosition ?? new Vector2(ColumnX(column), y);
            _bounds[node] = new RectangleF(position.X, position.Y, NodeWidth, NodeHeight);
        }

        /// <summary>Places what follows <paramref name="node"/> (every output pin, in order) from row <paramref name="y"/> down; returns the rows used.</summary>
        private int PlaceChildren(BehaviorGraph graph, GraphNode node, int column, float y)
        {
            int rows = 0;
            for (int pin = 0; pin < node.OutputPinCount; pin++)
            {
                foreach (GraphLink link in graph.LinksFrom(node, pin))
                {
                    if (_bounds.ContainsKey(link.To))
                        continue;

                    float childY = y + (rows * (NodeHeight + RowGap));
                    Place(link.To, column, childY);
                    rows += Math.Max(1, PlaceChildren(graph, link.To, column + 1, childY));
                }
            }
            return rows;
        }
    }

    /// <summary>A float rectangle in canvas space (Rectangle is int-only and would round under zoom).</summary>
    internal readonly struct RectangleF
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Width;
        public readonly float Height;

        public RectangleF(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public Vector2 Position => new Vector2(X, Y);

        public Vector2 Size => new Vector2(Width, Height);

        /// <summary>Middle of the left edge: where incoming wires end.</summary>
        public Vector2 LeftCenter => new Vector2(X, Y + (Height / 2f));

        /// <summary>Middle of the right edge.</summary>
        public Vector2 RightCenter => new Vector2(X + Width, Y + (Height / 2f));

        public bool Contains(Vector2 point) =>
            point.X >= X && point.X <= X + Width && point.Y >= Y && point.Y <= Y + Height;
    }
}
