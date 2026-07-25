using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.DataControl;
using ReLogic.Content;
using Microsoft.Xna.Framework.Graphics;


namespace ZensLiveWorkshop.Content.Menu.Windows
{
    internal class ClassSelectionMenu : UIElement
    {

        UIPanel _backgroundPanel;
        List<UIPanel> _weaponClassPanels;
        public override void OnInitialize()
        {
            base.OnInitialize();

            _backgroundPanel = new UIPanel();
            SetupMenu();


        }

        private void SetupMenu()
        {
            UIPanel panel;
            foreach (SupportedWeaponClass weaponClass in Enum.GetValues<SupportedWeaponClass>())
            {
                panel = CreateWeaponClassPanel(weaponClass);

                if (panel != null)
                {
                    continue;
                }

                _backgroundPanel.Append(panel);
            }
            
        }

        private UIPanel CreateWeaponClassPanel(SupportedWeaponClass weaponClass)
        {
            UIPanel weaponPanel = new();
            Asset<Texture2D> icon = TextureFetcher.GetMenuCreationCardTexture(weaponClass);

            if (icon is null)
            {
                return null;
            }
            UIImage weaponIcon = UIManager.CreateNewImageWidget(TextureFetcher.GetMenuCreationCardTexture(weaponClass), 0.5f, 0f, 1f, 0.8f );
            weaponIcon.SetPadding(10f);

            string label = weaponClass.ToString();

            UIText panelLabel = new(label, 2, true);
            panelLabel.HAlign = 0.5f;
            panelLabel.VAlign = 1f;
            


      

            //weaponIcon.ImageScale = 3;

            weaponPanel.Append(panelLabel);
            weaponPanel.Append(weaponIcon);

            return weaponPanel;
            
        }
    }
}
