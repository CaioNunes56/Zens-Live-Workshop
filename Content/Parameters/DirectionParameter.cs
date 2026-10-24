using Microsoft.Xna.Framework;
using System;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>
    /// A direction the user sets on a circular slider: radians as seen on screen, 0 = right, counter-clockwise (Y up),
    /// in [0, 2π]; other angles are wrapped into that range. <see cref="ToScreenVector"/> turns it into the Y-down vector
    /// the simulation and the generated code use, so every block converts and rounds the same way.
    /// </summary>
    public class DirectionParameter : Parameter<float>
    {
        /// <summary>Default <see cref="VectorDecimals"/>.</summary>
        public const int DefaultVectorDecimals = 4;

        /// <summary>Decimals each component of <see cref="ToScreenVector"/> is rounded to, in the previewer and the generated code alike.</summary>
        public int VectorDecimals { get; init; } = DefaultVectorDecimals;

        public DirectionParameter(string key, string label, float defaultRadians)
            : base(key, label, defaultRadians)
        {
        }

        public override float Normalize(float value)
        {
            if (!float.IsFinite(value))
                return Default;
            if (value >= 0f && value <= MathHelper.TwoPi)
                return value;

            float wrapped = value % MathHelper.TwoPi;
            return wrapped < 0f ? wrapped + MathHelper.TwoPi : wrapped;
        }

        /// <summary>
        /// <paramref name="length"/> along the user's direction, in Terraria's Y-down convention: each component is
        /// rounded first (<see cref="VectorDecimals"/>), then flipped into screen coordinates (<see cref="UserDirection"/>).
        /// </summary>
        public Vector2 ToScreenVector(float radians, float length)
        {
            return UserDirection.ToScreen(new Vector2(
                FloatParameter.Round(MathF.Cos(radians) * length, VectorDecimals),
                FloatParameter.Round(MathF.Sin(radians) * length, VectorDecimals)));
        }

        protected override bool TryConvert(object value, out float converted, out string error)
        {
            if (NumberConversion.TryToDouble(value, out double number) && double.IsFinite(number))
            {
                converted = (float)number;
                error = null;
                return true;
            }

            converted = 0f;
            error = $"{Key} expects an angle in radians, not {Describe(value)}.";
            return false;
        }
    }
}
