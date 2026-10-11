using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.Menu;

namespace YourModNamespace
{

    /// <summary>
    /// Handles the creation of the mod's UI and how it fits in the main menu. You dont need to do anything here, the setup is done
    /// </summary>
    public class MenuManager : ModSystem
    {

        public static int MySubMenuMode = 1;
        private UserInterface _myCustomInterface;
        private WorkshopUIState _myUIState;
        private bool testswitch = false;




        public override void Load()
        {
            On_Main.DrawMenu += AddAndHandleCustomMenu;


            if (!Main.dedServ)
            {
                _myCustomInterface = new UserInterface();
                _myUIState = new WorkshopUIState();
                _myUIState.Activate();
            }
        }
        private bool _hasClicked = false;

        private void AddAndHandleCustomMenu(On_Main.orig_DrawMenu orig, Main self, GameTime gameTime)
        {

            if (Main.menuMode == 0)
            {


                int buttonWidth = 240;
                int buttonHeight = 40;
                int buttonX = (Main.screenWidth / 2) - (buttonWidth / 2);
                int buttonY = Main.screenHeight - 120;

                Rectangle customButtonBounds = new Rectangle(buttonX, buttonY, buttonWidth, buttonHeight);
                Point mousePoint = new Point((int)Main.MouseScreen.X, (int)Main.MouseScreen.Y);
                Color textColor = Color.White;


                if (customButtonBounds.Contains(mousePoint))
                {
                    textColor = Color.Yellow;

                    if (Main.mouseLeft)
                    {
                        _hasClicked = true;
                    }
                    else if (_hasClicked)
                    {
                        _hasClicked = false;
                        Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuOpen);

                        Main.mouseLeft = false;
                        Main.mouseLeftRelease = false;


                        Main.menuMode = 999;
                        MySubMenuMode = 1;




                    }
                }
                else
                {
                    _hasClicked = false;
                }


                string buttonText = "Zen's Weapon Workshop";
                Vector2 textSize = Terraria.GameContent.FontAssets.MouseText.Value.MeasureString(buttonText);

                float textX = customButtonBounds.X + (customButtonBounds.Width / 2f) - (textSize.X / 2f);
                float textY = customButtonBounds.Y + (customButtonBounds.Height / 2f) - (textSize.Y / 2f);
                Vector2 textPosition = new Vector2(textX, textY);


                Terraria.UI.Chat.ChatManager.DrawColorCodedStringWithShadow(
                    Main.spriteBatch,
                    Terraria.GameContent.FontAssets.MouseText.Value,
                    buttonText,
                    textPosition,
                    textColor,
                    0f, Vector2.Zero, Vector2.One
                );

                orig(self, gameTime);
                return;
            }

            if (Main.menuMode == 999)
            {
                Main.LogoA = 0;
                Main.LogoB = 0;
                Main.LogoT = false;

                if (Microsoft.Xna.Framework.Input.Keyboard.GetState().IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape))
                {

                    //if (testswitch)
                    //{
                    //    Main.menuMode = 0;
                    //    MySubMenuMode = 0;
                    //    testswitch = false;
                    //    _myCustomInterface.SetState(null);

                    //}
                    //else
                    //{

                    //}

                    //_myUIState.Activate();

                    Main.menuMode = 0;
                    MySubMenuMode = 0;
                    testswitch = false;
                    _myCustomInterface.SetState(null);

                    orig(self, gameTime);
                    return;
                }

                switch (MySubMenuMode)
                {
                    case 1:
                        if (_myCustomInterface.CurrentState == null)
                        {
                            _myCustomInterface.SetState(_myUIState);
                        }
                        _myCustomInterface.Update(gameTime);
                        _myCustomInterface.Draw(Main.spriteBatch, gameTime);
                        break;
                }

                orig(self, gameTime);
                return;
            }

            orig(self, gameTime);
        }


    }
}


