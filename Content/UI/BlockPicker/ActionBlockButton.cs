using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.BlockPicker
{
    /// <summary>
    /// The button found in the ActionBlockPicker class used to activate a block and add it to the timeline
    /// </summary>
    internal class ActionBlockButton : UIImageButton
    {
        /// <summary>Width and height of the button, in pixels.</summary>
        public const float ButtonSize = 32f;
        /// <summary>How far the border is drawn outside the button on each side, in pixels.</summary>
        public const int BorderInflate = 8;

        private readonly Asset<Texture2D> _iconAsset;
        private Color _borderColor;

        public int BlockType { get; private set; }

        public event Action<ActionBlock> BlockSelected;

        public ActionBlockButton(int type) : base(ActionBlockLoader.GetTexture(type))
        {
            _iconAsset = ActionBlockLoader.GetTexture(type);

            BlockType = type;

            Width.Set(ButtonSize, 0f);
            Height.Set(ButtonSize, 0f);

            LoadBorder(ActionBlockLoader.GetUseType(type));
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);

            ActionBlock configuredBlock = AddActionBlockToActiveSequence();
            BlockSelected?.Invoke(configuredBlock);

            Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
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

            border.Inflate(BorderInflate, BorderInflate);
            Utils.DrawInvBG(spriteBatch, border, borderColor);

            spriteBatch.Draw(_iconAsset.Value, GetDimensions().ToRectangle(), drawColor);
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

        private ActionBlock AddActionBlockToActiveSequence()
        {
            ActionBlock runtimeBlock = ActionBlockLoader.CreateFreshInstance(BlockType);

            WorkshopValues.SelectedActionBlocks.Add(runtimeBlock);

            return runtimeBlock;

            // --- Commented-out / temporary code ---
            // MOCK CONFIGURATION (was right after CreateFreshInstance)
            //runtimeBlock.StartTime = 1;
        }
    }
}
