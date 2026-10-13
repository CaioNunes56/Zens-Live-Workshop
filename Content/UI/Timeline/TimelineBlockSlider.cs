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
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    internal class TimelineBlockSlider : UIElement
    {
        private readonly List<ActionBlock> _activeActionBlocks;
        private readonly Action<TimelineLane> _laneDeleteHandler;
        private readonly TimelineLane _parentLane;

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        public TimelineBlockSlider(float minValue, float maxValue, List<ActionBlock> activeBlocks, TimelineLane parentLane, Action<TimelineLane> deleteHandler)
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
                    Append(new TimedBlockIndicator(timedBlock, this, KnobDeleteHandler));

                    // --- Commented-out / temporary code ---
                    //TEMP WORKING SOLUTION
                    //Append(new TimelineBlockIndicator(timedBlock, this, KnobDeleteHandler, controlStartTime: true));
                    //Append(new TimelineBlockIndicator(timedBlock, this, KnobDeleteHandler, controlStartTime: false));
                }
                else if (block.UseType == BlockUseType.Instant)
                {
                    Append(new TimelineBlockIndicator(block, this, KnobDeleteHandler, controlStartTime: true));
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
