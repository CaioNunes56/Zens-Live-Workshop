using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics;
using Terraria.Graphics.CameraModifiers;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// Stage mode step 2: in the arena the camera keeps the scene (the player and the dummies,
    /// <see cref="ArenaLayout.SceneCentreWorldX"/>: their midpoint, so it follows the position buttons) in the
    /// middle of the part of the screen the workshop UI doesn't cover (the UI covers the left
    /// <see cref="ArenaLayout.UIScreenWidthFraction"/>; it is always open in the arena, but if it isn't, e.g. for a
    /// frame around entering, the stage is centred). Vertically the floor under the stage spot is held at
    /// <see cref="ArenaLayout.StageFloorScreenFraction"/> of the visible height instead of vanilla following the player.
    /// <see cref="ModSystem.ModifyScreenPosition"/> runs in Main.DoDraw_UpdateCameraPosition after vanilla's own
    /// position, lerp and camera modifiers and before ClampScreenPositionToWorld (pattern <c>stage-lock-camera.md</c>).
    /// <para>Because it sets the position outright after vanilla's camera modifiers (Main.cs.patch:
    /// <c>instance.CameraModifiers.ApplyTo(ref screenPosition); PlayerLoader.ModifyScreenPosition(); SystemLoader.ModifyScreenPosition();</c>),
    /// a vanilla screen shake would be swallowed in the arena. So the arena has its own <see cref="CameraModifierStack"/>
    /// (<see cref="AddShake"/>; the Screen Shake Block reaches it through Projectiles.RealWorld), applied AFTER the
    /// framing: the world view shakes, the UI (drawn in screen space) stays still. Plans/NewBlocks.md M6.</para>
    /// </summary>
    public class StageCamera : ModSystem
    {
        /// <summary>
        /// The arena's camera modifiers (screen shakes), applied after the stage framing; null outside the arena (dropped
        /// on leaving, so a shake added on the way out doesn't play on the next entry). CameraModifierStack has a public
        /// constructor, Add and ApplyTo(ref Vector2) (tModLoader.dll metadata), the same type as Main.instance.CameraModifiers.
        /// </summary>
        private static CameraModifierStack _arenaModifiers;

        /// <summary>Adds a camera modifier (a PunchCameraModifier shake) to the arena's own stack.</summary>
        public static void AddShake(ICameraModifier modifier)
        {
            (_arenaModifiers ??= new CameraModifierStack()).Add(modifier);
        }

        public override void Unload()
        {
            _arenaModifiers = null;
        }
        /// <summary>
        /// In the arena the view is drawn at the default zoom (the zoom setting at 100%), whatever the player's zoom
        /// setting is, so the stage is framed the same for everyone and nobody is confused by a zoomed-in view. Only the
        /// drawing changes: Main.GameZoomTarget (the setting, saved to the config) is never touched, so leaving the arena
        /// "restores" it by itself and quitting inside can't save a wrong value. Main.DoDraw sets GameViewMatrix.Zoom =
        /// ForcedMinimumZoom * clamp(GameZoomTarget, 1, 2) and then calls this; the mouse's world position
        /// (PlayerInput.SetZoom_MouseInWorld) reads the same GameViewMatrix.Zoom, so aiming matches what is drawn.
        /// </summary>
        public override void ModifyTransformMatrix(ref SpriteViewMatrix Transform)
        {
            if (!WorkshopArena.IsPlayerInside)
                return;

            Transform.Zoom = new Vector2(Main.ForcedMinimumZoom);
        }

        public override void ModifyScreenPosition()
        {
            if (!WorkshopArena.IsPlayerInside)
            {
                _arenaModifiers = null;
                return;
            }

            float coveredFraction = WorkshopWorldUISystem.IsOpen ? ArenaLayout.UIScreenWidthFraction : 0f;
            float screenWidth = Main.screenWidth;
            float screenHeight = Main.screenHeight;
            // The visible world is screenWidth / zoom wide, centred on the screen's centre. The uncovered part's centre
            // sits coveredFraction * screenWidth / (2 * zoom) world pixels right of that centre: put the stage there.
            float zoom = Main.GameViewMatrix.Zoom.X;
            float uncoveredCentreOffset = coveredFraction * screenWidth / (2f * zoom);

            float sceneCentreX = ArenaLayout.SceneCentreWorldX(WorkshopProject.Current.Stage.PlayerPosition);
            Main.screenPosition.X = sceneCentreX - (screenWidth / 2f) - uncoveredCentreOffset;

            // Same for the height: the visible world is screenHeight / zoom tall around the screen's centre, and the
            // floor goes (StageFloorScreenFraction - 0.5) of that height below the centre.
            float stageFloorWorldY = ArenaLayout.FloorWorldYAt(ArenaLayout.StageSpotWorldX);
            float floorBelowCentre = (ArenaLayout.StageFloorScreenFraction - 0.5f) * screenHeight / Main.GameViewMatrix.Zoom.Y;

            Main.screenPosition.Y = stageFloorWorldY - (screenHeight / 2f) - floorBelowCentre;

            // Shakes last, on top of the framing (vanilla's own modifiers were applied before this hook and overwritten).
            _arenaModifiers?.ApplyTo(ref Main.screenPosition);
        }
    }
}
