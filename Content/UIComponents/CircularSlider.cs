using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;

namespace ZensLiveWorkshop.Content.UIComponents
{
    /// <summary>
    /// A 360 circular slider as used to determine the shooting angle in the live previewer
    /// </summary>
    public class CircularSlider : UIElement
    {
        private readonly UIText _labelText;
        private readonly UIText _valueText;
        private bool _dragging;

        // Angle in Radians (0 to MathHelper.TwoPi)
        public float CurrentAngle { get; private set; }

        public string Label { get; private set; }

        public CircularSlider(float horizontalPct, float verticalPct, float radius, string label)
        {
            // Give it a square size matching its diameter
            float diameter = radius * 2;
            Width.Set(diameter, 0f);
            Height.Set(diameter, 0f);
            Left.Set(0, horizontalPct);
            HAlign = horizontalPct;

            Label = label;
            _labelText = new UIText(Label);
            _labelText.HAlign = 0.5f;
            _labelText.Top.Set(-20f, 0f);
            Append(_labelText);

            _valueText = new UIText("0°");
            _valueText.HAlign = 0.5f;
            _valueText.VAlign = 0.5f;
            Append(_valueText);

            CurrentAngle = MathF.Atan2(WorkshopValues.PreviewerShootingAngle.Y, WorkshopValues.PreviewerShootingAngle.X);
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            _dragging = true;
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            _dragging = false;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (_dragging)
            {
                CalculatedStyle dimensions = GetDimensions();

                // 1. Find the exact screen pixel center of your circular element
                Vector2 center = new Vector2(
                    dimensions.X + dimensions.Width / 2f,
                    dimensions.Y + dimensions.Height / 2f
                );

                // 2. Vector pointing from the center to the mouse position
                Vector2 mousePos = new Vector2(Main.mouseX, Main.mouseY);
                Vector2 direction = mousePos - center;

                // 3. Atan2 returns angles from -PI to +PI.
                // We normalize it to a strictly positive 0 to 2*PI circle loop.
                float angle = MathF.Atan2(-direction.Y, direction.X);
                if (angle < 0f)
                {
                    angle += MathHelper.TwoPi;
                }

                CurrentAngle = angle;

                // Convert to degrees for human-readable display text
                float degrees = MathHelper.ToDegrees(CurrentAngle);
                _valueText.SetText($"{Math.Round(degrees, 0)}°");
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            CalculatedStyle dimensions = GetDimensions();
            Vector2 center = new Vector2(
                dimensions.X + dimensions.Width / 2f,
                dimensions.Y + dimensions.Height / 2f
            );
            float radius = dimensions.Width / 2f;

            // --- Draw the Visual Track Rim ---
            int segments = 36;
            float step = MathHelper.TwoPi / segments;
            for (int i = 0; i < segments; i++)
            {
                float a = i * step;
                // FLIP Y HERE (-MathF.Sin) to make the track map match the inverted tracking loop
                Vector2 edgePos = center + new Vector2(MathF.Cos(a), -MathF.Sin(a)) * radius;

                spriteBatch.Draw(
                    Terraria.GameContent.TextureAssets.MagicPixel.Value,
                    new Rectangle((int)edgePos.X - 2, (int)edgePos.Y - 2, 4, 4),
                    Color.Gray * 0.7f
                );
            }

            // --- Draw the Rotatable Selector Knob ---
            // FLIP Y HERE (-MathF.Sin) so the white knob visually matches the angle
            Vector2 knobOffset = new Vector2(MathF.Cos(CurrentAngle), -MathF.Sin(CurrentAngle)) * radius;
            Vector2 knobPos = center + knobOffset;

            Rectangle knobRect = new Rectangle((int)knobPos.X - 6, (int)knobPos.Y - 6, 12, 12);
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, knobRect, Color.White);
        }

        // --- Commented-out / temporary code ---

        //protected override void DrawSelf(SpriteBatch spriteBatch)
        //{
        //    //Rectangle rect = GetDimensions().ToRectangle();

        //    //spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Color.White);
        //}
    }
}
