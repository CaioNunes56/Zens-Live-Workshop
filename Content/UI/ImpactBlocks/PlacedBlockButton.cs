using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.BlockPicker;

namespace ZensLiveWorkshop.Content.UI.ImpactBlocks
{
    /// <summary>
    /// Icon button for one block that is already placed (not a picker template): left click asks to edit it,
    /// right click asks to delete it. Only requests are raised; the owner changes WorkshopValues.SelectedActionBlocks.
    /// Drawn like <see cref="ActionBlockButton"/> (same size, border colour by block kind, border inside the rectangle).
    /// </summary>
    internal class PlacedBlockButton : UIElement
    {
        private readonly Asset<Texture2D> _iconAsset;
        private readonly Color _borderColor;
        private readonly string _hoverText;

        /// <summary>The placed block this button shows.</summary>
        public ActionBlock Block { get; }

        /// <summary>Left click: the user wants to change this block's settings. Nothing has been changed yet.</summary>
        public event Action<ActionBlock> EditRequested;

        /// <summary>Right click: the user wants to delete this block. Nothing has been removed yet.</summary>
        public event Action<ActionBlock> DeleteRequested;

        public PlacedBlockButton(ActionBlock block, string hoverText)
        {
            Block = block;
            _hoverText = hoverText;
            _iconAsset = ActionBlockLoader.GetTexture(block.Type);
            _borderColor = ActionBlockButton.BorderColorFor(block.UseType);

            this.WithSize(Dim.Px(ActionBlockButton.ButtonSize), Dim.Px(ActionBlockButton.ButtonSize));
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            EditRequested?.Invoke(Block);
            Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
        }

        public override void RightClick(UIMouseEvent evt)
        {
            base.RightClick(evt);
            DeleteRequested?.Invoke(Block);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Color iconColor = IsMouseHovering ? Color.White : Color.Gray;
            Color borderColor = _borderColor;
            if (IsMouseHovering)
            {
                borderColor = _borderColor * ActionBlockButton.HoverBorderBrightness;
                Main.instance.MouseText(_hoverText);
            }

            Rectangle border = GetDimensions().ToRectangle();
            Utils.DrawInvBG(spriteBatch, border, borderColor);

            Rectangle icon = border;
            icon.Inflate(-ActionBlockButton.BorderInflate, -ActionBlockButton.BorderInflate);
            spriteBatch.Draw(_iconAsset.Value, icon, iconColor);
        }
    }
}
