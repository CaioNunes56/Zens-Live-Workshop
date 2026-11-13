using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// One lane of the timeline: every block of one type sitting directly on the timeline. A <see cref="Row"/> of
    /// three parts: the active box (the block's icon and "active: N", N = how many of them the lane holds), the track
    /// (the time scale with one needle per block, filling the width) and, at the side, the remove button (removes every
    /// block of the lane). The lane is taller than the track's outline (<see cref="BehaviourPanelLayout.LaneHeight"/>):
    /// the needles' counter bubbles hang below the outline and must stay inside the lane's own rectangle, because the
    /// lanes' UIList only draws and hit-tests its items' rectangles.
    /// A view only: it raises requests, the owner changes WorkshopValues.Behavior and rebuilds the lanes.
    /// </summary>
    internal class TimelineLane : UIElement
    {
        private const string ActiveCountFormat = "active: {0}";
        /// <summary>The active box's hover text: block name, count.</summary>
        private const string ActiveHoverFormat = "{0}: {1} on the timeline";
        /// <summary>The remove button's hover text: block name.</summary>
        private const string RemoveHoverFormat = "Removes every {0} on the timeline";

        /// <summary>This lane's blocks: a snapshot of the timeline actions (WorkshopValues.Behavior) filtered by <see cref="LaneType"/>.
        /// The lane never changes it; the owner rebuilds the lanes after every change to the graph.</summary>
        private readonly IReadOnlyList<ActionBlock> _blocks;

        /// <summary>The ActionBlock type (ActionBlockLoader id) shown in this lane.</summary>
        public int LaneType { get; }

        /// <summary>The user clicked the remove-lane button. Nothing has been removed yet.</summary>
        public event Action<TimelineLane> RemoveRequested;

        /// <summary>The user deleted one block's marker. Nothing has been removed yet.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        /// <summary>The user double-clicked one block's marker to edit it. Nothing has been changed yet.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        public TimelineLane(int laneType, IReadOnlyList<ActionBlock> blocks)
        {
            LaneType = laneType;
            _blocks = blocks;

            this.WithSize(Dim.Fill(), Dim.Px(BehaviourPanelLayout.LaneHeight));

            Row parts = new Row(BehaviourPanelLayout.LaneGap).WithHeight(Dim.Fill());
            parts.AutoHeight = false;

            parts.InsertChild(BuildActiveBox());
            parts.InsertFillingChild(BuildTrackCell());
            parts.InsertChild(BuildRemoveButton());

            Append(parts);
        }

        private UIElement BuildActiveBox()
        {
            string blockName = ActionBlockLoader.GetDescription(LaneType);
            HoverPanel box = new HoverPanel(string.Format(ActiveHoverFormat, blockName, _blocks.Count), highlightOnHover: false)
                .WithSize(Dim.Px(BehaviourPanelLayout.ActiveBoxWidth), Dim.Px(BehaviourPanelLayout.TrackHeight))
                .WithPadding(BehaviourPanelLayout.ActiveBoxPadding);

            Row content = new Row(BehaviourPanelLayout.ActiveBoxGap).WithHeight(Dim.Fill());
            content.AutoHeight = false;

            // The box is the hover target, not its icon or text. The icon sits centred in a square cell
            // LaneIconPadding larger on every side, so it never touches the box's border.
            UIElement iconCell = UIFactory.Create<UIElement>(Dim.Px(BehaviourPanelLayout.LaneIconCellSize), Dim.Px(BehaviourPanelLayout.LaneIconCellSize))
                .WithVAlign(0.5f);
            iconCell.IgnoresMouseInteraction = true;
            ScaledIcon icon = new ScaledIcon(ActionBlockLoader.GetTexture(LaneType), BehaviourPanelLayout.LaneIconSize).WithAlign(0.5f, 0.5f);
            icon.IgnoresMouseInteraction = true;
            iconCell.Append(icon);
            content.InsertChild(iconCell);

            UIText count = new UIText(string.Format(ActiveCountFormat, _blocks.Count), BehaviourPanelLayout.ActiveTextScale).WithVAlign(0.5f);
            count.IgnoresMouseInteraction = true;
            content.InsertChild(count);

            box.Append(content);
            return box;
        }

        /// <summary>
        /// The track: the outlined panel (<see cref="BehaviourPanelLayout.TrackHeight"/> tall) as a background only,
        /// and over it the <see cref="TimelineTrack"/> filling the whole cell (the lane's full height), so the bubbles
        /// under the outline are still inside their parents and get the mouse.
        /// </summary>
        private UIElement BuildTrackCell()
        {
            UIElement cell = new UIElement().WithHeight(Dim.Fill());

            UIPanel outline = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Px(BehaviourPanelLayout.TrackHeight));
            outline.IgnoresMouseInteraction = true;
            cell.Append(outline);

            TimelineTrack track = new TimelineTrack(_blocks).WithSize(Dim.Fill(), Dim.Fill());
            track.BlockDeleteRequested += block => BlockDeleteRequested?.Invoke(block);
            track.BlockEditRequested += block => BlockEditRequested?.Invoke(block);
            cell.Append(track);

            return cell;
        }

        private UIElement BuildRemoveButton()
        {
            string blockName = ActionBlockLoader.GetDescription(LaneType);
            HoverPanel button = new HoverPanel(string.Format(RemoveHoverFormat, blockName), highlightOnHover: true)
                .WithSize(Dim.Px(BehaviourPanelLayout.DeleteWidth), Dim.Px(BehaviourPanelLayout.TrackHeight))
                .WithPadding(0f);

            // The panel is the click target, not the icon.
            ScaledIcon icon = new ScaledIcon(TextureFetcher.RemoveLaneButton, BehaviourPanelLayout.LaneIconSize).WithAlign(0.5f, 0.5f);
            icon.IgnoresMouseInteraction = true;
            button.Append(icon);

            button.OnLeftClick += (evt, element) => RemoveRequested?.Invoke(this);
            return button;
        }

        /// <summary>A panel that shows a tooltip while hovered and, as a button, the shared button tones.</summary>
        private sealed class HoverPanel : UIPanel
        {
            private readonly string _hoverText;
            private readonly bool _highlightOnHover;

            public HoverPanel(string hoverText, bool highlightOnHover)
            {
                _hoverText = hoverText;
                _highlightOnHover = highlightOnHover;
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                if (_highlightOnHover)
                    BackgroundColor = IsMouseHovering ? LabeledButton.HoverBackground : LabeledButton.IdleBackground;

                base.DrawSelf(spriteBatch);

                if (IsMouseHovering)
                    Main.instance.MouseText(_hoverText);
            }
        }
    }
}
