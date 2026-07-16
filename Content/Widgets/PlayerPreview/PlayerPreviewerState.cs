using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using Microsoft.Xna.Framework;



namespace ZensLiveWorkshop.Content.Widgets.PlayerPreview
{
    internal class PlayerPreviewerState : UIState
    {
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;
        private PlayerPreviewer previewer;

        public override void OnInitialize()
        {

            previewer = new PlayerPreviewer();


            BackgroundPanel = new UIPanel();


            BackgroundPanel.Width.Set(0, 1f);
            BackgroundPanel.Height.Set(0f, 0.6f);
            BackgroundPanel.HAlign = 0.5f;
            BackgroundPanel.VAlign = 1f;

            ScreenHeader = new UIText("Previewer", 1.2f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;

            BackgroundPanel.Append(ScreenHeader);
            BackgroundPanel.Append(previewer);

            Append(BackgroundPanel);
        }
    }
}
