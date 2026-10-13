using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.IO;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents
{
    /// <summary>
    /// UI wrapper used when importing sprites to select the sprite to be loaded in the previewer and to be used as the sprite for the item being created
    /// </summary>
    public class SpriteSelectionCard : UIElement
    {
        private readonly string _weaponPath;
        private UIPanel _background;
        private UIText _weaponName;
        private Texture2D _weaponAsset;
        private UIImage _weaponIcon;

        // Custom event that passes both the asset and the file path when clicked
        public event Action<string> CardSelected;

        public SpriteSelectionCard(string filePath)
        {
            _weaponPath = filePath;
            Width.Set(0f, 1f);
            Height.Set(60f, 0f);
        }

        public override void OnInitialize()
        {
            using (FileStream stream = new FileStream(_weaponPath, FileMode.Open, FileAccess.Read))
            {
                _weaponAsset = Texture2D.FromStream(Main.instance.GraphicsDevice, stream);

                _weaponIcon = new(_weaponAsset);
            }

            _background = new UIPanel();
            _background.Width.Set(0f, 1f);
            _background.Height.Set(0f, 1f);
            _background.SetPadding(6f);

            _weaponIcon.Left.Set(0f, 0f);
            _weaponIcon.VAlign = 0.5f;
            _weaponIcon.Width.Set(48f, 0f);
            _weaponIcon.Height.Set(48f, 0f);

            _weaponIcon.OnLeftClick += (evt, element) => CardSelected?.Invoke(_weaponPath);

            string cleanName = Path.GetFileNameWithoutExtension(_weaponPath);
            _weaponName = new UIText(cleanName, 0.45f, false);
            _weaponName.Left.Set(60f, 0f);
            _weaponName.VAlign = 0.5f;
            _weaponName.Height.Set(0f, 1f);
            _weaponName.Width.Set(-65f, 1f);

            _background.OnLeftClick += (evt, element) => CardSelected?.Invoke(_weaponPath);
            _background.Append(_weaponIcon);
            _background.Append(_weaponName);
            Append(_background);
        }

        // --- Commented-out / temporary code ---

        //override protected void DrawSelf(SpriteBatch spriteBatch)
        //{

        //    Rectangle rect = GetDimensions().ToRectangle();
        //    spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Color.Gray);

        //    Rectangle clipRect = GetClippingRectangle(spriteBatch);

        //    // Log it to your Launch.log file
        //    Terraria.ModLoader.ModContent.GetInstance<ZensLiveWorkshop>().Logger.Info(
        //        $"[Card Debug] ClipRect -> X: {clipRect.X}, Y: {clipRect.Y}, Width: {clipRect.Width}, Height: {clipRect.Height}"
        //    );

        //    base.DrawSelf(spriteBatch);
        //}
    }
}
