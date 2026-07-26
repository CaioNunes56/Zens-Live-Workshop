using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents
{
    public class SpriteSelectionCard : UIElement
    {
        private UIPanel _background;
        private UIText _weaponName;

        private string _weaponPath;
        private Texture2D _weaponAsset;
        private UIImage _weaponIcon;

        // Custom event that passes both the asset and the file path when clicked
        public event Action<string> OnCardSelected;

        public SpriteSelectionCard(string filePath)
        {
            _weaponPath = filePath;

            using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                _weaponAsset = Texture2D.FromStream(Main.instance.GraphicsDevice, stream);

                _weaponIcon = new(_weaponAsset);
            }

            Width.Set(0f, 1f);  
            Height.Set(60f, 0f);

            _background = new UIPanel();
            _background.Width.Set(0f, 1f);
            _background.Height.Set(0f, 1f);
            _background.SetPadding(6f);


            _weaponIcon.Left.Set(0f, 0f);
            _weaponIcon.VAlign = 0.5f;
            _weaponIcon.Width.Set(48f, 0f); 
            _weaponIcon.Height.Set(48f, 0f);


            _weaponIcon.OnLeftClick += (evt, element) => OnCardSelected?.Invoke(_weaponPath);


            string cleanName = Path.GetFileNameWithoutExtension(filePath);
            _weaponName = new UIText(cleanName, 0.45f, false);
            _weaponName.Left.Set(60f, 0f); 
            _weaponName.VAlign = 0.5f;
            _weaponName.Height.Set(0f, 1f);
            _weaponName.Width.Set(-65f, 1f);

          
            _background.OnLeftClick += (evt, element) => OnCardSelected?.Invoke( _weaponPath);
        }

        public override void OnInitialize()
        {
            _background.Append(_weaponIcon);
            _background.Append(_weaponName);
            Append(_background);
        }
    }
}