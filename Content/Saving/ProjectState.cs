using Microsoft.Xna.Framework;
using System;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// Everything a project is, as objects (Plans/ProjectSaveLoad.md): what <see cref="ProjectWriter"/> writes and
    /// <see cref="ProjectReader"/> builds. <see cref="Capture"/> takes it from <see cref="WorkshopValues"/>, <see cref="Apply"/>
    /// puts a loaded one back in one go; when the project document replaces the statics (ARCHITECTURE_REVIEW decision 5)
    /// only these two change. Not saved here: the debug toggles (Show hitboxes, Show damage area, Dummies can be pushed),
    /// which are the user's, not the weapon's (decision 6).
    /// </summary>
    public sealed class ProjectState
    {
        /// <summary>The project's own id (a Guid, "N" format): a copy gets a new one.</summary>
        public string ProjectId { get; set; }

        public SupportedWeaponClass WeaponClass { get; set; } = SupportedWeaponClass.Melee;

        /// <summary>Where Export writes (WorkshopValues.OutputPath); null until chosen.</summary>
        public string ExportFolder { get; set; }

        public WeaponStateSettings Weapon { get; set; } = new();

        public ProjectileStatsSettings Stats { get; set; } = new();

        public MotionSettings Motion { get; set; } = new();

        public BehaviorGraph Graph { get; set; } = new();

        // ---------------------------------------------------------------- the projectile's own sprite and physics

        public string SpritePath { get; set; }

        /// <summary>Null = one frame covering the whole image.</summary>
        public SpriteSheetCut SpriteCut { get; set; }

        public int FrameTicks { get; set; } = WorkshopValues.DefaultProjectileFrameTicks;

        public ProjectilePhysicsMode Physics { get; set; } = ProjectilePhysicsMode.Simple;

        public Vector2 CenterOfMass { get; set; } = ProjectileSprite.FrameCenter;

        public float SpriteFacing { get; set; } = WorkshopValues.DefaultSpriteFacing;

        public ProjectileHitbox? Hitbox { get; set; }

        // ---------------------------------------------------------------- the arena stage (decision 6: saved)

        public PlayerModelPosition PlayerPosition { get; set; } = PlayerModelPosition.Left;

        /// <summary>WorkshopValues.PreviewerShootingAngle (Y up).</summary>
        public Vector2 Aim { get; set; } = WorkshopValues.DefaultShootingAngle;

        public bool AutoSwing { get; set; }

        /// <summary>The project's name: the weapon's Name (decision 5a).</summary>
        public string Name => Weapon.Name;

        /// <summary>A new project with every default (decision 5b: picking a sprite starts one) and a new id.</summary>
        public static ProjectState Fresh(SupportedWeaponClass weaponClass) => new ProjectState
        {
            ProjectId = NewId(),
            WeaponClass = weaponClass,
        };

        public static string NewId() => Guid.NewGuid().ToString("N");

        /// <summary>The workshop's current state (live objects, not copies: the writer only reads them).</summary>
        internal static ProjectState Capture(string projectId) => new ProjectState
        {
            ProjectId = projectId,
            WeaponClass = WorkshopValues.SelectedWeaponClass,
            ExportFolder = WorkshopValues.OutputPath,
            Weapon = WorkshopValues.CurrentWeapon,
            Stats = WorkshopValues.ProjectileSettings,
            Motion = WorkshopValues.Motion,
            Graph = WorkshopValues.Behavior,
            SpritePath = WorkshopValues.RuntimeProjectileTexturePath,
            SpriteCut = WorkshopValues.ProjectileSpriteCut,
            FrameTicks = WorkshopValues.ProjectileFrameTicks,
            Physics = WorkshopValues.PhysicsMode,
            CenterOfMass = WorkshopValues.CenterOfMass,
            SpriteFacing = WorkshopValues.SpriteFacing,
            Hitbox = WorkshopValues.CustomHitbox,
            PlayerPosition = WorkshopValues.PlayerModelPosition,
            Aim = WorkshopValues.PreviewerShootingAngle,
            AutoSwing = WorkshopValues.StageAutoSwing,
        };

        /// <summary>
        /// Makes this the workshop's state: every object assigned at once (the windows built on the old ones are
        /// rebuilt by their hosts, ProjectSession.Revision). The class last, since its setter sets the weapon's damage class.
        /// </summary>
        internal void Apply()
        {
            WorkshopValues.OutputPath = ExportFolder;
            WorkshopValues.CurrentWeapon = Weapon;
            WorkshopValues.ProjectileSettings = Stats;
            WorkshopValues.Motion = Motion;
            WorkshopValues.Behavior = Graph;
            WorkshopValues.RuntimeProjectileTexturePath = SpritePath;
            WorkshopValues.ProjectileSpriteCut = SpriteCut;
            WorkshopValues.ProjectileFrameTicks = FrameTicks;
            WorkshopValues.PhysicsMode = Physics;
            WorkshopValues.CenterOfMass = CenterOfMass;
            WorkshopValues.SpriteFacing = SpriteFacing;
            WorkshopValues.CustomHitbox = Hitbox;
            WorkshopValues.PlayerModelPosition = PlayerPosition;
            WorkshopValues.PreviewerShootingAngle = Aim;
            WorkshopValues.StageAutoSwing = AutoSwing;
            WorkshopValues.SelectedWeaponClass = WeaponClass;
        }
    }
}
