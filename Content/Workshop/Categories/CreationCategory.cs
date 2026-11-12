using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace ZensLiveWorkshop.Content.Workshop.Categories
{
    /// <summary>
    /// One node of the creation tree (<see cref="CreationCatalog.Root"/>) = one selection card. Immutable. A node with
    /// <see cref="Children"/> opens the next level of cards; a leaf starts a creation: today a weapon class
    /// (<see cref="WeaponClass"/>), later other kinds (a boss, a biome) as further nullable leaf properties. An
    /// <see cref="Upcoming"/> node is shown but can't be picked ("Coming soon").
    /// </summary>
    public sealed class CreationCategory
    {
        /// <summary>Stable identifier, dotted path from the root, e.g. "Weapons", "Weapons.Melee" (save/load, never shown).</summary>
        public string Key { get; }

        /// <summary>The card's label (English).</summary>
        public string Label { get; }

        public CardArt Art { get; }

        /// <summary>The card's background while it can be picked (upcoming cards are black whatever this says).</summary>
        public Color AccentColor { get; }

        /// <summary>Shown but not available yet: no click, "Coming soon" on hover.</summary>
        public bool Upcoming { get; }

        /// <summary>The next level of cards; empty for a leaf.</summary>
        public IReadOnlyList<CreationCategory> Children { get; }

        /// <summary>The weapon class a leaf starts; null on non-leaves and on upcoming nodes.</summary>
        public SupportedWeaponClass? WeaponClass { get; }

        public bool IsLeaf => Children.Count == 0;

        public CreationCategory(string key, string label, CardArt art, Color accentColor, bool upcoming = false,
            IReadOnlyList<CreationCategory> children = null, SupportedWeaponClass? weaponClass = null)
        {
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Label = label ?? throw new ArgumentNullException(nameof(label));
            Art = art ?? throw new ArgumentNullException(nameof(art));
            AccentColor = accentColor;
            Upcoming = upcoming;
            Children = children ?? Array.Empty<CreationCategory>();
            WeaponClass = upcoming ? null : weaponClass;

            if (!IsLeaf && weaponClass != null)
                throw new ArgumentException($"{key}: only a leaf can set a weapon class.", nameof(weaponClass));
        }
    }
}
