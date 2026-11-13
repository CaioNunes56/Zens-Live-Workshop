using System;

namespace ZensLiveWorkshop.Content.ActionBlocks
{
    /// <summary>
    /// What a block does, for the block picker: one expandable section per group (UI/BlockPicker/BlockGroupPicker).
    /// Every block declares its group (<see cref="ActionBlock.Group"/>). The picker shows the groups in this order.
    /// Not to be confused with the block categories (<see cref="BlockUseType"/>: instant / timed / impact), which say
    /// WHEN a block runs.
    /// <para>
    /// The members are numbered 0, 1, 2... on purpose: <c>Enum.GetValues</c> sorts by the unsigned value (see WeaponRarity).
    /// </para>
    /// </summary>
    public enum BlockGroup
    {
        /// <summary>Changes how or where the projectile moves (Speed, Freeze, Recall, Teleport, Gravity, Orbit).</summary>
        Motion,
        /// <summary>Reacts to hitting something (Bounce).</summary>
        Collision,
        /// <summary>Changes what the projectile looks like (Transform).</summary>
        Appearance,
        /// <summary>Plays something (Sound).</summary>
        Audio,
        /// <summary>Affects enemies or the player when the projectile hits (Debuff, Lifesteal, Push: Plans/NewBlocks.md steps 5-6).</summary>
        Combat,
        /// <summary>Adds particles or shakes the screen (Particles, Screen shake: Plans/NewBlocks.md step 3).</summary>
        Effects,
    }

    /// <summary>The user-facing texts of each <see cref="BlockGroup"/>.</summary>
    public static class BlockGroupInfo
    {
        /// <summary>The group's name on its header in the block picker.</summary>
        public static string Label(BlockGroup group)
        {
            switch (group)
            {
                case BlockGroup.Motion: return "Motion";
                case BlockGroup.Collision: return "Collision";
                case BlockGroup.Appearance: return "Appearance";
                case BlockGroup.Audio: return "Audio";
                case BlockGroup.Combat: return "Combat";
                case BlockGroup.Effects: return "Effects";
                default: throw new ArgumentOutOfRangeException(nameof(group), group, null);
            }
        }

        /// <summary>One line saying what the group's blocks do (the header's hover text).</summary>
        public static string Description(BlockGroup group)
        {
            switch (group)
            {
                case BlockGroup.Motion: return "Blocks that change how or where the projectile moves";
                case BlockGroup.Collision: return "Blocks that react when the projectile hits something";
                case BlockGroup.Appearance: return "Blocks that change what the projectile looks like";
                case BlockGroup.Audio: return "Blocks that play a sound";
                case BlockGroup.Combat: return "Blocks that affect enemies or the player when the projectile hits";
                case BlockGroup.Effects: return "Blocks that add particles or shake the screen";
                default: throw new ArgumentOutOfRangeException(nameof(group), group, null);
            }
        }
    }
}
