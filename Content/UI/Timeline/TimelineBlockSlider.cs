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
    /// <summary>
    /// Shows one marker per block of a lane. The blocks are a read-only view of WorkshopValues.SelectedActionBlocks
    /// (the single source of truth); deleting a marker is only requested through <see cref="BlockDeleteRequested"/>,
    /// the owner removes the block and rebuilds the lanes.
    /// </summary>
    internal class TimelineBlockSlider : UIElement
    {
        private readonly IReadOnlyList<ActionBlock> _blocks;

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        /// <summary>Raised when the user deletes a marker (right click). The block has not been removed yet.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        /// <summary>Raised when the user double-clicks a marker to edit its block. Nothing has been changed yet.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        public TimelineBlockSlider(float minValue, float maxValue, IReadOnlyList<ActionBlock> blocks)
        {
            _blocks = blocks;
            MinValue = minValue;
            MaxValue = maxValue;

            RefreshKnobs();
        }

        public void RefreshKnobs()
        {
            RemoveAllChildren();

            foreach (ActionBlock block in _blocks)
            {
                if (block.UseType == BlockUseType.Timed && block is TimedActionBlock timedBlock)
                {
                    Append(new TimedBlockIndicator(timedBlock, this, KnobDeleteHandler, KnobEditHandler));

                    // --- Commented-out / temporary code ---
                    //TEMP WORKING SOLUTION
                    //Append(new TimelineBlockIndicator(timedBlock, this, KnobDeleteHandler, controlStartTime: true));
                    //Append(new TimelineBlockIndicator(timedBlock, this, KnobDeleteHandler, controlStartTime: false));
                }
                else if (block.UseType == BlockUseType.Instant)
                {
                    Append(new TimelineBlockIndicator(block, this, KnobDeleteHandler, KnobEditHandler, controlStartTime: true));
                }
            }
        }

        private void KnobDeleteHandler(ActionBlock blockToDelete)
        {
            BlockDeleteRequested?.Invoke(blockToDelete);
        }

        private void KnobEditHandler(ActionBlock blockToEdit)
        {
            BlockEditRequested?.Invoke(blockToEdit);
        }
    }
}
