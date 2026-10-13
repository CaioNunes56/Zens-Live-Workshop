using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;

namespace ZensLiveWorkshop.Content.UIComponents.TimeLineAssets
{
    internal class TimeLineBlockSlider : UIElement
    {
        private readonly List<ActionBlock> _activeActionBlocks;
        private readonly Action<TimeLineBlockLane> _laneDeleteHandler;
        private readonly TimeLineBlockLane _parentLane;

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        public TimeLineBlockSlider(float minValue, float maxValue, List<ActionBlock> activeBlocks, TimeLineBlockLane parentLane, Action<TimeLineBlockLane> deleteHandler)
        {
            _parentLane = parentLane;
            _laneDeleteHandler = deleteHandler;
            _activeActionBlocks = activeBlocks;
            MinValue = minValue;
            MaxValue = maxValue;

            RefreshKnobs();
        }

        public void RefreshKnobs()
        {
            RemoveAllChildren();

            if (_activeActionBlocks.Count == 0)
            {
                _laneDeleteHandler?.Invoke(_parentLane);
                return;
            }

            foreach (ActionBlock block in _activeActionBlocks)
            {
                if (block.UseType == BlockUseType.Timed && block is TimedActionBlock timedBlock)
                {
                    Append(new TimeLineBlockCompoundIndicator(timedBlock, this, KnobDeleteHandler));

                    // --- Commented-out / temporary code ---
                    //TEMP WORKING SOLUTION
                    //Append(new TimeLineBlockIndicator(timedBlock, this, KnobDeleteHandler, controlStartTime: true));
                    //Append(new TimeLineBlockIndicator(timedBlock, this, KnobDeleteHandler, controlStartTime: false));
                }
                else if (block.UseType == BlockUseType.Instant)
                {
                    Append(new TimeLineBlockIndicator(block, this, KnobDeleteHandler, controlStartTime: true));
                }
            }
        }

        private void KnobDeleteHandler(ActionBlock blockToDelete)
        {
            _activeActionBlocks.Remove(blockToDelete);
            WorkshopValues.SelectedActionBlocks.Remove(blockToDelete);
            _parentLane?.UpdateLane();

            RefreshKnobs();
        }
    }
}
