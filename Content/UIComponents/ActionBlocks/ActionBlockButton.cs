using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;


namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
    public enum ActionBlockType
    {
        Instant,
        Progressive,
        Reactive

    }

    /// <summary>
    /// The button found in the ActionBlockPicker class used to activate a block and add it to the timeline
    /// </summary>
    internal class ActionBlockButton : UIImageButton
    {
        protected Asset<Texture2D> _iconAsset;
        public int BlockType { get; private set; }

        
        public event Action<ActionBlock> OnBlockSelected;

        private Color _borderColor;

        public ActionBlockButton(int type) : base(ActionBlockLoader.GetTexture(type))
        {
            _iconAsset = ActionBlockLoader.GetTexture(type);
            
            BlockType = type;

            Width.Set(32, 0f);
            Height.Set(32, 0f);

            LoadBorder(ActionBlockLoader.GetUseType(type));
            
        }

        private void LoadBorder(BlockUseType useType)
        {

            
            switch (useType)
            {
                case BlockUseType.Instant:
                    _borderColor = Color.Green; break;
                case BlockUseType.Timed:
                    _borderColor = Color.BlueViolet; break;

            }
        }


        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);

           
            ActionBlock configuredBlock = AddActionBlockToActiveSequence();
            OnBlockSelected?.Invoke(configuredBlock);

            Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
        }

        
        public virtual ActionBlock AddActionBlockToActiveSequence()
        {
            ActionBlock runtimeBlock = ActionBlockLoader.CreateFreshInstance(BlockType);

            // MOCK CONFIGURATION
            //runtimeBlock.StartTime = 1; 
            WorkshopValues.SELECTED_ACTION_BLOCKS.Add(runtimeBlock);

            return runtimeBlock;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            
            Color drawColor = IsMouseHovering ? Color.White : Color.Gray;
            Color borderColor = _borderColor;
            if (IsMouseHovering)
            {
                borderColor = _borderColor * 1.3f;
                Main.instance.MouseText(ActionBlockLoader.GetDescription(BlockType));
            }

            Rectangle border = GetDimensions().ToRectangle();

            border.Inflate(8, 8);
            Utils.DrawInvBG(spriteBatch, border, borderColor);
            
            spriteBatch.Draw(_iconAsset.Value, GetDimensions().ToRectangle(), drawColor);
        }
    }





}
