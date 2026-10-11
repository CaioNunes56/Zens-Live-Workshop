using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;
using rail;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents;



namespace ZensLiveWorkshop.Content.Widgets.PlayerPreview
{
    /// <summary>
    /// A wrapper for the previewer UI element. Used to set the sizes of the window without mixing this logic to the rest of the previewer
    /// </summary>
    internal class PlayerPreviewerBox : UIElement
    {
        
        public ResizeKnob resizeKnob;

        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;
        private PlayerPreviewer previewer;

        private bool _isResizeable = false;
        public bool isResizable
        {
            get => _isResizeable;

            set
            {
                
                if (resizeKnob != null)
                {
                    if (value)
                    {
                        resizeKnob.Width.Set(30, 0);
                        resizeKnob.Height.Set(15, 0);
                    }
                    else resizeKnob.Width.Set(0, 0);
                }
                

                _isResizeable = value;
            }
        }

        public override void OnInitialize()
        {
            isResizable = false;
            resizeKnob = UIManager.CreateNewWidget<ResizeKnob>(0.5f, 0, 0, 0, false);


            previewer = new PlayerPreviewer();


            BackgroundPanel = new UIPanel();


            BackgroundPanel.Width.Set(0, 1f);
            BackgroundPanel.Height.Set(0f, 1f);
            BackgroundPanel.HAlign = 0.5f;
            BackgroundPanel.VAlign = 1f;

            ScreenHeader = new UIText("Previewer", 1.2f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;


            Append(BackgroundPanel);

            BackgroundPanel.Append(resizeKnob);
            //BackgroundPanel.Append(ScreenHeader);
            BackgroundPanel.Append(previewer);

            
        }

        public override void Update(GameTime gameTime)
        {
            
            base.Update(gameTime);
            
        }

        // Add these fields to the top of your PlayerPreviewerBox class
        private const float MIN_WIDTH = 150f;
        private const float MIN_HEIGHT = 150f;

        public void TargetResize(float newWidth, float newHeight)
        {
            if (!isResizable) return;

            // 1. Prevent resizing past screen boundaries or minimum constraints
            //float maxSafeWidth = Main.screenWidth - 40f;
            //float maxSafeHeight = Main.screenHeight - 40f;

            //float clampedWidth = MathHelper.Clamp(newWidth, MIN_WIDTH, maxSafeWidth);
            //float clampedHeight = MathHelper.Clamp(newHeight, MIN_HEIGHT, maxSafeHeight);

            // 2. Change the dimensions to absolute pixels instead of 100% parent scale
            Width.Set(30, 0f);
            Height.Set(40, 0f);

            // 3. Crucial: Tell tModLoader to instantly re-align child elements
            Recalculate();
        }




    }
}
