using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;

namespace ZensLiveWorkshop.Content.UIComponents.TimeLineAssets
{
    internal class TimeLineBlockLane : UIElement
    {
        private ActionBlock _selectedActionBlock;

        private UIPanel _blockDisplayBackground;
        private UIPanel _timeLineDisplayPanelBackground;


        public ActionBlock SelectedActionBlock
        {
            get => _selectedActionBlock;
            set
            {
                _selectedActionBlock = value;

            }
        }

        public TimeLineBlockLane(ActionBlock selectedActionBlock)
        {
            _selectedActionBlock = selectedActionBlock;
            _blockDisplayBackground = new UIPanel();

            _blockDisplayBackground.Height.Set(0, 1f);
            _blockDisplayBackground.Width.Set(0, 0.2f);


            _blockDisplayBackground.HAlign = 0f;

            _timeLineDisplayPanelBackground = new UIPanel();
            _timeLineDisplayPanelBackground.Width.Set(0, 0.8f);
            _timeLineDisplayPanelBackground.Height.Set(0, 1f);
            _timeLineDisplayPanelBackground.HAlign = 1f;

            Append(_blockDisplayBackground);
            Append(_timeLineDisplayPanelBackground);
        }

        public void SetupLane()
        {

            UIImage actionBlockImage = new UIImage(ActionBlockLoader.GetTexture(_selectedActionBlock.Type));
            actionBlockImage.Width.Set(0, 1f);
            actionBlockImage.Height.Set(0, 1f);
            _blockDisplayBackground.Append(actionBlockImage);

        }

    }
 }
