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

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    internal class TimedBlockIndicator : UIElement
    {
        /// <summary>The duration bar uses the block's DisplayColor at this opacity, so the knobs stand out.</summary>
        private const float BarOpacity = 0.4f;

        private readonly TimedActionBlock _connectedBlock;
        private readonly TimelineBlockIndicator _startTimeIndicator;
        private readonly TimelineBlockIndicator _endTimeIndicator;
        private readonly Action<ActionBlock> _deleteHandler;
        private readonly Action<ActionBlock> _editHandler;

        public float StartTimeValue { get; private set; }

        public float DurationValue { get; private set; }

        public TimedBlockIndicator(TimedActionBlock connectedBlock, TimelineBlockSlider parentSlider, Action<ActionBlock> deleteHandler, Action<ActionBlock> editHandler)
        {
            _connectedBlock = connectedBlock;
            _deleteHandler = deleteHandler;
            _editHandler = editHandler;

            Height.Set(4f, 1f);

            Left.Set(0f, _connectedBlock.StartTime / parentSlider.MaxValue);
            Width.Set(0f, _connectedBlock.Duration / parentSlider.MaxValue);

            _startTimeIndicator = new(connectedBlock, parentSlider, deleteHandler, editHandler);
            _endTimeIndicator = new(connectedBlock, parentSlider, deleteHandler, editHandler, false);

            StartTimeValue = _connectedBlock.StartTime;

            Append(_startTimeIndicator);
            Append(_endTimeIndicator);

            // --- Commented-out / temporary code ---
            // (was right after the indicators were created)
            //Label = $"{_connectedBlock.BlockName}-({_connectedBlock.Duration}s)";
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (Parent is TimelineBlockSlider slider)
            {
                float totalRange = slider.MaxValue - slider.MinValue;
                if (totalRange > 0)
                {
                    float startPercent = _connectedBlock.StartTime / totalRange;
                    float widthPercent = (_connectedBlock is TimedActionBlock t ? t.Duration : 0f) / totalRange;

                    Left.Set(0f, startPercent);
                    Width.Set(10f, widthPercent);
                    Recalculate();
                }
            }
        }

        /// <summary>Double-clicking the bar (between the knobs) opens the config menu. Knob double-clicks are handled by the knobs.</summary>
        public override void LeftDoubleClick(UIMouseEvent evt)
        {
            base.LeftDoubleClick(evt);

            if (evt.Target == this)
            {
                _editHandler?.Invoke(_connectedBlock);
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Color barColor = _connectedBlock.DisplayColor * BarOpacity;
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, GetInnerDimensions().ToRectangle(), barColor);
        }

        // --- Commented-out / temporary code ---

        //private float GetDistanceBetweenKnobs()
        //{
        //    //return _endTimeIndicator.
        //}
    }
}
