using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics;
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
    /// </summary>
    public class StageCamera : ModSystem
    {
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
                return;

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
        }
    }
}
