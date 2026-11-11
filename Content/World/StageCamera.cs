using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.UI;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// Stage mode step 2: in the arena the camera keeps the stage spot (<see cref="ArenaLayout.StageSpotWorldX"/>) in the
    /// middle of the part of the screen the workshop UI doesn't cover (the UI covers the left
    /// <see cref="ArenaLayout.UIScreenWidthFraction"/>; it is always open in the arena, but if it isn't, e.g. for a
    /// frame around entering, the stage is centred). Only the horizontal position changes; vertically vanilla keeps following the player.
    /// <see cref="ModSystem.ModifyScreenPosition"/> runs in Main.DoDraw_UpdateCameraPosition after vanilla's own
    /// position, lerp and camera modifiers and before ClampScreenPositionToWorld (pattern <c>stage-lock-camera.md</c>).
    /// </summary>
    public class StageCamera : ModSystem
    {
        public override void ModifyScreenPosition()
        {
            if (!WorkshopArena.IsPlayerInside)
                return;

            float coveredFraction = WorkshopWorldUISystem.IsOpen ? ArenaLayout.UIScreenWidthFraction : 0f;
            float screenWidth = Main.screenWidth;
            // The visible world is screenWidth / zoom wide, centred on the screen's centre. The uncovered part's centre
            // sits coveredFraction * screenWidth / (2 * zoom) world pixels right of that centre: put the stage there.
            float zoom = Main.GameViewMatrix.Zoom.X;
            float uncoveredCentreOffset = coveredFraction * screenWidth / (2f * zoom);

            Main.screenPosition.X = ArenaLayout.StageSpotWorldX - (screenWidth / 2f) - uncoveredCentreOffset;
        }
    }
}
