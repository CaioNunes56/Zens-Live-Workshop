using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Globalization;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// One time of a block on a lane's track, drawn as a needle with a counter: a thin bar in the block's
    /// <see cref="ActionBlock.DisplayColor"/> over the track's height, centred on the time, and under it a bubble with
    /// the time in seconds ("1.23") and a grip, hanging <see cref="BehaviourPanelLayout.BubbleOverhang"/> px below the
    /// track's outline. The whole element (the needle's column and the bubble) is the mouse target: drag = move the
    /// time, double-click = the block's config menu, right click = delete the block.
    /// It is a child of the <see cref="TimelineBlockSlider"/> (an instant block's time) or of a
    /// <see cref="TimedBlockIndicator"/> (a timed block's start or end, sitting on the bar's ends).
    /// </summary>
    internal class TimelineBlockIndicator : UIElement
    {
        private const string StartLabel = "START";
        private const string StopLabel = "STOP";
        /// <summary>The counter: seconds with two decimals, no unit (the track's scale has it).</summary>
        private const string ValueFormat = "0.00";

        private readonly TimelineBlockSlider _parentSlider;
        private readonly ActionBlock _connectedBlock;
        private readonly Action<ActionBlock> _deleteHandler;
        private readonly Action<ActionBlock> _editHandler;
        private readonly bool _controlStartTime;
        /// <summary>The duration bar this needle is an end of; null for an instant block's needle.</summary>
        private readonly TimedBlockIndicator _timedBar;
        private readonly UIText _valueText;
        private bool _pressed;
        private float _pressMouseX;
        private bool _dragging;

        public float Value { get; private set; }

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        public string Label { get; private set; }

        /// <param name="timedBar">The bar whose start or end this needle is: the needle then sits on that end of the
        /// bar and asks the bar to follow while it is dragged.</param>
        public TimelineBlockIndicator(ActionBlock connectedBlock, TimelineBlockSlider parentSlider, Action<ActionBlock> deleteHandler,
            Action<ActionBlock> editHandler, bool controlStartTime = true, TimedBlockIndicator timedBar = null)
        {
            _deleteHandler = deleteHandler;
            _editHandler = editHandler;
            _connectedBlock = connectedBlock;
            _parentSlider = parentSlider;
            _timedBar = timedBar;
            MinValue = parentSlider.MinValue;
            MaxValue = parentSlider.MaxValue;

            Label = controlStartTime ? StartLabel : StopLabel;
            _controlStartTime = controlStartTime;

            Value = ReadBlockValue();

            this.WithSize(Dim.Px(BehaviourPanelLayout.BubbleWidth), Dim.Fill());
            PlaceOnTimeAxis();

            // Inside the bubble, above the grip. The needle element is the mouse target, not its text
            // (double-click checks evt.Target).
            _valueText = new UIText(FormatValue(), BehaviourPanelLayout.ValueTextScale)
                .WithAlign(0.5f, 1f)
                .WithTop(Dim.Px(-(BehaviourPanelLayout.GripLineHeight + BehaviourPanelLayout.GripBottomMargin)));
            _valueText.IgnoresMouseInteraction = true;
            Append(_valueText);
        }

        private string FormatValue() => Value.ToString(ValueFormat, CultureInfo.InvariantCulture);

        /// <summary>The time this needle shows, from the block: its start, or its end for the STOP needle of a timed block.</summary>
        private float ReadBlockValue()
        {
            if (!_controlStartTime && _connectedBlock is TimedActionBlock timedBlock)
                return timedBlock.StartTime + timedBlock.Duration;

            return _connectedBlock.StartTime;
        }

        /// <summary>
        /// Puts the needle (the element's centre) on its time. On a duration bar the bar's own rectangle already starts
        /// half a bubble before the start time and ends half a bubble after the end time, so the needles sit on its ends.
        /// </summary>
        private void PlaceOnTimeAxis()
        {
            if (_timedBar != null)
            {
                if (_controlStartTime) Left.Set(0f, 0f);
                else Left.Set(-BehaviourPanelLayout.BubbleWidth, 1f);
                return;
            }

            Left.Set(-BehaviourPanelLayout.BubbleWidth / 2f, _parentSlider.FractionOf(Value));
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

            // Events bubble up to parents; only react when this needle itself was double-clicked.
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

            // The release may happen outside the needle (no LeftMouseUp here), so also stop when the button is up.
            if (_pressed && !Main.mouseLeft)
            {
                _pressed = false;
                _dragging = false;
            }

            if (_pressed && !_dragging && Math.Abs(Main.MouseScreen.X - _pressMouseX) >= BehaviourPanelLayout.DragThresholdPixels)
            {
                _dragging = true;
            }

            if (!_dragging)
            {
                Value = ReadBlockValue();
                _valueText.SetText(FormatValue());
                PlaceOnTimeAxis();
                return;
            }

            // The slider's inner area is the time axis (its padding keeps the axis inside the track's outline).
            CalculatedStyle axis = _parentSlider.GetInnerDimensions();
            if (axis.Width <= 0f)
                return;

            float percentage = MathHelper.Clamp((Main.MouseScreen.X - axis.X) / axis.Width, 0f, 1f);
            Value = MinValue + percentage * (MaxValue - MinValue);

            // A bundle's member (Plans/Bundles.md): its start needle moves the whole bundle; every member keeps its length,
            // so the bundle stops where its longest member would run past the lifetime.
            TimelineBundle bundle = _controlStartTime ? WorkshopValues.Behavior.BundleOf(_connectedBlock) : null;
            if (bundle != null)
            {
                float longest = 0f;
                foreach (ActionBlock member in WorkshopValues.Behavior.MembersOf(bundle))
                {
                    if (member is TimedActionBlock timedMember)
                        longest = Math.Max(longest, timedMember.Duration);
                }
                Value = MathHelper.Clamp(Value, MinValue, Math.Max(MinValue, MaxValue - longest));
                WorkshopValues.Behavior.MoveBundle(bundle, Value);
            }
            else if (_controlStartTime)
            {
                if (timedBlock != null)
                {
                    float maxAllowedStart = timedBlock.StartTime + timedBlock.Duration;
                    Value = MathHelper.Clamp(Value, MinValue, maxAllowedStart);
                    timedBlock.Duration = maxAllowedStart - Value;
                }
                _connectedBlock.StartTime = Value;
            }
            else if (timedBlock != null)
            {
                Value = MathHelper.Max(Value, timedBlock.StartTime);
                timedBlock.Duration = Value - timedBlock.StartTime;
            }

            _valueText.SetText(FormatValue());

            if (_timedBar != null)
            {
                // The bar follows its block; this needle stays on the bar's end. Refresh the layout mid-frame.
                _timedBar.FollowBlock();
                _parentSlider.Recalculate();
            }
            else
            {
                PlaceOnTimeAxis();
                Recalculate();
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Rectangle area = GetDimensions().ToRectangle();
            int centreX = area.X + (area.Width / 2);

            // The needle: over the track's inner height, centred on the time.
            int needleWidth = (int)BehaviourPanelLayout.NeedleWidth;
            Rectangle needle = new Rectangle(centreX - (needleWidth / 2), area.Y, needleWidth, (int)BehaviourPanelLayout.TrackInnerHeight);
            spriteBatch.Draw(pixel, needle, _connectedBlock.DisplayColor);

            // The bubble: at the element's bottom, which is the lane's bottom (below the track's outline).
            int bubbleHeight = (int)BehaviourPanelLayout.BubbleHeight;
            Rectangle bubble = new Rectangle(area.X, area.Bottom - bubbleHeight, area.Width, bubbleHeight);
            Utils.DrawInvBG(spriteBatch, bubble, IsMouseHovering || _dragging ? LabeledButton.HoverBackground : LabeledButton.IdleBackground);

            // The grip: short vertical lines centred under the counter.
            int gripWidth = ((BehaviourPanelLayout.GripLines - 1) * BehaviourPanelLayout.GripLineSpacing) + BehaviourPanelLayout.GripLineWidth;
            int gripLeft = centreX - (gripWidth / 2);
            int gripTop = bubble.Bottom - BehaviourPanelLayout.GripBottomMargin - BehaviourPanelLayout.GripLineHeight;
            for (int line = 0; line < BehaviourPanelLayout.GripLines; line++)
            {
                Rectangle gripLine = new Rectangle(gripLeft + (line * BehaviourPanelLayout.GripLineSpacing), gripTop,
                    BehaviourPanelLayout.GripLineWidth, BehaviourPanelLayout.GripLineHeight);
                spriteBatch.Draw(pixel, gripLine, Color.White);
            }

            // A bundle's member: a thin strip in the bundle's colour beside its start needle, over the track's height (the
            // same colour on every lane; a lane can hold members of different bundles).
            TimelineBundle bundle = WorkshopValues.Behavior.BundleOf(_connectedBlock);
            if (bundle != null && _controlStartTime)
            {
                Rectangle strip = new Rectangle(needle.Right + BehaviourPanelLayout.BundleStripGap, area.Y, BehaviourPanelLayout.BundleStripWidth, (int)BehaviourPanelLayout.TrackInnerHeight);
                spriteBatch.Draw(pixel, strip, BehaviourPanelLayout.BundleColor(bundle.ColorIndex));
            }

            if (IsMouseHovering)
            {
                string bundleLine = bundle != null ? $"\nIn bundle \"{bundle.Name}\": dragging the start moves every block in it" : string.Empty;
                Main.instance.MouseText($"{WorkshopValues.Behavior.DisplayNameOf(_connectedBlock)}\n{Label}: {FormatValue()}s{bundleLine}");
            }
        }
    }
}
