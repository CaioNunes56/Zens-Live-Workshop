using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>
    /// Where each node of the behaviour graph sits on the graph view's canvas (canvas pixels, before pan and zoom).
    /// Automatic layout: the event nodes in a column on the left, every event shown (empty ones too, so the user
    /// sees every "when"), each event's actions in a column to its right in run order.
    /// </summary>
    internal sealed class GraphLayout
    {
        public const float NodeWidth = 170f;
        public const float NodeHeight = 38f;
        /// <summary>Horizontal space between the event column and the action column (the wires run through it).</summary>
        public const float ColumnGap = 80f;
        /// <summary>Vertical space between two nodes of the same event.</summary>
        public const float RowGap = 8f;
        /// <summary>Extra vertical space between two events' groups.</summary>
        public const float GroupGap = 22f;
        public const float Margin = 20f;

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

        /// <summary>Links drawn as wires, in run order.</summary>
        public IReadOnlyList<GraphLink> Links { get; private set; } = Array.Empty<GraphLink>();

        /// <summary>The empty events, to show a "no actions" hint next to them.</summary>
        public IReadOnlyList<EventNode> EmptyEvents { get; private set; } = Array.Empty<EventNode>();

        public static GraphLayout Build(BehaviorGraph graph)
        {
            GraphLayout layout = new GraphLayout();
            List<GraphLink> links = new List<GraphLink>();
            List<EventNode> emptyEvents = new List<EventNode>();
            float actionX = Margin + NodeWidth + ColumnGap;
            float y = Margin;

            foreach (GraphEventType eventType in EventOrder)
            {
                EventNode eventNode = graph.Event(eventType);
                List<GraphLink> eventLinks = graph.ActionLinks(eventType).ToList();
                layout._bounds[eventNode] = new RectangleF(Margin, y, NodeWidth, NodeHeight);

                if (eventLinks.Count == 0)
                {
                    emptyEvents.Add(eventNode);
                }

                float actionY = y;
                foreach (GraphLink link in eventLinks)
                {
                    layout._bounds[link.To] = new RectangleF(actionX, actionY, NodeWidth, NodeHeight);
                    links.Add(link);
                    actionY += NodeHeight + RowGap;
                }

                int rows = Math.Max(1, eventLinks.Count);
                y += (rows * (NodeHeight + RowGap)) - RowGap + GroupGap;
            }

            layout.Links = links;
            layout.EmptyEvents = emptyEvents;
            return layout;
        }

        /// <summary>The node whose box contains <paramref name="canvasPoint"/>, or null.</summary>
        public GraphNode NodeAt(Vector2 canvasPoint)
        {
            foreach (KeyValuePair<GraphNode, RectangleF> entry in _bounds)
            {
                if (entry.Value.Contains(canvasPoint))
                    return entry.Key;
            }
            return null;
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

        /// <summary>Middle of the right edge: where outgoing wires start.</summary>
        public Vector2 RightCenter => new Vector2(X + Width, Y + (Height / 2f));

        public bool Contains(Vector2 point) =>
            point.X >= X && point.X <= X + Width && point.Y >= Y && point.Y <= Y + Height;
    }
}
