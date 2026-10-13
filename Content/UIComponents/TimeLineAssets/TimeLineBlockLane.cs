using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UIComponents.TimeLineAssets
{
    internal class TimeLineBlockLane : UIElement
    {
        private readonly ActionBlock _selectedActionBlock;
        private readonly List<ActionBlock> _activeBlocksList = new();
        private readonly UIPanel _blockDisplayBackground;
        private readonly UIPanel _timeLineDisplayPanelBackground;
        private readonly Action<TimeLineBlockLane> _deleteHandler;
        private UIImageButton _removeLaneButton;
        private UIText _blockAmount;
        private TimeLine _timeLine;

        public ActionBlock SelectedActionBlock => _selectedActionBlock;

        public List<ActionBlock> ActiveBlocksList => _activeBlocksList;

        public int LaneType { get; private set; }

        public event EventHandler DeleteRequested;

        public TimeLineBlockLane(ActionBlock selectedActionBlock, Action<TimeLineBlockLane> deleteHandler)
        {
            LaneType = selectedActionBlock.Type;
            _selectedActionBlock = selectedActionBlock;

            _deleteHandler = deleteHandler;
            _selectedActionBlock = selectedActionBlock;
            _activeBlocksList.Add(_selectedActionBlock);
            _blockDisplayBackground = new UIPanel();

            _blockDisplayBackground.Height.Set(0, 1f);
            _blockDisplayBackground.Width.Set(0, 0.2f);

            _blockDisplayBackground.HAlign = 0f;

            _timeLineDisplayPanelBackground = new UIPanel();
            _timeLineDisplayPanelBackground.Width.Set(0, 0.8f);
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
            UIImage actionBlockImage = new UIImage(ActionBlockLoader.GetTexture(_selectedActionBlock.Type));
            _blockAmount = new(_activeBlocksList.Count.ToString());

            _timeLine = new(_activeBlocksList, this, _deleteHandler);
            _timeLine.Height.Set(0, 1f);
            _timeLine.Width.Set(0, 1f);
            _timeLine.HAlign = 0.5f;
            _timeLine.VAlign = 0.5f;

            _timeLineDisplayPanelBackground.Append(_timeLine);

            _removeLaneButton = new(TextureFetcher.RemoveLaneButton);
            _removeLaneButton.HAlign = 0.8f;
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
            actionBlockImage.HAlign = 0.2f;
            actionBlockImage.ImageScale = 3f;
            _blockDisplayBackground.Append(actionBlockImage);

            // --- Commented-out / temporary code ---
            //DrawTimeDivisons();
        }

        private void DrawTimeDivisions()
        {
            TimeLineDivision division;

            for (float j = 0; j < 5; j++)
            {
                for (float i = 0; i < 5; i++)
                {
                    TimeLineDivision divisionNext = new();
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
