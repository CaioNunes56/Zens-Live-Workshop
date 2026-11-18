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
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// CLass responsible for holding all the runtime values of the live previewer. Any slider changes will affect thh values here. This is the main source for the WeaponCompiler class which will use the values to generate the class with the appropriate behavior
    /// </summary>
    internal static class WorkshopValues
    {
        // Before PreviewerShootingAngle: static fields are initialized in text order.
        /// <summary>The aim a new project starts with (<see cref="PreviewerShootingAngle"/>, Y up).</summary>
        public static readonly Vector2 DefaultShootingAngle = new(7, 3);

        /// <summary>
        /// The previewer's aim, as the user set it: Y up (counter-clockwise angle slider). The previewer converts it
        /// with <see cref="UserDirection.ToScreen"/> when it launches a projectile into the Y-down simulation.
        /// Saved with the project (the stage setup).
        /// </summary>
        public static Vector2 PreviewerShootingAngle = DefaultShootingAngle;
        public static PlayerModelPosition PlayerModelPosition = PlayerModelPosition.Left;
        /// <summary>
        /// Arena stage (stage mode decision 1): true = the player swings the workshop weapon on their own, aiming with
        /// <see cref="PreviewerShootingAngle"/>; false = only a click on the stage swings, toward the cursor. Off by
        /// default (the user, 2026-11-11: tweaking the UI shouldn't come with a sword swinging nonstop).
        /// </summary>
        public static bool StageAutoSwing = false;
        /// <summary>
        /// Debug view ("Show hitboxes" in the previewer controls): outline every projectile's collision box while it flies,
        /// in the menu previewer and in the arena. Off by default.
        /// </summary>
        public static bool ShowHitboxes = false;
        /// <summary>
        /// Debug view ("Show damage area" in the previewer controls): draw every projectile's splash area (its splash
        /// radius) while it flies, in the menu previewer and in the arena. Off by default.
        /// </summary>
        public static bool ShowDamageArea = false;
        /// <summary>
        /// "Dummies can be pushed" (the previewer controls, arena only): the stage dummies get gravity, tile collision and
        /// full knockback, so a Push Block (or knockback) moves them; they go back to their spot after standing still for
        /// ArenaLayout.DummyReturnTicks. Off by default: they stand still.
        /// </summary>
        public static bool DummiesPushable = false;
        /// <summary>
        /// The weapon's use time and use animation in ticks (the Stats panel's "Use time", <see cref="WeaponStateSettings.UseTime"/>):
        /// the menu previewer's swing length, the in-world weapon's use time and the generated item's (read through
        /// ItemDefinition.UseTicks in a world).
        /// </summary>
        public static int SwingInterval
        {
            get => CurrentWeapon.UseTime;
            set => CurrentWeapon.UseTime = value;
        }
        /// <summary>The Motion panel's flight values as parameters (automatable, Plans/AutomationTracks.md); the properties below delegate to it.</summary>
        public static MotionSettings Motion = new();

        /// <summary>Added to velocity.Y per tick while gravity is on (<see cref="MotionSettings.Gravity"/>).</summary>
        public static float Gravity
        {
            get => Motion.Gravity;
            set => Motion.Gravity = value;
        }

        /// <summary>The launch speed, px/tick (<see cref="MotionSettings.Speed"/>).</summary>
        public static float SpeedMultiplier
        {
            get => Motion.Speed;
            set => Motion.Speed = value;
        }

        /// <summary><see cref="MotionSettings.AirDrag"/>.</summary>
        public static float AirDrag
        {
            get => Motion.AirDrag;
            set => Motion.AirDrag = value;
        }

        /// <summary>The projectile's non-motion settings (the Stats panel's Projectile group).</summary>
        public static ProjectileStatsSettings ProjectileSettings = new();

        /// <summary>How long the projectile lives, in seconds (<see cref="ProjectileStatsSettings.Lifetime"/>).</summary>
        public static float Lifetime
        {
            get => ProjectileSettings.Lifetime;
            set => ProjectileSettings.Lifetime = value;
        }
        /// <summary>The projectile's behaviour: events linked to actions. Single source of truth for the timeline, the
        /// impact strip, the previewer and the code generator.</summary>
        public static BehaviorGraph Behavior = new BehaviorGraph();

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
        /// <summary>Default <see cref="SpriteFacing"/>: the sprite points up, like vanilla arrows.</summary>
        public const float DefaultSpriteFacing = -MathHelper.PiOver2;

        public static ProjectilePhysicsMode PhysicsMode = ProjectilePhysicsMode.Simple;

        /// <summary>
        /// Center of mass in the sprite frame, as a fraction of the frame size (0..1, Y down), so it survives a re-cut.
        /// It's the point the projectile rotates around and is drawn from, in both physics modes.
        /// </summary>
        public static Vector2 CenterOfMass = new Vector2(0.5f, 0.5f);

        /// <summary>Direction the art points in the frame (radians, 0 = right, Y down). The projectile flies with this side first.</summary>
        public static float SpriteFacing = DefaultSpriteFacing;

        /// <summary>
        /// The user's collision box for the own sprite, in frame pixels and centred on <see cref="CenterOfMass"/>
        /// (motion panel, Hitbox mode). Null = automatic: a square with the frame's smaller side
        /// (<see cref="ProjectileHitbox.Automatic"/>). Cleared when another sprite is chosen (WorkshopUIState).
        /// </summary>
        public static ProjectileHitbox? CustomHitbox;

        /// <summary>Rigid body: mass per opaque pixel. Heavier projectiles lose less speed to drag (<see cref="MotionSettings.Weight"/>).</summary>
        public static float BodyWeight
        {
            get => Motion.Weight;
            set => Motion.Weight = value;
        }

        /// <summary>Rigid body: 0..1, how quickly wobbling and spinning die down (<see cref="MotionSettings.Stability"/>).</summary>
        public static float BodyStability
        {
            get => Motion.Stability;
            set => Motion.Stability = value;
        }

        /// <summary>Rigid body: spin at launch, in radians per tick (negative = counter-clockwise; <see cref="MotionSettings.LaunchSpin"/>).</summary>
        public static float LaunchSpin
        {
            get => Motion.LaunchSpin;
            set => Motion.LaunchSpin = value;
        }

        public static WeaponStateSettings CurrentWeapon = new();

        private static SupportedWeaponClass _selectedWeaponClass = SupportedWeaponClass.Melee;

        /// <summary>
        /// The weapon class chosen with the selection cards (CreationSelectionWindow, a leaf card such as Weapons > Melee):
        /// its input folder is the list of sprites to choose from, and it
        /// sets the weapon's damage class (<see cref="WeaponStateSettings.Class"/>), so the in-world weapon and the generated item
        /// deal that class's damage.
        /// </summary>
        public static SupportedWeaponClass SelectedWeaponClass
        {
            get => _selectedWeaponClass;
            set
            {
                _selectedWeaponClass = value;
                CurrentWeapon.Class = value.ToWeaponClass();
            }
        }
        public static string OutputPath;

        /// <summary>The sprite's file name without extension, as the user named it (not always a valid class name: the
        /// generated class uses CodeGeneration.WeaponCompiler.ProjectileClassName).</summary>
        public static string RuntimeProjectileName => Path.GetFileNameWithoutExtension(RuntimeProjectileTexturePath);

        //public static string TempLog2
        //{
        //    get;
        //    set;
        //}

        //public static void ResetValues()
        //{
        //    Gravity = 0.1f;
        //    SpeedMultiplier = 1f;
        //    AirDrag = 0.99f;
        //    Lifetime = ProjectileStatsSettings.DefaultLifetimeSeconds;
        //    Behavior.Clear();
        //}
    }
}
