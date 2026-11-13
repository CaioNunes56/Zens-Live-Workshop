using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// Everything "outside the projectile" a block can reach, behind ONE facade member
    /// (<see cref="IBehaviorProjectile.World"/>), so the projectile facade doesn't grow by a member per effect and the
    /// menu / world split is two small classes: Previewer.PreviewWorld (the menu previewer: its own approximate particles
    /// and shake, Previewer.PreviewEffects) and Projectiles.RealWorld (a real world: Terraria's Dust and camera modifiers).
    /// Every member is named after, and means, the Terraria member the generated code calls; positions are in the same
    /// space as <see cref="IBehaviorProjectile.Center"/> (spawn-relative in the menu, world pixels in a world), Y down.
    /// <para>Members are added by the step that first needs them (no speculative members; Plans/NewBlocks.md M1):
    /// step 3 = the effects half (dust, screen shake); step 4 adds the targets half (cursor, nearest enemy).
    /// See the behavior-world pattern (DRAFT).</para>
    /// </summary>
    public interface IBehaviorWorld
    {
        /// <summary>
        /// One particle: <c>Dust dust = Dust.NewDustPerfect(position, dustType, velocity, 0, default, scale);
        /// dust.noGravity = noGravity;</c> (a vanilla <c>DustID</c>). Visual only: the menu draws an approximation,
        /// a world the real dust; nothing on a dedicated server.
        /// </summary>
        void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity);

        /// <summary>
        /// A screen shake: <c>new PunchCameraModifier(from, direction, strength, vibrationsPerSecond, frames, range, id)</c>
        /// added to the camera (Main.instance.CameraModifiers; in the workshop arena StageCamera's own stack, since the
        /// arena camera overwrites the screen position after vanilla's modifiers). The shake fades out over
        /// <paramref name="frames"/> and with the distance from <paramref name="from"/> to the view's centre (none beyond
        /// <paramref name="range"/>). The menu shakes its own drawing.
        /// </summary>
        void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range);
    }
}
