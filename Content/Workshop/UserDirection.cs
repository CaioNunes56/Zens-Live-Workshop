using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// Directions the user sets (CircularSlider angles, <see cref="WorkshopValues.PreviewerShootingAngle"/>) are
    /// counter-clockwise with Y up, the way people read an angle on screen. The simulation, Terraria and the generated
    /// code are Y down (a positive angle turns clockwise). Convert once, where a setting becomes a simulation value.
    /// </summary>
    public static class UserDirection
    {
        /// <summary>The same on-screen arrow in Y-down coordinates: a Y-up direction or offset with its Y flipped.</summary>
        public static Vector2 ToScreen(Vector2 counterClockwise) => new Vector2(counterClockwise.X, -counterClockwise.Y);
    }
}
