using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Workshop.Definitions
{
    /// <summary>
    /// How the arena's stage is set up (stage mode, Plans/StageMode.md), read through <see cref="WorkshopProject"/>:
    /// where the player stands (decision 3: Left / Right = player on that side and one dummy on the other, Center =
    /// player in the middle and a dummy on each side). The same setting the menu previewer uses to place its player
    /// (<see cref="WorkshopValues.PlayerModelPosition"/>, set by the previewer's position buttons), and how the player
    /// swings there (decision 1). A live view.
    /// </summary>
    public sealed class StageDefinition
    {
        /// <summary>Where the player stands on the stage; the dummies take the other spots.</summary>
        public PlayerModelPosition PlayerPosition => WorkshopValues.PlayerModelPosition;

        /// <summary>
        /// Decision 1: true = the player swings the workshop weapon continuously, at its use time, aiming with
        /// <see cref="AutoSwingDirection"/>; false (default) = only a click on the stage (not on the UI) swings, toward the cursor.
        /// </summary>
        public bool AutoSwing => WorkshopValues.StageAutoSwing;

        /// <summary>
        /// Where auto-swing shoots: the previewer's shooting angle (the same slider), as a unit vector in Terraria's
        /// Y-down world (<see cref="UserDirection.ToScreen"/>).
        /// </summary>
        public Vector2 AutoSwingDirection => Vector2.Normalize(UserDirection.ToScreen(WorkshopValues.PreviewerShootingAngle));

        /// <summary>Debug view: outline the collision box of the workshop's projectiles in flight (the previewer's same toggle).</summary>
        public bool ShowHitboxes => WorkshopValues.ShowHitboxes;

        /// <summary>Debug view: draw the splash area around the workshop's projectiles in flight (the previewer's same toggle).</summary>
        public bool ShowDamageArea => WorkshopValues.ShowDamageArea;

        /// <summary>Whether the stage dummies can be pushed (gravity, tile collision, knockback; back on their spot after a while).</summary>
        public bool DummiesPushable => WorkshopValues.DummiesPushable;
    }
}
