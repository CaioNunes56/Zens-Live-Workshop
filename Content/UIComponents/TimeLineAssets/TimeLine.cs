using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.Generation;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
namespace ZensLiveWorkshop.Content.UIComponents.TimeLineAssets
{
    internal class TimeLine : UIElement
    {
        UIElement _timeLineContainer = new UIElement();
        TimeLineBlockSlider _blockSlider;

        private Action<TimeLineBlockLane> _deleteHandler;
        
        public TimeLine(List<ActionBlock> activeBlocks, TimeLineBlockLane parentLane, Action<TimeLineBlockLane> deleteHandler )
        {
            _deleteHandler = deleteHandler;
            _blockSlider = new(0, WorkshopValues.LIFETIME, activeBlocks, parentLane, _deleteHandler);
            _blockSlider.VAlign = 0.5f;
            _blockSlider.Height.Set(0f, 1f);
            _blockSlider.Width.Set(0, 1f);

            _timeLineContainer.Width.Set(0, 1f);
            _timeLineContainer.Height.Set(0, 1f);
            DrawTimeDivisons();
            _timeLineContainer.Append(_blockSlider);


            Append(_timeLineContainer);
        }
        private void DrawTimeDivisons()
        {

            
            TimeLineDivision division;


            for (float j = 0; j < 5; j++)
            {

                for (float i = 0; i < 5; i++)
                {
                    TimeLineDivision divisionNext = new();
                    divisionNext.Left.Set(0f, (0.04f * i) + (0.2f * j));
                    divisionNext.VAlign = 0.5f;
                    _timeLineContainer.Append(divisionNext);


                }

                division = new(true, (WorkshopValues.LIFETIME / 5) * j);
                division.Left.Set(0f, 0.2f * j);
                division.VAlign = 0.5f;
                _timeLineContainer.Append(division);

            }

            division = new(true, WorkshopValues.LIFETIME);
            division.Left.Set(0f, 1f);
            division.VAlign = 0.5f;
            _timeLineContainer.Append(division);
        }

        public void UpdateTimeLine()
        {
            _timeLineContainer.RemoveAllChildren();
            DrawTimeDivisons();
            _blockSlider.RefreshKnobs();
            _timeLineContainer.Append(_blockSlider);
        }
    }
}
