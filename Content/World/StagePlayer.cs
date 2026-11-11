using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Hud;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// Stage lock and stage swinging (Plans/StageMode.md decisions 1 and 6, steps 2 and 5): in the arena the local player
    /// stands on their stage spot (<see cref="ArenaLayout.PlayerSpotWorldX"/> for WorkshopProject.Current.Stage) holding
    /// the workshop weapon, and does nothing but swing it:
    /// <list type="bullet">
    /// <item>Controls are cleared every tick after vanilla read them (<see cref="SetControls"/>: no walking, jumping,
    /// grappling, mounting, inventory, map, smart cursor, quick heal...), any other item is refused
    /// (<see cref="CanUseItem"/>) and the horizontal position is pinned (<see cref="PreUpdateMovement"/>, right before
    /// vanilla applies the velocity). Gravity still acts, so the player stands on the floor as usual.</item>
    /// <item>Swinging: auto-swing (off by default) presses "use item" every tick, so a new swing starts as soon as the last one
    /// ends (the weapon's use time), aimed with the shooting angle (RuntimeItem.ModifyShootStats) and facing that way;
    /// manual mode (default) leaves vanilla's click alone, so a click on the stage swings toward the cursor, except a click
    /// over our UI or one that started there (<see cref="ClickBelongsToUI"/>).</item>
    /// <item>The workshop weapon is put in the hand (<see cref="HoldWorkshopWeapon"/>): the hotbar and inventory are
    /// hidden in the arena, so the player couldn't pick it themselves.</item>
    /// </list>
    /// Hook order read from tModLoader's IL (pattern <c>stage-lock-camera.md</c>).
    /// </summary>
    public class StagePlayer : ModPlayer
    {
        /// <summary>Main inventory slots (hotbar 0-9 + 40 more); 50-57 are coins and ammo, 58 the mouse item.</summary>
        private const int MainInventorySlots = 50;
        /// <summary>The hotbar slots the selected item can be (selectedItem 0-9).</summary>
        private const int HotbarSlots = 10;
        private const string GiveWeaponContext = "ZensLiveWorkshop_StageWeapon";

        /// <summary>One workshop weapon given per visit, so a full inventory (the item drops instead) doesn't spawn one per tick.</summary>
        private bool _gaveWeaponThisVisit;

        /// <summary>The current left click started over our UI: it never swings, even dragged onto the stage, until released.</summary>
        private bool _clickStartedOnUI;

        /// <summary>The lock applies to the local player in the arena; remote players are their own client's business.</summary>
        private bool IsLocked => Player.whoAmI == Main.myPlayer && WorkshopArena.IsPlayerInside;

        private static StageDefinition Stage => WorkshopProject.Current.Stage;

        public override void PreUpdate()
        {
            if (!IsLocked)
            {
                _gaveWeaponThisVisit = false;
                return;
            }

            HoldWorkshopWeapon();
        }

        /// <summary>
        /// Swaps the workshop weapon into the selected hotbar slot (only positions change), or gives one (like
        /// <c>/zlw item</c>) if the player has none; it is picked up into the inventory and swapped in on a later tick.
        /// </summary>
        private void HoldWorkshopWeapon()
        {
            if (Player.HeldItem.ModItem is RuntimeItem || Player.itemAnimation > 0 || Player.selectedItem >= HotbarSlots)
                return;

            for (int i = 0; i < MainInventorySlots; i++)
            {
                if (Player.inventory[i].ModItem is RuntimeItem)
                {
                    (Player.inventory[Player.selectedItem], Player.inventory[i]) = (Player.inventory[i], Player.inventory[Player.selectedItem]);
                    return;
                }
            }

            if (!_gaveWeaponThisVisit)
            {
                _gaveWeaponThisVisit = true;
                Player.QuickSpawnItem(Player.GetSource_Misc(GiveWeaponContext), ModContent.ItemType<RuntimeItem>());
            }
        }

        public override void SetControls()
        {
            if (!IsLocked)
                return;

            Player.controlLeft = false;
            Player.controlRight = false;
            Player.controlUp = false;
            Player.controlDown = false;
            Player.controlDownHold = false;
            Player.controlJump = false;
            Player.controlUseTile = false;
            Player.controlThrow = false;
            Player.controlInv = false;
            Player.controlHook = false;
            Player.controlMount = false;
            Player.controlTorch = false;
            Player.controlSmart = false;
            Player.controlMap = false;
            Player.controlQuickHeal = false;
            Player.controlQuickMana = false;
            Player.controlCreativeMenu = false;

            if (Player.HeldItem.ModItem is not RuntimeItem)
            {
                Player.controlUseItem = false;
            }
            else if (Stage.AutoSwing)
            {
                // Held down and "released" every tick: the weapon isn't autoReuse, and vanilla only starts a new use
                // when releaseUseItem is set (it starts one only when the last swing is over, itemAnimation == 0).
                Player.controlUseItem = true;
                Player.releaseUseItem = true;
            }
            else if (ClickBelongsToUI())
            {
                // Manual: vanilla's own click is kept, except one that belongs to our UI. Vanilla already ignores clicks
                // while mouseInterface is set, but our layers set it while drawing (pattern in-game-ui.md), so this
                // checks the UI directly.
                Player.controlUseItem = false;
            }

            // An inventory left open on the way in would stay open (its toggle is blocked above): close it.
            Main.playerInventory = false;
        }

        /// <summary>
        /// Manual mode: true while the mouse is over the workshop UI or the HUD button, or the button is still held from a
        /// click that started there (e.g. dragging a slider's knob past the UI's edge).
        /// </summary>
        private bool ClickBelongsToUI()
        {
            bool overUI = WorkshopWorldUISystem.IsMouseOverUI || WorkshopHudSystem.IsMouseOverButton;
            if (!Main.mouseLeft)
                _clickStartedOnUI = false;
            else if (Main.mouseLeftRelease)       // pressed this frame
                _clickStartedOnUI = overUI;

            return overUI || _clickStartedOnUI;
        }

        public override bool CanUseItem(Item item)
        {
            if (!IsLocked)
                return true;

            return item.ModItem is RuntimeItem;
        }

        public override void PreUpdateMovement()
        {
            if (!IsLocked)
                return;

            Player.velocity.X = 0f;
            Player.position.X = ArenaLayout.PlayerSpotWorldX(Stage.PlayerPosition) - (Player.width / 2f);
            FaceStageDirection();
        }

        /// <summary>
        /// Vanilla turns the player toward the cursor when a use starts; auto-swing aims with the angle slider instead
        /// (the cursor is usually over the UI), so it is turned back after the item check.
        /// </summary>
        public override void PostItemCheck()
        {
            if (IsLocked && Stage.AutoSwing)
                FaceStageDirection();
        }

        /// <summary>Auto-swing: the shooting angle's side. Manual: toward the dummy (Center: the right one).</summary>
        private void FaceStageDirection()
        {
            if (Stage.AutoSwing)
                Player.direction = Stage.AutoSwingDirection.X < 0f ? -1 : 1;
            else if (Player.itemAnimation == 0)
                Player.direction = Stage.PlayerPosition == PlayerModelPosition.Right ? -1 : 1;
        }
    }
}
