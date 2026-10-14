using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.SpriteCutter
{
    /// <summary>
    /// Plays the cut frames in a small box, at WorkshopValues.ProjectileFrameTicks ticks per frame (fixed 1/60 s steps
    /// accumulated from the frame time, like the previewer).
    /// </summary>
    internal class FramePreview : UIElement
    {
        private const float FixedTimeStep = 1f / 60f;
        private static readonly Color BackdropColor = Color.Black * 0.5f;

        private readonly Texture2D _texture;
        private SpriteSheetCut _cut;
        private float _accumulatedTime;
        private int _tickCounter;
        private int _frameIndex;

        public FramePreview(Texture2D texture)
        {
            _texture = texture;
            OverrideSamplerState = SamplerState.PointClamp;
        }

        public SpriteSheetCut Cut
        {
            get => _cut;
            set
            {
                _cut = value;
                _frameIndex = 0;
                _tickCounter = 0;
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (_cut == null || !_cut.IsAnimated)
                return;

            _accumulatedTime += (float)gameTime.ElapsedGameTime.TotalSeconds;
            while (_accumulatedTime >= FixedTimeStep)
            {
                _accumulatedTime -= FixedTimeStep;
                if (++_tickCounter >= WorkshopValues.ProjectileFrameTicks)
                {
                    _tickCounter = 0;
                    _frameIndex = (_frameIndex + 1) % _cut.FrameCount;
                }
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle area = GetInnerDimensions().ToRectangle();
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, area, BackdropColor);

            Rectangle source = _cut != null ? _cut.Frames[_frameIndex % _cut.FrameCount] : _texture.Bounds;
            Rectangle destination = TextureFit.FitInto(area, source.Width, source.Height, out _);
            spriteBatch.Draw(_texture, destination, source, Color.White);
        }
    }
}
