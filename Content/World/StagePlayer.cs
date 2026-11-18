using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ZensLiveWorkshop.Content.Items;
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
    /// manual mode (default) leaves vanilla's click alone, so a click on the stage swings toward the cursor (clicks on the UI
    /// set mouseInterface, which vanilla's item check respects).</item>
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


        private const string RestoreWeaponContext = "ZensLiveWorkshop_StageSetAside";
        private const string SetAsideItemKey = "setAsideItem";

        /// <summary>
        /// The item the workshop weapon replaced in the selected slot when the inventory had no room for it (it was
        /// dropped before, and a full inventory can't pick it up). Saved with the player (<see cref="SaveData"/>), since
        /// the game can save while in the arena, and put back on the first tick outside it (<see cref="RestoreSetAsideItem"/>).
        /// </summary>
        private Item _setAsideItem;

        /// <summary>The lock applies to the local player in the arena; remote players are their own client's business.</summary>
        private bool IsLocked => Player.whoAmI == Main.myPlayer && WorkshopArena.IsPlayerInside;

        private static StageDefinition Stage => WorkshopProject.Current.Stage;

        public override void PreUpdate()
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            if (!IsLocked)
            {
                RestoreSetAsideItem();
                return;
            }

            HoldWorkshopWeapon();
        }

        /// <summary>
        /// Swaps the workshop weapon into the selected hotbar slot (only positions change). If the player has none, one
        /// is put straight into an empty main slot (swapped in on the next tick) or, with a full inventory, into the
        /// selected slot, setting its item aside. Never dropped on the ground.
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

            Item weapon = new Item();
            weapon.SetDefaults(ModContent.ItemType<RuntimeItem>());

            int emptySlot = FindEmptyMainSlot();
            if (emptySlot >= 0)
            {
                Player.inventory[emptySlot] = weapon;
                return;
            }

            // Full inventory: only one item is ever set aside (the weapon then stays in this slot until the player leaves).
            if (_setAsideItem != null)
                return;

            _setAsideItem = Player.inventory[Player.selectedItem];
            Player.inventory[Player.selectedItem] = weapon;
        }

        /// <summary>
        /// Outside the arena: the set-aside item takes the workshop weapon's place (the weapon was only there for the
        /// visit), else an empty slot, else it is dropped at the player's feet (a normal world, so it can be picked up).
        /// </summary>
        private void RestoreSetAsideItem()
        {
            if (_setAsideItem == null)
                return;

            Item item = _setAsideItem;
            _setAsideItem = null;

            for (int i = 0; i < MainInventorySlots; i++)
            {
                if (Player.inventory[i].ModItem is RuntimeItem)
                {
                    Player.inventory[i] = item;
                    return;
                }
            }

            int emptySlot = FindEmptyMainSlot();
            if (emptySlot >= 0)
                Player.inventory[emptySlot] = item;
            else
                Player.QuickSpawnClonedItem(Player.GetSource_Misc(RestoreWeaponContext), item, item.stack);
        }

        private int FindEmptyMainSlot()
        {
            for (int i = 0; i < MainInventorySlots; i++)
            {
                if (Player.inventory[i].IsAir)
                    return i;
            }

            return -1;
        }

        public override void SaveData(TagCompound tag)
        {
            if (_setAsideItem != null && !_setAsideItem.IsAir)
                tag[SetAsideItemKey] = ItemIO.Save(_setAsideItem);
        }

        public override void LoadData(TagCompound tag)
        {
            _setAsideItem = tag.ContainsKey(SetAsideItemKey) ? ItemIO.Load(tag.GetCompound(SetAsideItemKey)) : null;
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
                // Vanilla sets delayUseItem while the mouse is over a UI (ours too, IsVisible = true) and, right after
                // SetControls, cancels controlUseItem until it reads false once: held down every tick, it never would,
                // so auto-swing stopped for good after a click on the UI (the Auto-swing box itself). Not a click here.
                Player.delayUseItem = false;
            }
            // Manual: vanilla's own click is kept.

            // An inventory left open on the way in would stay open (its toggle is blocked above): close it.
            Main.playerInventory = false;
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
