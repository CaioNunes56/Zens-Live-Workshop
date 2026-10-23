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
        /// <summary>Width and height of the block icon, in pixels.</summary>
        public const int IconSize = 24;
        /// <summary>Thickness of the block-type border around the icon on each side, in pixels.</summary>
        public const int BorderInflate = 4;
        /// <summary>
        /// Width and height of the whole button. The border is drawn inside the button's own rectangle, not outside it,
        /// so clipping containers (UIGrid, UIList) never cut it off.
        /// </summary>
        public const float ButtonSize = IconSize + (2 * BorderInflate);
        /// <summary>The border colour is multiplied by this while hovered.</summary>
        public const float HoverBorderBrightness = 1.3f;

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

            // The button only creates the instance; the owner (TimelineControlPanel) adds it to
            // the behaviour graph (WorkshopValues.Behavior), so a pick is added exactly once.
            ActionBlock configuredBlock = ActionBlockLoader.CreateFreshInstance(BlockType);
            BlockSelected?.Invoke(configuredBlock);

            Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Color drawColor = IsMouseHovering ? Color.White : Color.Gray;
            Color borderColor = _borderColor;
            if (IsMouseHovering)
            {
                borderColor = _borderColor * HoverBorderBrightness;
                Main.instance.MouseText(ActionBlockLoader.GetDescription(BlockType));
            }

            Rectangle border = GetDimensions().ToRectangle();
            Utils.DrawInvBG(spriteBatch, border, borderColor);

            Rectangle icon = border;
            icon.Inflate(-BorderInflate, -BorderInflate);
            spriteBatch.Draw(_iconAsset.Value, icon, drawColor);
        }

        private void LoadBorder(BlockUseType useType)
        {
            _borderColor = BorderColorFor(useType);
        }

        /// <summary>Border colour that tells the block kinds apart (picker and placed-block buttons alike).</summary>
        public static Color BorderColorFor(BlockUseType useType)
        {
            switch (useType)
            {
                case BlockUseType.Timed:
                    return Color.BlueViolet;
                case BlockUseType.Impact:
                    return Color.OrangeRed;
                case BlockUseType.Instant:
                default:
                    return Color.Green;
            }
        }
    }
}
