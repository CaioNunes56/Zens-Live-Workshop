using Microsoft.CodeAnalysis.FlowAnalysis.DataFlow;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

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

       
        public event Action<ActionBlockButton> OnBlockSelected;

        public ActionBlockButton(ActionBlockType type) : base(TextureFetcher.GetActionBlockButtonTexture(type))
        {
            _iconAsset = TextureFetcher.GetActionBlockButtonTexture(type);
            _type = type;
        }

        
        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
      
            OnBlockSelected?.Invoke(CloneBlock());
        }


      
        public virtual ActionBlockButton CloneBlock()
        {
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
