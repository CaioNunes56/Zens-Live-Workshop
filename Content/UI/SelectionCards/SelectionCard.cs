using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop.Categories;

namespace ZensLiveWorkshop.Content.UI.SelectionCards
{
    /// <summary>
    /// One creation card (<see cref="CreationCategory"/>): its art fitted into the card (whole-number upscale, pixel art
    /// stays crisp) with a label bar across the lower part. Active: the category's accent colour, brighter with a gold
    /// border while hovered, <see cref="Selected"/> on a left click. Upcoming: black, the art a barely visible silhouette,
    /// grey label, "Coming soon" on hover, no click. The caller (<see cref="SelectionCardGrid"/>) sizes the card.
    /// </summary>
    internal class SelectionCard : UIPanel
    {
        /// <summary>Where the label bar starts and ends, as a fraction of the card's height (the art continues below it).</summary>
        public const float LabelBarTop = 0.62f;
        public const float LabelBarBottom = 0.80f;
        /// <summary>Space between the card's edge and the art, in pixels.</summary>
        private const float ArtInset = 12f;
        private const float LabelTextScale = 0.6f;
        /// <summary>Room kept free on each side of the label inside its bar, in pixels.</summary>
        private const float LabelSideInset = 6f;
        private const string ComingSoonText = "Coming soon";

        private static readonly Color UpcomingBackground = Color.Black;
        /// <summary>The art of an upcoming card: tinted near-black so only its outline shows.</summary>
        private static readonly Color UpcomingArtTint = new Color(28, 28, 28);
        private static readonly Color UpcomingLabelColor = Color.Gray;
        private static readonly Color UpcomingBarBackground = new Color(16, 16, 16);
        private static readonly Color ActiveBarBackground = Color.Black * 0.55f;
        private static readonly Color IdleBorder = Color.Black;
        private static readonly Color HoverBorder = LabeledButton.SelectedBackground;
        /// <summary>The accent colour is multiplied by this while hovered.</summary>
        private const float HoverBrightness = 1.35f;

        private readonly Asset<Texture2D> _art;
        private readonly UIPanel _labelBar;
        private readonly UIText _label;
        /// <summary>The scale the label is drawn at now (smaller than LabelTextScale when the card is too narrow for it).</summary>
        private float _labelScale = LabelTextScale;

        public CreationCategory Category { get; }

        /// <summary>The card was clicked (active cards only).</summary>
        public event Action<CreationCategory> Selected;

        public SelectionCard(CreationCategory category)
        {
            Category = category;
            _art = TextureFetcher.GetCardArt(category.Art);
            SetPadding(0f);
            // Pixel art: no smoothing when scaled up (same UNVERIFIED note as SpriteSheetView).
            OverrideSamplerState = SamplerState.PointClamp;

            _labelBar = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Pct(LabelBarBottom - LabelBarTop))
                .WithTop(Dim.Pct(LabelBarTop))
                .WithPadding(0f);
            _labelBar.BackgroundColor = category.Upcoming ? UpcomingBarBackground : ActiveBarBackground;
            // The card is the one click and hover target (as LabeledButton).
            _labelBar.IgnoresMouseInteraction = true;

            UIText label = new UIText(category.Label, LabelTextScale, large: true).WithAlign(0.5f, 0.5f);
            label.IgnoresMouseInteraction = true;
            if (category.Upcoming)
                label.TextColor = UpcomingLabelColor;
            _label = label;
            _labelBar.Append(label);
            Append(_labelBar);
        }

        /// <summary>The label fits its bar (pattern ui-text-fit): drawn smaller when the card is too narrow for it at full size.</summary>
        public override void Recalculate()
        {
            base.Recalculate();
            float room = _labelBar.GetInnerDimensions().Width - (2f * LabelSideInset);
            float fullWidth = TextShortener.LargeWidth(Category.Label, LabelTextScale);
            float scale = room > 0f && fullWidth > room ? LabelTextScale * room / fullWidth : LabelTextScale;
            if (scale != _labelScale)
            {
                _labelScale = scale;
                _label.SetText(Category.Label, scale, true);
                _labelBar.Recalculate();
            }
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            if (!Category.Upcoming)
                Selected?.Invoke(Category);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            bool hovered = IsMouseHovering;
            if (Category.Upcoming)
            {
                BackgroundColor = UpcomingBackground;
                BorderColor = IdleBorder;
                if (hovered)
                    Main.instance.MouseText(ComingSoonText);
            }
            else
            {
                BackgroundColor = hovered ? Category.AccentColor * HoverBrightness : Category.AccentColor;
                BorderColor = hovered ? HoverBorder : IdleBorder;
            }
            base.DrawSelf(spriteBatch);

            Texture2D texture = _art.Value;
            Rectangle area = GetInnerDimensions().ToRectangle();
            area.Inflate(-(int)ArtInset, -(int)ArtInset);
            Rectangle destination = TextureFit.FitInto(area, texture.Width, texture.Height, out _);
            spriteBatch.Draw(texture, destination, Category.Upcoming ? UpcomingArtTint : Color.White);
        }
    }
}
