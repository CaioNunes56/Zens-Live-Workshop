using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.IO;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Windows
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
            this.WithSize(Dim.Fill(), Dim.Px(60f));
        }

        public override void OnInitialize()
        {
            using (FileStream stream = new FileStream(_weaponPath, FileMode.Open, FileAccess.Read))
            {
                _weaponAsset = Texture2D.FromStream(Main.instance.GraphicsDevice, stream);

                _weaponIcon = new(_weaponAsset);
            }

            _background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill())
                .WithPadding(6f);

            _weaponIcon
                .WithSize(Dim.Px(48f), Dim.Px(48f))
                .WithLeft(Dim.Px(0f))
                .WithVAlign(0.5f);

            _weaponIcon.OnLeftClick += (evt, element) => CardSelected?.Invoke(_weaponPath);

            string cleanName = Path.GetFileNameWithoutExtension(_weaponPath);
            _weaponName = new UIText(cleanName, 0.45f, false)
                .WithSize(Dim.Fill(-65f), Dim.Fill())
                .WithLeft(Dim.Px(60f))
                .WithVAlign(0.5f);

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
