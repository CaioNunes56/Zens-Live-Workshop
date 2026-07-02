using Microsoft.CodeAnalysis.FlowAnalysis.DataFlow;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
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
    internal abstract class ActionBlock : UIImageButton
    {
        private ActionBlockType _type;
        protected Asset<Texture2D> _iconAsset; 

       
        public event Action<ActionBlock> OnBlockSelected;

        public ActionBlock(Asset<Texture2D> iconAsset, ActionBlockType type) : base(iconAsset)
        {
            _iconAsset = iconAsset;
            _type = type;
        }

        
        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
      
            OnBlockSelected?.Invoke(CloneBlock());
        }

        public abstract bool Execute();


      
        public abstract ActionBlock CloneBlock();
    }

    internal class TimedActionBlock : ActionBlock
    {
        private float _duration;
        private float _elapsedTime;
        private float _startTime;

        public bool Active => _elapsedTime < _duration;

        public TimedActionBlock(Asset<Texture2D> iconAsset, float duration, float startTime) : base(iconAsset, ActionBlockType.Timed)
        {
            _duration = duration;
            _elapsedTime = 0f;
            _startTime = startTime;
        }

        public override bool Execute() => true;

       
        public override ActionBlock CloneBlock()
        {
            return new TimedActionBlock(_iconAsset, _duration, _startTime);
        }
    }


}
