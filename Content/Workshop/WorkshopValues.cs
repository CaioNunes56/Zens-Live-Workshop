using Ionic.Zip;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Items;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// CLass responsible for holding all the runtime values of the live previewer. Any slider changes will affect thh values here. This is the main source for the WeaponCompiler class which will use the values to generate the class with the appropriate behavior
    /// </summary>
    internal static class WorkshopValues
    {
        public static Vector2 PreviewerShootingAngle = new(7, 3);
        public static PlayerModelPosition PlayerModelPosition = PlayerModelPosition.Left;
        public static int SwingInterval = 20;
        public static float Gravity;
        public static float SpeedMultiplier;
        public static float AirDrag;
        public static float Lifetime = 10;
        public static List<ActionBlock> SelectedActionBlocks = new List<ActionBlock>();
        public static Item RuntimeItem = new();
        public static string RuntimeProjectileTexturePath;

        /// <summary>Default number of ticks (1/60 s) each projectile animation frame is shown. Terraria projectiles commonly use about 5.</summary>
        public const int DefaultProjectileFrameTicks = 5;

        /// <summary>
        /// How the projectile sprite (RuntimeProjectileTexturePath) is cut into animation frames, set by the sprite cutter.
        /// Null means a single frame covering the whole texture (the behaviour before sprite cutting).
        /// </summary>
        public static SpriteSheetCut ProjectileSpriteCut;

        /// <summary>Ticks each animation frame is shown, in the previewer and the generated code alike.</summary>
        public static int ProjectileFrameTicks = DefaultProjectileFrameTicks;
        public static WeaponState CurrentWeapon = new();
        public static string OutputPath;

        public static string RuntimeProjectileName => Path.GetFileNameWithoutExtension(RuntimeProjectileTexturePath);

        public static string TempLog2
        {
            get;
            set;
        }

        public static void ResetValues()
        {
            Gravity = 0.1f;
            SpeedMultiplier = 1f;
            AirDrag = 0.99f;
            Lifetime = 300f;
            SelectedActionBlocks.Clear();
        }
    }
}
