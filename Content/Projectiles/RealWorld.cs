using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.World;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>
    /// A real world as the behaviour sees it (<see cref="IBehaviorWorld"/>, the in-world interpreter's): exactly the calls
    /// the generated code makes (ParticlesBlock / ScreenShakeBlock), in world pixels. One per
    /// <see cref="RealProjectileFacade"/>. See the behavior-world pattern (DRAFT).
    /// </summary>
    internal sealed class RealWorld : IBehaviorWorld
    {
        /// <summary>
        /// PunchCameraModifier's unique identity: CameraModifierStack.Add first removes the modifiers with the same identity
        /// (RemoveIdenticalModifiers), so a new shake from the workshop projectile replaces the running one instead of piling
        /// up. The generated code passes its ModProjectile's FullName, the same idea (one identity per projectile type).
        /// </summary>
        private const string ShakeIdentity = "ZensLiveWorkshop/WorkshopProjectileShake";

        /// <summary>
        /// <c>Dust.NewDustPerfect(position, dustType, velocity, 0, default, scale)</c> + <c>noGravity</c> (signature from
        /// tModLoader.dll; ExampleMod sets noGravity the same way). Skipped on a dedicated server (no graphics, nobody sees it),
        /// like the generated <c>if (!Main.dedServ)</c>.
        /// </summary>
        public void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity)
        {
            if (Main.dedServ)
                return;

            Dust dust = Dust.NewDustPerfect(position, dustType, velocity, 0, default, scale);
            dust.noGravity = noGravity;
        }

        /// <summary>
        /// ExampleMod MinionBossBody's call: a PunchCameraModifier on Main.instance.CameraModifiers. In the workshop arena
        /// StageCamera sets the screen position AFTER vanilla applies its modifiers, which would swallow the shake, so there
        /// it goes to StageCamera's own stack (applied after the arena framing). Nothing on a dedicated server (no camera).
        /// </summary>
        public void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range)
        {
            if (Main.dedServ)
                return;

            PunchCameraModifier modifier = new PunchCameraModifier(from, direction, strength, vibrationsPerSecond, frames, range, ShakeIdentity);
            if (WorkshopArena.IsPlayerInside)
                StageCamera.AddShake(modifier);
            else
                Main.instance.CameraModifiers.Add(modifier);
        }
    }
}
