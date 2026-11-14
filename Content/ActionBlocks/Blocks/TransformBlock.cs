using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Globalization;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.UI.SpriteCutter;
using ZensLiveWorkshop.Content.UI.SpritePicker;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// At <see cref="ActionBlock.StartTime"/> the projectile switches to another sprite (image, animation frames,
    /// hitbox, rigid-body shape and facing) and keeps it. Instant: with several transforms, the one that fired last
    /// wins. The sprite is chosen with the same sprite list and sprite cutter as the projectile's own sprite, and its facing,
    /// center of mass and hitbox with the same editor as the motion panel's (UI/ControlPanels/SpriteBodyEditor, in a
    /// SpriteBodyPopup, through <see cref="TransformSpriteBody"/>); the previewer, the interpreter and the generated code
    /// all use the sprite's own facing, center of mass and hitbox once it has switched.
    /// ExecuteBehavior (previewer) and ToString (generated code) use the same sprite; the code generator gives it
    /// an index among the exported sprites (<see cref="ExportSpriteIndex"/>) and exports its texture.
    /// </summary>
    internal class TransformBlock : InstantActionBlock
    {
        /// <summary><see cref="ExportSpriteIndex"/> when the block exports nothing (no readable sprite chosen).</summary>
        public const int NoExportSprite = -1;

        private const float DefaultStartTime = 3f;
        private const float InfoTextScale = ParameterEditor.NoteTextScale;
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 32f;
        private const float ButtonTextScale = 0.85f;
        /// <summary>Padding of the picker popup's panel. The picker inside must still fit the sprite cutter.</summary>
        private const float PickerPadding = 12f;
        private const float PickerWidth = SpriteCutterWindow.WindowWidth + (2f * PickerPadding);
        private const float PickerHeight = SpriteCutterWindow.WindowHeight + (2f * PickerPadding);
        private const string ChooseSpriteText = "Choose sprite...";
        private const string EditBodyText = "Facing and hitbox...";
        private const string EditBodyTitleFormat = "Facing, center of mass and hitbox of {0}";
        private const float ButtonGap = 10f;
        private const string PickerTitle = "Sprite to transform into";
        private const string NoSpriteText = "No sprite chosen yet";
        private const string NoHostText = "Open this block from the workshop to choose a sprite";

        /// <summary>The sprite to switch to; null until the user chooses one (the block then does nothing). Chosen in a popup, so no standard control.</summary>
        private static readonly CustomParameter<ProjectileSprite> SpriteParameter = new("Sprite", "Sprite", defaultValue: null);

        /// <summary>Direction the new sprite's art points (radians, 0 = right, Y down), like WorkshopValues.SpriteFacing.</summary>
        private static readonly FloatParameter FacingParameter =
            new("Facing", "Art points", WorkshopValues.DefaultSpriteFacing, min: -MathHelper.TwoPi, max: MathHelper.TwoPi);

        private static readonly Parameter[] Declared = { SpriteParameter, FacingParameter };

        public override string InfoTag => "Switches the projectile to another sprite";

        public override string BlockName => "Transform Block";

        public override BlockGroup Group => BlockGroup.Appearance;

        /// <summary>The chosen sprite, always pointing in <see cref="Facing"/> (also when Facing was set by key).</summary>
        public ProjectileSprite Sprite
        {
            get
            {
                ProjectileSprite sprite = Settings.Get(SpriteParameter);
                return sprite == null || sprite.Facing == Facing ? sprite : sprite.WithFacing(Facing);
            }
            set => Settings.Set(SpriteParameter, value);
        }

        public float Facing
        {
            get => Settings.Get(FacingParameter);
            set => Settings.Set(FacingParameter, value);
        }

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        /// <summary>Index of <see cref="Sprite"/> among the exported sprites, set by the code generator before
        /// <see cref="ToString"/>; <see cref="NoExportSprite"/> when there is nothing to export.</summary>
        public int ExportSpriteIndex { get; set; } = NoExportSprite;

        /// <summary>
        /// An automation lane drives the facing in the file being generated: the switch then writes the facing at that age
        /// into this projectile's own SpriteFacings (an instance array then, ProjectileMotionCodeGenerator), like the
        /// previewer's sprite snapshot at the switch (<see cref="Sprite"/> read inside the runner's clock).
        /// </summary>
        public bool FacingAutomatedInCode => IsAutomatedInCode(FacingParameter);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            projectile.SwitchSprite(Sprite);
        }

        /// <summary>Without a popup host the sprite can't be chosen; only the current choice is shown.</summary>
        public override void BuildConfigSection(StackPanel section)
        {
            section.InsertChild(WrappedText(SpriteDescription));
            section.InsertChild(WrappedText(NoHostText));
        }

        public override void BuildConfigSection(StackPanel section, IPopupHost popupHost)
        {
            if (popupHost == null)
            {
                BuildConfigSection(section);
                return;
            }

            UIText spriteText = WrappedText(SpriteDescription);
            section.InsertChild(spriteText);
            section.InsertSpace(ParameterEditor.ControlGap);

            Row buttons = new Row(ButtonGap);
            LabeledButton chooseButton = new LabeledButton(ChooseSpriteText, ButtonWidth, ButtonHeight, ButtonTextScale);
            chooseButton.OnLeftClick += (evt, element) => OpenSpritePicker(popupHost, spriteText);
            buttons.InsertChild(chooseButton);

            // The motion panel's sprite editor, on this block's sprite. Without a sprite yet, choosing one comes first.
            LabeledButton bodyButton = new LabeledButton(EditBodyText, ButtonWidth, ButtonHeight, ButtonTextScale);
            bodyButton.OnLeftClick += (evt, element) =>
            {
                if (Sprite == null)
                    OpenSpritePicker(popupHost, spriteText);
                else
                    OpenBodyEditor(popupHost);
            };
            buttons.InsertChild(bodyButton);
            section.InsertChild(buttons);
        }

        /// <summary>The sprite's facing, center of mass and hitbox in a <see cref="SpriteBodyPopup"/> over the config menu.</summary>
        private void OpenBodyEditor(IPopupHost popupHost)
        {
            SpriteBodyPopup popup = new SpriteBodyPopup(string.Format(EditBodyTitleFormat, Sprite.FileName), new TransformSpriteBody(this));
            popup.Closed += () => popupHost.ClosePopup(popup);
            popupHost.ShowPopup(popup);
        }

        /// <summary>A note line that wraps inside its width (a plain UIText runs past the menu's edge).</summary>
        private static UIText WrappedText(string text)
        {
            UIText wrapped = new UIText(text, InfoTextScale).WithWidth(Dim.Fill());
            wrapped.IsWrapped = true;
            return wrapped;
        }

        /// <summary>
        /// Generated code: switch to the block's sprite (the generated SetSprite method). Without an exported sprite
        /// only a comment is written, as the previewer does nothing either.
        /// </summary>
        protected override string ActionStatements()
        {
            if (ExportSpriteIndex == NoExportSprite)
                return $"\t\t\t// {BlockName}: no sprite chosen, nothing happens.\n";

            string index = ExportSpriteIndex.ToString(CultureInfo.InvariantCulture);
            string facing = FacingAutomatedInCode
                ? $"\t\t\t{ProjectileMotionCodeGenerator.SpriteFacingsField}[{index}] = {Code(FacingParameter)}; // the automated facing at this age\n"
                : string.Empty;
            return $"{facing}\t\t\t{ProjectileMotionCodeGenerator.SetSpriteMethod}({index}); // {Sprite.FileName}\n";
        }

        private string SpriteDescription
        {
            get
            {
                if (Sprite == null)
                    return NoSpriteText;

                int frames = Sprite.Cut?.FrameCount ?? 1;
                return $"Sprite: {Sprite.FileName} ({frames} frame(s))";
            }
        }

        /// <summary>
        /// The same sprite list and cutter as the projectile's own sprite (SpritePickerWindow), in a popup over the
        /// workshop. Confirming the cut stores the sprite on this block (the config menu's draft).
        /// </summary>
        private void OpenSpritePicker(IPopupHost popupHost, UIText spriteText)
        {
            UIPanel popup = UIFactory.Create<UIPanel>(Dim.Px(PickerWidth), Dim.Px(PickerHeight)).WithPadding(PickerPadding);
            SpritePickerWindow picker = new SpritePickerWindow(WorkshopValues.SelectedWeaponClass, PickerTitle, showCancelButton: true, currentPath: Sprite?.TexturePath)
                .WithSize(Dim.Fill(), Dim.Fill());

            picker.SpriteChosen += (path, cut) =>
            {
                // A new image starts from the middle and the automatic hitbox (frame pixels belong to the old image);
                // the facing is kept.
                Sprite = new ProjectileSprite(path, cut, Facing, ProjectileSprite.FrameCenter);
                spriteText.SetText(SpriteDescription);
                popupHost.ClosePopup(popup);
            };
            picker.Cancelled += () => popupHost.ClosePopup(popup);

            popup.Append(picker);
            popupHost.ShowPopup(popup);
        }

        /// <summary>
        /// This block's sprite as the sprite editor's target. <see cref="ProjectileSprite"/> is immutable, so each edit
        /// stores a new one; the facing also goes to its own parameter (<see cref="Facing"/>, which the sprite always
        /// follows). Edits the block it is given: in the config menu that is the draft, so Cancel still discards them.
        /// </summary>
        private sealed class TransformSpriteBody : ISpriteBodyTarget
        {
            private readonly TransformBlock _block;

            public TransformSpriteBody(TransformBlock block)
            {
                _block = block;
            }

            public string TexturePath => _block.Sprite?.TexturePath;

            public SpriteSheetCut Cut => _block.Sprite?.Cut;

            public float Facing
            {
                get => _block.Facing;
                set
                {
                    _block.Facing = value;
                    _block.Sprite = _block.Sprite?.WithFacing(value);
                }
            }

            public Vector2 CenterOfMass
            {
                get => _block.Sprite?.CenterOfMass ?? ProjectileSprite.FrameCenter;
                set => _block.Sprite = _block.Sprite?.WithCenterOfMass(value);
            }

            public ProjectileHitbox? CustomHitbox
            {
                get => _block.Sprite?.Hitbox;
                set => _block.Sprite = _block.Sprite?.WithHitbox(value);
            }
        }
    }
}
