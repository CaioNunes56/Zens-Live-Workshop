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
    internal class TimelineBlockIndicator : UIElement
    {
        private const int KnobWidth = 10;
        /// <summary>The value text sits to the right of the knob, inside the lane (lanes are only <see cref="TimelineLane.LaneHeight"/> px tall).</summary>
        private const float ValueTextScale = 0.6f;
        private const float ValueTextGap = 2f;
        /// <summary>The mouse must move this far (px) after pressing before the knob starts dragging, so clicks and
        /// double-clicks never move it.</summary>
        private const float DragThresholdPixels = 3f;

        private readonly TimelineBlockSlider _parentSlider;
        private readonly ActionBlock _connectedBlock;
        private readonly Action<ActionBlock> _deleteHandler;
        private readonly Action<ActionBlock> _editHandler;
        private readonly bool _controlStartTime;
        private readonly UIText _valueText;
        private float _endTimeValue;
        private bool _pressed;
        private float _pressMouseX;
        private bool _dragging;

        public float Value { get; private set; }

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        public string Label { get; private set; }

        public TimelineBlockIndicator(ActionBlock connectedBlock, TimelineBlockSlider parentSlider, Action<ActionBlock> deleteHandler, Action<ActionBlock> editHandler, bool controlStartTime = true)
        {
            _deleteHandler = deleteHandler;
            _editHandler = editHandler;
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

            // The START/STOP label does not fit in a lane (TimelineLane.LaneHeight); it is shown as hover text in DrawSelf instead.
            _valueText = new UIText($"{Value}s", ValueTextScale);
            _valueText.Left.Set(KnobWidth + ValueTextGap, 0f);
            _valueText.VAlign = 0.5f;
            // The knob is the mouse target, not its text (double-click checks evt.Target).
            _valueText.IgnoresMouseInteraction = true;
            Append(_valueText);

            // --- Commented-out / temporary code ---
            // (was right after MaxValue was assigned)
            //Label = $"{_connectedBlock.BlockName}-({_connectedBlock.Duration}s)";
            //Label = _connectedBlock.InfoTag;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            // Dragging only starts once the mouse has moved (see Update).
            _pressed = true;
            _pressMouseX = Main.MouseScreen.X;
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            _pressed = false;
            _dragging = false;
        }

        /// <summary>Double-click opens the config menu for this block (through the owner's handler).</summary>
        public override void LeftDoubleClick(UIMouseEvent evt)
        {
            base.LeftDoubleClick(evt);
            _pressed = false;
            _dragging = false;

            // Events bubble up to parents; only react when this knob itself was double-clicked.
            if (evt.Target == this)
            {
                _editHandler?.Invoke(_connectedBlock);
            }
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

            // The release may happen outside the knob (no LeftMouseUp here), so also stop when the button is up.
            if (_pressed && !Main.mouseLeft)
            {
                _pressed = false;
                _dragging = false;
            }

            if (_pressed && !_dragging && Math.Abs(Main.MouseScreen.X - _pressMouseX) >= DragThresholdPixels)
            {
                _dragging = true;
            }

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

                    if (Parent is TimedBlockIndicator compoundBox)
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

                if (Parent is TimedBlockIndicator)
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

            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, this.GetDimensions().ToRectangle(), _connectedBlock.DisplayColor);

            if (IsMouseHovering)
            {
                Main.instance.MouseText($"{Label}: {Math.Round(Value, 2)}s");
            }
        }
    }
}
