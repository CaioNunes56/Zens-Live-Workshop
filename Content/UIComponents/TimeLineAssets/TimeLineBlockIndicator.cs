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
    internal class TimeLineBlockIndicator : UIElement
    {
        private const int KnobWidth = 10;

        private readonly TimeLineBlockSlider _parentSlider;
        private readonly ActionBlock _connectedBlock;
        private readonly Action<ActionBlock> _deleteHandler;
        private readonly bool _controlStartTime;
        private readonly UIText _valueText;
        private readonly UIText _labelText;
        private float _endTimeValue;
        private bool _dragging;

        public float Value { get; private set; }

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        public string Label { get; private set; }

        public TimeLineBlockIndicator(ActionBlock connectedBlock, TimeLineBlockSlider parentSlider, Action<ActionBlock> deleteHandler, bool controlStartTime = true)
        {
            _deleteHandler = deleteHandler;
            _connectedBlock = connectedBlock;
            _parentSlider = parentSlider;
            MinValue = parentSlider.MinValue;
            MaxValue = parentSlider.MaxValue;

            Label = controlStartTime ? "START" : "STOP";
            _controlStartTime = controlStartTime;

            if (_controlStartTime) Value = _connectedBlock.StartTime;
            else if (_connectedBlock is TimedActionBlock timedBlock)
            {
                Value = timedBlock.StartTime + timedBlock.Duration;
                _endTimeValue = Value;
            }

            Width.Set(KnobWidth, 0);
            Height.Set(4f, 1f);
            Left.Set(0, Value / MaxValue);

            _labelText = new UIText(Label);
            _labelText.HAlign = 0.5f;
            Append(_labelText);

            _valueText = new UIText($"{Value}s");
            _valueText.Top.Set(15f, 0);
            _valueText.HAlign = 0.5f;
            Append(_valueText);

            // --- Commented-out / temporary code ---
            // (was right after MaxValue was assigned)
            //Label = $"{_connectedBlock.BlockName}-({_connectedBlock.Duration}s)";
            //Label = _connectedBlock.InfoTag;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            _dragging = true;
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            _dragging = false;
        }

        public override void RightClick(UIMouseEvent evt)
        {
            base.RightClick(evt);
            _deleteHandler?.Invoke(_connectedBlock);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            TimedActionBlock timedBlock = _connectedBlock as TimedActionBlock;

            if (_dragging)
            {
                Rectangle sliderRect = _parentSlider.GetDimensions().ToRectangle();

                if (sliderRect.Width > 0)
                {
                    float mouseX = Main.MouseScreen.X - sliderRect.X;
                    float percentage = mouseX / sliderRect.Width;
                    percentage = MathHelper.Clamp(percentage, 0f, 1f);

                    Value = MinValue + percentage * (MaxValue - MinValue);

                    if (_controlStartTime)
                    {
                        if (timedBlock != null)
                        {
                            float maxAllowedStart = timedBlock.StartTime + timedBlock.Duration;
                            Value = MathHelper.Clamp(Value, MinValue, maxAllowedStart);
                            timedBlock.Duration = maxAllowedStart - Value;
                        }
                        _connectedBlock.StartTime = Value;
                    }
                    else
                    {
                        if (timedBlock != null)
                        {
                            Value = MathHelper.Max(Value, timedBlock.StartTime);
                            timedBlock.Duration = Value - timedBlock.StartTime;
                        }
                    }

                    _valueText.SetText($"{Math.Round(Value, 2)}s");

                    if (Parent is TimeLineBlockCompoundIndicator compoundBox)
                    {
                        float totalRange = _parentSlider.MaxValue - _parentSlider.MinValue;
                        if (totalRange > 0)
                        {
                            float startPercent = _connectedBlock.StartTime / totalRange;

                            float currentDuration = timedBlock != null ? timedBlock.Duration : 0f;
                            float widthPercent = currentDuration / totalRange;

                            // Apply the new dimensions instantly to the layout container box
                            compoundBox.Left.Set(0f, startPercent);
                            compoundBox.Width.Set(KnobWidth, widthPercent);
                        }

                        // Force the layout engine to refresh visual bounds mid-frame
                        _parentSlider.Recalculate();
                    }
                    else
                    {
                        Left.Set(0f, (Value - MinValue) / (MaxValue - MinValue));
                        Recalculate();
                    }
                }
            }
            else
            {
                if (_controlStartTime)
                {
                    Value = _connectedBlock.StartTime;
                }
                else if (timedBlock != null)
                {
                    Value = timedBlock.StartTime + timedBlock.Duration;
                }

                _valueText.SetText($"{Math.Round(Value, 2)}s");

                if (Parent is TimeLineBlockCompoundIndicator)
                {
                    if (_controlStartTime) Left.Set(0f, 0f);
                    else Left.Set(-KnobWidth, 1f);
                }
                else
                {
                    Left.Set(0f, (Value - MinValue) / (MaxValue - MinValue));
                }
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, this.GetDimensions().ToRectangle(), Color.Red);
        }
    }
}
