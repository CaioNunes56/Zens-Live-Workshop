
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
        private List<ActionBlock> _activeActionBlocks;

        private Action<TimeLineBlockLane> _laneDeleteHandler;

        private TimeLineBlockLane _parentLane;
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

            if (_activeActionBlocks.Count == 0 )
            {
                _laneDeleteHandler?.Invoke(_parentLane);
                return;
            }



            foreach (ActionBlock block in _activeActionBlocks)
            {
                if (block.UseType == BlockUseType.Timed && block is TimedActionBlock timedBlock)
                {

                    Append(new TimeLineBlockCompoundIndicator(timedBlock, this, KnobDeleteHandler));
                    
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
            WorkshopValues.SELECTED_ACTION_BLOCKS.Remove(blockToDelete);
            _parentLane?.UpdateLane();

            RefreshKnobs();
        }

      
    }

    internal class TimeLineBlockCompoundIndicator : UIElement
    {
        private TimedActionBlock _connectedBlock;

        public float StartTimeValue { get; private set; }

        public float DurationValue { get; private set; }

        private TimeLineBlockIndicator _startTimeIndicator;

        private TimeLineBlockIndicator _endTimeIndicator;

        public Action<ActionBlock> _deleteHandler;

        public TimeLineBlockCompoundIndicator(TimedActionBlock connectedBlock, TimeLineBlockSlider parentSlider, Action<ActionBlock> deleteHandler)
        {
            _connectedBlock = connectedBlock;
            _deleteHandler = deleteHandler;

            Height.Set(4f, 1f);
           
     

         
            Left.Set(0f, _connectedBlock.StartTime / parentSlider.MaxValue);
            Width.Set(0f, _connectedBlock.Duration / parentSlider.MaxValue);


            _startTimeIndicator = new(connectedBlock, parentSlider, deleteHandler);
            _endTimeIndicator = new(connectedBlock, parentSlider, deleteHandler, false);

            //Label = $"{_connectedBlock.BlockName}-({_connectedBlock.Duration}s)";

            StartTimeValue = _connectedBlock.StartTime;





            Append(_startTimeIndicator);
            Append(_endTimeIndicator);

            

        }



        //private float GetDistanceBetweenKnobs()
        //{
        //    //return _endTimeIndicator.
        //}
        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (Parent is TimeLineBlockSlider slider)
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
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {

            Color barColor = Color.Aqua * 0.4f;
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, GetInnerDimensions().ToRectangle(), barColor);
            
        }
    }

   

    internal class TimeLineBlockIndicator : UIElement
    {
        private float _endTimeValue;
        private TimeLineBlockSlider _parentSlider;
        private ActionBlock _connectedBlock;
        public bool _dragging;

        public float Value { get; private set; }
        public float MinValue { get; set; }
        public float MaxValue { get; set; }
        public string Label { get; private set; }

        private UIText valueText;
        private UIText labelText;

        
        private const int KnobWidth = 10;

        public Action<ActionBlock> _deleteHandler;

        private bool _controlStartTime;


        public TimeLineBlockIndicator(ActionBlock connectedBlock, TimeLineBlockSlider parentSlider, Action<ActionBlock> deleteHandler, bool controlStartTime = true)
        {
            _deleteHandler = deleteHandler;
            _connectedBlock = connectedBlock;
            _parentSlider = parentSlider;
            MinValue = parentSlider.MinValue;
            MaxValue = parentSlider.MaxValue;
            //Label = $"{_connectedBlock.BlockName}-({_connectedBlock.Duration}s)";
            //Label = _connectedBlock.InfoTag;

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


            labelText = new UIText(Label);
            labelText.HAlign = 0.5f;
            Append(labelText);

            valueText = new UIText($"{Value}s");
            valueText.Top.Set(15f, 0);
            valueText.HAlign = 0.5f;
            Append(valueText);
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

                    valueText.SetText($"{Math.Round(Value, 2)}s");

                    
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

                valueText.SetText($"{Math.Round(Value, 2)}s");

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