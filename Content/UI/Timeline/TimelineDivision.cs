using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// One tick of a timeline track's scale: a thin bar from the top of the track, centred on its time. A major tick
    /// is taller and has its time label under it, inside the track. Sizes: <see cref="BehaviourPanelLayout"/>.
    /// </summary>
    internal class TimelineDivision : UIElement
    {
        private readonly float _tickWidth;
        private readonly float _tickHeightFraction;

        /// <summary>A minor tick at <paramref name="fraction"/> (0..1) of the track's time axis.</summary>
        public TimelineDivision(float fraction)
            : this(fraction, BehaviourPanelLayout.MinorTickWidth, BehaviourPanelLayout.MinorTickHeightFraction)
        {
        }

        /// <summary>A major tick with its label.</summary>
        /// <param name="labelAlign">Where the label sits on the tick: 0 = starts at it (the first tick), 0.5 = centred,
        /// 1 = ends at it (a tick on the track's end), so no label leaves the track.</param>
        public TimelineDivision(float fraction, string label, float labelAlign)
            : this(fraction, BehaviourPanelLayout.MajorTickWidth, BehaviourPanelLayout.MajorTickHeightFraction)
        {
            UIText text = new UIText(label, BehaviourPanelLayout.LabelTextScale).WithAlign(labelAlign, 1f);
            text.IgnoresMouseInteraction = true;
            Append(text);
        }

        private TimelineDivision(float fraction, float tickWidth, float tickHeightFraction)
        {
            _tickWidth = tickWidth;
            _tickHeightFraction = tickHeightFraction;

            // Centred on its time; as tall as the track's inner area so the label can sit at its bottom.
            this.WithSize(Dim.Px(tickWidth), Dim.Fill()).WithLeft(Dim.Of(-tickWidth / 2f, fraction));
            IgnoresMouseInteraction = true;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            CalculatedStyle area = GetDimensions();
            float centreX = area.X + (area.Width / 2f);

            Rectangle tick = new Rectangle(
                (int)MathF.Round(centreX - (_tickWidth / 2f)),
                (int)area.Y,
                (int)_tickWidth,
                (int)(area.Height * _tickHeightFraction));

            spriteBatch.Draw(TextureAssets.MagicPixel.Value, tick, Color.White);
        }
    }
}
