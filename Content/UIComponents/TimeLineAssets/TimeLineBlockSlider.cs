//using Microsoft.Xna.Framework;
//using Microsoft.Xna.Framework.Graphics;
//using System;
//using System.Collections.Generic;
//using Terraria;
//using Terraria.GameContent.UI.Elements;
//using Terraria.UI;
//using ZensLiveWorkshop.Content.LogicElements.ActionBlock;


//namespace ZensLiveWorkshop.Content.UIComponents.TimeLineAssets
//{
//    internal class TimeLineBlockSlider : UIElement
//    {

//        private List<ActionBlock> _activeActionBlocks;
//        private UIText labelText;

//        private UIText valueText;
//        public float Value { get; private set; }

//        public float MinValue { get; set; }
//        public float MaxValue { get; set; }
//        public string Label { get; private set; }




//        public TimeLineBlockSlider(float minValue, float maxValue, string label, List<ActionBlock> activeBlocks)
//        {

//            _activeActionBlocks = activeBlocks;
//            MinValue = minValue;
//            MaxValue = maxValue;
//            Label = label;

//            RefreshKnobs();


//        }

//        public void RefreshKnobs()
//        {

//            RemoveAllChildren();


//            foreach (var block in _activeActionBlocks)
//            {
//                var knob = new TimeLineBlockIndicator(block, GetDimensions().ToRectangle(), MinValue, MaxValue, Label);
//                knob.Height.Set(0, 1f);
//                knob.Width.Set(20f, 0f);
//                Append(knob);
//            }
//        }


//        //protected override void DrawSelf(SpriteBatch spriteBatch)
//        //{
//        //    base.DrawSelf(spriteBatch);


//        //    Rectangle rect = GetDimensions().ToRectangle();
//        //    spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Color.Gray);



//        //}

//    }

//    public class TimeLineBlockIndicator : UIElement
//    {
//        private UIElement _knob;
//        private Rectangle _timeLine;
//        private ActionBlock _connectedBlock;
//        private bool _dragging;
//        public float Value { get; private set; }

//        private UIText valueText;

//        public float MinValue { get; set; }
//        public float MaxValue { get; set; }

//        public string Label { get; private set; }

//        private UIText labelText;

//        public TimeLineBlockIndicator(ActionBlock connectedBlock, Rectangle timeLine, float minValue, float maxValue, string label)
//        {
//            _connectedBlock = connectedBlock;

//            _timeLine = timeLine;
//            _knob.Width.Set(0f, 1f);
//            _knob.Height.Set(0f, 1f);
//            MinValue = minValue;
//            MaxValue = maxValue;
//            _connectedBlock = connectedBlock;
//            Label = label;
//            Value = _connectedBlock.StartTime;
//            labelText = new(Label);

//            labelText.HAlign = 0.5f;
//            Append(labelText);

//            valueText = new($"{Value}s");
//            valueText.Top.Set(10f, 0);

//            Append(valueText);

//        }

//        public override void LeftMouseDown(UIMouseEvent evt)
//        {
//            base.LeftMouseDown(evt);
//            _dragging = true;
//        }


//        public override void LeftMouseUp(UIMouseEvent evt)
//        {
//            base.LeftMouseUp(evt);
//            _dragging = false;
//        }

//        public override void Update(GameTime gameTime)
//        {
//            base.Update(gameTime);

//            if (_dragging)
//            {

//                float mouseX = Main.mouseX - _timeLine.X;


//                float percentage = mouseX / _knob.Width.Pixels;
//                percentage = MathHelper.Clamp(percentage, 0f, 1f);


//                Value = MinValue + percentage * (MaxValue - MinValue);
//                valueText.SetText(Math.Round(Value, 2).ToString());
//                _connectedBlock.StartTime = Value;
//            }
//        }

//        //protected override void DrawSelf(SpriteBatch spriteBatch)
//        //{
//        //    base.DrawSelf(spriteBatch);


//        //    //Rectangle rect = GetDimensions().ToRectangle();
//        //    ////spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Color.Gray);


//        //    float percent = (Value - MinValue) / (MaxValue - MinValue);
//        //    int knobX = _timeLine.X + (int)(percent * _timeLine.Width) - 5;
//        //    _knob = new Rectangle(knobX, _timeLine.Y - 2, 10, _timeLine.Height + 4);

//        //    spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, _knob, Color.Red);
//        //}

//        protected override void DrawSelf(SpriteBatch spriteBatch)
//        {
//            base.DrawSelf(spriteBatch);


//            float percent = (Value - MinValue) / (MaxValue - MinValue);
//            int knobX = _timeLine.X + (int)(percent * _timeLine.Width) - 5;


//            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, new Rectangle(knobX, _timeLine.Y - 2, 10, _timeLine.Height + 4), Color.Red);
//        }
//    }
//}

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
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

                var knob = new TimeLineBlockIndicator(block, this, MinValue, MaxValue, KnobDeleteHandler);

                Append(knob);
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

    public class TimeLineBlockIndicator : UIElement
    {
        private UIElement _parentSlider;
        private ActionBlock _connectedBlock;
        private bool _dragging;

        public float Value { get; private set; }
        public float MinValue { get; set; }
        public float MaxValue { get; set; }
        public string Label { get; private set; }

        private UIText valueText;
        private UIText labelText;

        
        private const int KnobWidth = 10;

        public Action<ActionBlock> _deleteHandler;


        public TimeLineBlockIndicator(ActionBlock connectedBlock, UIElement parentSlider, float minValue, float maxValue, Action<ActionBlock> deleteHandler)
        {
            _deleteHandler = deleteHandler;
            _connectedBlock = connectedBlock;
            _parentSlider = parentSlider;
            MinValue = minValue;
            MaxValue = maxValue;
            //Label = $"{_connectedBlock.BlockName}-({_connectedBlock.Duration}s)";
            Label = _connectedBlock.InfoTag;
            Value = _connectedBlock.StartTime;
            

            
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

            //TODO: FIX BUG WHERE SLIDER'S RANGE DOESNT UPDATE WHEN LIFETIME IS CHANGED
            //TODO: FIX BUG WHERE SLIDER CANT BE MOVED WHEN DRAGGED TO THE END OF THE LINE
            base.Update(gameTime);

            if (_dragging)
            {
                Rectangle parentRect = _parentSlider.GetDimensions().ToRectangle();

                if (parentRect.Width > 0)
                {
                    // Calculate mouse position relative to the timeline track
                    float mouseX = Main.mouseX - parentRect.X;
                    float percentage = mouseX / parentRect.Width;
                    percentage = MathHelper.Clamp(percentage, 0f, 1f);

                    // Update values
                    Value = MinValue + percentage * (MaxValue - MinValue);
                    valueText.SetText($"{Math.Round(Value, 2)}s");
                    _connectedBlock.StartTime = Value;
                    Left.Set(0, Value / MaxValue);
                    Recalculate();
                }
            }
            else
            {
                // Keep UI in sync if the value is changed elsewhere outside dragging
                Value = _connectedBlock.StartTime;
                valueText.SetText($"{Math.Round(Value, 2)}s");
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);



            //Rectangle parentRect = _parentSlider.GetDimensions().ToRectangle();

            //// Calculate exact position based on current value percentage
            //float percent = (Value - MinValue) / (MaxValue - MinValue);
            //int knobX = parentRect.X + (int)(percent * parentRect.Width) - (KnobWidth / 2);

            //Rectangle visualKnob = new Rectangle(knobX, parentRect.Y - 2, KnobWidth, parentRect.Height + 4);

            //// Draw the indicator handle
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, this.GetDimensions().ToRectangle(), Color.Red);
        }
    }
}