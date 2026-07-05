using Microsoft.CodeAnalysis.FlowAnalysis.DataFlow;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock; 


namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
    public enum ActionBlockType
    {
        Timed,
        Reactive,
        Control

    }
    internal class ActionBlockButton : UIImageButton
    {
        private ActionBlockType _type;
        protected Asset<Texture2D> _iconAsset; 

        private UIText _tooltipText = new UIText("Freeze projectile after 0.8 seconds", 0.8f);


        public event Action<ActionBlockButton> OnBlockSelected;

        public ActionBlockButton(ActionBlockType type) : base(TextureFetcher.GetActionBlockButtonTexture(type))
        {
            _iconAsset = TextureFetcher.GetActionBlockButtonTexture(type);
            _type = type;

            if (type == ActionBlockType.Timed)
            {
                _tooltipText.SetText("Freeze projectile after 0.8 seconds");
            }
            else
            {
                _tooltipText.SetText("");
            }

            _tooltipText.HAlign = 0.5f;
            _tooltipText.Top.Set(50, 0);
            Append(_tooltipText);


        }

        
        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
      
            OnBlockSelected?.Invoke(AddActionBlockToActiveSequence());
        }


      
        public virtual ActionBlockButton AddActionBlockToActiveSequence()
        {

            WorkshopValues.SELECTED_ACTION_BLOCKS.Add(new ActionBlock(3f, 0.8f, (proj) => {

                proj.dynamicRotation = false;
                
                proj.CurrentVelocity *= 0f; 
            }));
            return new ActionBlockButton(_type);
        }
    }

    //internal class TimedActionBlock : ActionBlockButton
    //{
    //    private float _duration;
    //    private float _elapsedTime;
    //    private float _activationTime;

       
    //    public float ActivationTime { get; set; }

        
    //    public Action<Projectile> Behavior { get; set; }

    //    public bool Active => _elapsedTime < _duration;

    //    public TimedActionBlock(float duration, float startTime) : base(ActionBlockType.Timed)
    //    {
    //        _duration = duration;
    //        _elapsedTime = 0f;
    //        _activationTime = startTime;
    //    }

       

       
    //    public override ActionBlockButton CloneBlock()
    //    {
    //        return new TimedActionBlock(_duration, _activationTime);
    //    }
    //}


}
