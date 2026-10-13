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
        public const float LaneHeight = 20f;

        /// <summary>Padding inside the two lane panels. UIPanel's default padding is larger than a 20px lane.</summary>
        private const float LanePanelPadding = 2f;
        /// <summary>Size of the block icon and the remove button: the lane's inner height.</summary>
        private const float LaneIconSize = LaneHeight - (2f * LanePanelPadding);
        private const float BlockCountTextScale = 0.6f;
        private const float BlockDisplayWidthFraction = 0.2f;

        private readonly ActionBlock _selectedActionBlock;
        private readonly List<ActionBlock> _activeBlocksList = new();
        private readonly UIPanel _blockDisplayBackground;
        private readonly UIPanel _timeLineDisplayPanelBackground;
        private readonly Action<TimelineLane> _deleteHandler;
        private ScaledIcon _removeLaneButton;
        private UIText _blockAmount;
        private TimelineTrack _timeLine;

        public ActionBlock SelectedActionBlock => _selectedActionBlock;

        public List<ActionBlock> ActiveBlocksList => _activeBlocksList;

        public int LaneType { get; private set; }

        public event EventHandler DeleteRequested;

        public TimelineLane(ActionBlock selectedActionBlock, Action<TimelineLane> deleteHandler)
        {
            LaneType = selectedActionBlock.Type;
            _selectedActionBlock = selectedActionBlock;

            _deleteHandler = deleteHandler;
            _selectedActionBlock = selectedActionBlock;
            _activeBlocksList.Add(_selectedActionBlock);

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

        public void UpdateLane()
        {
            _blockAmount.SetText(_activeBlocksList.Count.ToString());

            _timeLine.UpdateTimeLine();
        }

        private void SetupLane()
        {
            ScaledIcon actionBlockImage = new ScaledIcon(ActionBlockLoader.GetTexture(_selectedActionBlock.Type), LaneIconSize);
            _blockAmount = new(_activeBlocksList.Count.ToString(), BlockCountTextScale);
            _blockAmount.HAlign = 0.5f;
            _blockAmount.VAlign = 0.5f;

            _timeLine = new(_activeBlocksList, this, _deleteHandler);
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
                DeleteRequested?.Invoke(this, EventArgs.Empty);

                // --- Commented-out / temporary code ---
                //WorkshopValues.SELECTED_ACTION_BLOCKS.RemoveAll(block => block.Type == _selectedActionBlock.Type);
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
