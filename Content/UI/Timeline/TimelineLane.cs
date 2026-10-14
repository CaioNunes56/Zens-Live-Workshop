using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    internal class TimelineLane : UIElement
    {
        /// <summary>Fixed height of every lane, in pixels.</summary>
        public const float LaneHeight = 28f;

        /// <summary>Padding inside the two lane panels. UIPanel's default padding is too large for a lane this short.</summary>
        private const float LanePanelPadding = 2f;
        /// <summary>Size of the block icon and the remove button: the lane's inner height.</summary>
        private const float LaneIconSize = LaneHeight - (2f * LanePanelPadding);
        private const float BlockCountTextScale = 0.6f;
        private const float BlockDisplayWidthFraction = 0.2f;

        /// <summary>This lane's blocks: a snapshot of WorkshopValues.SelectedActionBlocks filtered by <see cref="LaneType"/>.
        /// The lane never changes it; the owner rebuilds the lanes after every change to SelectedActionBlocks.</summary>
        private readonly IReadOnlyList<ActionBlock> _blocks;
        private readonly UIPanel _blockDisplayBackground;
        private readonly UIPanel _timeLineDisplayPanelBackground;
        private ScaledIcon _removeLaneButton;
        private UIText _blockAmount;
        private TimelineTrack _timeLine;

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

            Width.Set(0, 1f);
            Height.Set(LaneHeight, 0f);

            _blockDisplayBackground = new UIPanel();
            _blockDisplayBackground.SetPadding(LanePanelPadding);
            _blockDisplayBackground.Height.Set(0, 1f);
            _blockDisplayBackground.Width.Set(0, BlockDisplayWidthFraction);

            _blockDisplayBackground.HAlign = 0f;

            _timeLineDisplayPanelBackground = new UIPanel();
            _timeLineDisplayPanelBackground.SetPadding(LanePanelPadding);
            _timeLineDisplayPanelBackground.Width.Set(0, 1f - BlockDisplayWidthFraction);
            _timeLineDisplayPanelBackground.Height.Set(0, 1f);
            _timeLineDisplayPanelBackground.HAlign = 1f;

            SetupLane();

            Append(_blockDisplayBackground);
            Append(_timeLineDisplayPanelBackground);
        }

        private void SetupLane()
        {
            ScaledIcon actionBlockImage = new ScaledIcon(ActionBlockLoader.GetTexture(LaneType), LaneIconSize);
            _blockAmount = new(_blocks.Count.ToString(), BlockCountTextScale);
            _blockAmount.HAlign = 0.5f;
            _blockAmount.VAlign = 0.5f;

            _timeLine = new(_blocks);
            _timeLine.BlockDeleteRequested += block => BlockDeleteRequested?.Invoke(block);
            _timeLine.BlockEditRequested += block => BlockEditRequested?.Invoke(block);
            _timeLine.Height.Set(0, 1f);
            _timeLine.Width.Set(0, 1f);
            _timeLine.HAlign = 0.5f;
            _timeLine.VAlign = 0.5f;

            _timeLineDisplayPanelBackground.Append(_timeLine);

            _removeLaneButton = new(TextureFetcher.RemoveLaneButton, LaneIconSize);
            _removeLaneButton.IdleColor = Color.LightGray;
            _removeLaneButton.HAlign = 1f;
            _removeLaneButton.VAlign = 0.5f;
            _removeLaneButton.OnLeftClick += (sender, e) =>
            {
                RemoveRequested?.Invoke(this);
            };
            _blockDisplayBackground.Append(_removeLaneButton);
            _blockDisplayBackground.Append(_blockAmount);

            actionBlockImage.VAlign = 0.5f;
            actionBlockImage.HAlign = 0f;
            _blockDisplayBackground.Append(actionBlockImage);

            // --- Commented-out / temporary code ---
            //DrawTimeDivisons();
        }

        private void DrawTimeDivisions()
        {
            TimelineDivision division;

            for (float j = 0; j < 5; j++)
            {
                for (float i = 0; i < 5; i++)
                {
                    TimelineDivision divisionNext = new();
                    divisionNext.Left.Set(0f, (0.04f * i) + (0.2f * j));
                    divisionNext.VAlign = 0.5f;
                    _timeLineDisplayPanelBackground.Append(divisionNext);
                }

                division = new(true, (WorkshopValues.Lifetime / 5) * j);
                division.Left.Set(0f, 0.2f * j);
                division.VAlign = 0.5f;
                _timeLineDisplayPanelBackground.Append(division);
            }

            division = new(true, WorkshopValues.Lifetime);
            division.Left.Set(0f, 1f);
            division.VAlign = 0.5f;
            _timeLineDisplayPanelBackground.Append(division);
        }
    }
}
