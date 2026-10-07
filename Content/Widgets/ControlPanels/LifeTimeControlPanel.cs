using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
using ZensLiveWorkshop.Content.UIComponents.TimeLineAssets;

namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    /// <summary>
    /// The control panel that holds everything related to action blocks. Holds all the timelines and the block selectors.
    /// </summary>
    internal class LifeTimeControlPanel : UIElement
    {

        public UIPanel BackgroundPanel;

        public List<TimeLineBlockLane> _timeLineBlockLanes = new List<TimeLineBlockLane>();

        public LifeTimeControlPanel()
        {
            BackgroundPanel = new UIPanel();
            BackgroundPanel.Width.Set(0, 1f); 
            BackgroundPanel.Height.Set(0, 1f); 

            

            Append(BackgroundPanel);

            
        }

        public void RebuildLanes()
        {
           
            BackgroundPanel.RemoveAllChildren();

            if (_timeLineBlockLanes.Count == 0) return;

            
            for (int i = 0; i < _timeLineBlockLanes.Count; i++)
            {
                TimeLineBlockLane lane = _timeLineBlockLanes[i];

                
                float percentHeight = 1f / _timeLineBlockLanes.Count;

                lane.Width.Set(0, 1f);
                lane.Height.Set(0, 0.2f);
                lane.HAlign = 0.5f;


                lane.Top.Set(0, percentHeight * i);

                BackgroundPanel.Append(lane);
            }

            
            Recalculate();
        }

        public void AddActionBlock(ActionBlock actionBlock)
        {

            TimeLineBlockLane existingLane = _timeLineBlockLanes.FirstOrDefault(lane => lane.LaneType == actionBlock.Type);
           
            if (existingLane != null)
            {
                existingLane.ActiveBlocksList.Add(actionBlock);
                existingLane.UpdateLane();
            }
            else
            {
                existingLane = new TimeLineBlockLane(actionBlock, RemoveLane);

                existingLane.DeleteRequested += (sender, e) =>
                {
                    RemoveLane((TimeLineBlockLane)sender);
                };
                _timeLineBlockLanes.Add(existingLane);
            }
                
            RebuildLanes();
        }

       

        public void RemoveLane(TimeLineBlockLane laneToRemove)
        {
            WorkshopValues.SELECTED_ACTION_BLOCKS.RemoveAll(block => block.Type == laneToRemove.LaneType);
            _timeLineBlockLanes.Remove(laneToRemove);
            RebuildLanes();
        }



    }
}
