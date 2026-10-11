using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.UI;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.UIComponents
{

    /// <summary>
    /// Knob found at the edge of windows that can be dragged to resize the window (IS CURRENTLY BROKEN (im having a hard time making this work :( ))
    /// </summary>
    internal class ResizeKnob : UIElement
    {


        private bool isDragging = false;
        private Vector2 dragStartOffset;

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);

            // Get the parent PlayerPreviewerBox container
            if (Parent?.Parent is PlayerPreviewerBox parentBox && parentBox.isResizable)
            {
                isDragging = true;
                CalculatedStyle parentDims = parentBox.GetDimensions();

                // Store where the mouse clicked relative to the current width/height
                dragStartOffset = new Vector2(
                    evt.MousePosition.X - parentDims.Width,
                    evt.MousePosition.Y - parentDims.Height
                );
            }
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            isDragging = false;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            // While the player holds down the mouse button and drags
            if (isDragging && Parent?.Parent is PlayerPreviewerBox parentBox)
            {
                CalculatedStyle parentDims = parentBox.GetDimensions();

                // Calculate the new target dimensions based on mouse position
                float targetWidth = Main.mouseX - parentDims.X;
                float targetHeight = Main.mouseY - parentDims.Y;

                // Send the sizing request up to the window
                parentBox.TargetResize(targetWidth, targetHeight);
            }
        }


        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);


            Rectangle rect = GetDimensions().ToRectangle();
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Color.Purple);



        }
    }
}
