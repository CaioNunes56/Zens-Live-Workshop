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
        private readonly UIPanel _backgroundPanel;
        private readonly List<TimeLineBlockLane> _timeLineBlockLanes = new List<TimeLineBlockLane>();

        public LifeTimeControlPanel()
        {
            _backgroundPanel = new UIPanel();
            _backgroundPanel.Width.Set(0, 1f);
            _backgroundPanel.Height.Set(0, 1f);

            Append(_backgroundPanel);
        }

        public void RebuildLanes()
        {
            _backgroundPanel.RemoveAllChildren();

            if (_timeLineBlockLanes.Count == 0) return;

            for (int i = 0; i < _timeLineBlockLanes.Count; i++)
            {
                TimeLineBlockLane lane = _timeLineBlockLanes[i];

                float percentHeight = 1f / _timeLineBlockLanes.Count;

                lane.Width.Set(0, 1f);
                lane.Height.Set(0, 0.2f);
                lane.HAlign = 0.5f;

                lane.Top.Set(0, percentHeight * i);

                _backgroundPanel.Append(lane);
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

        private void RemoveLane(TimeLineBlockLane laneToRemove)
        {
            WorkshopValues.SelectedActionBlocks.RemoveAll(block => block.Type == laneToRemove.LaneType);
            _timeLineBlockLanes.Remove(laneToRemove);
            RebuildLanes();
        }
    }
}
