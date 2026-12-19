using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.SpriteCutter
{
    /// <summary>
    /// Lets the user cut the chosen sprite into a columns x rows grid of animation frames before it is used.
    /// Shown as a modal popup. Raises <see cref="Confirmed"/> with the cut, or <see cref="Cancelled"/>.
    /// The texture is owned by the caller.
    /// </summary>
    internal class SpriteCutterWindow : UIElement, ICancellable
    {
        public const float WindowWidth = 560f;
        public const float WindowHeight = 560f;
        private const float TitleTextScale = 0.6f;
        private const float InfoTextScale = 0.85f;
        private const float SectionGap = 10f;
        private const float ViewGap = 10f;
        private const float FramePreviewSize = 120f;
        private const float StepperRowGap = 20f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const float ButtonRowGap = 10f;
        /// <summary>Upper limit for columns/rows (also limited by the sheet's size in pixels).</summary>
        private const int MaxCells = 32;

        private static readonly Color WarningColor = Color.Orange;

        private readonly Texture2D _texture;
        private readonly SpriteSheetView _sheetView;
        private readonly FramePreview _framePreview;
        private readonly IntStepper _columnsStepper;
        private readonly IntStepper _rowsStepper;
        private readonly UIText _infoText;
        private readonly UIText _warningText;
        private SpriteSheetCut _cut;

        public event Action<SpriteSheetCut> Confirmed;

        public event Action Cancelled;

        /// <summary>Same as the Cancel button (Escape in the arena, <see cref="ICancellable"/>).</summary>
        public void Cancel() => Cancelled?.Invoke();

        public SpriteCutterWindow(Texture2D texture, string fileName, SpriteSheetCut initialCut)
        {
            _texture = texture;
            _cut = initialCut;

            this.WithSize(Dim.Px(WindowWidth), Dim.Px(WindowHeight));

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());
            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            layout.InsertChild(new UIText("Cut sprite sheet", TitleTextScale, large: true));
            layout.InsertChild(new UIText($"{fileName} ({texture.Width} x {texture.Height} px)", InfoTextScale));
            layout.InsertSpace(SectionGap, true);

            // Sheet with grid (fills the width) + animated frame preview on the right.
            Row views = new Row(ViewGap);
            views.AutoHeight = false;
            _sheetView = new SpriteSheetView(texture).WithHeight(Dim.Fill());
            _framePreview = new FramePreview(texture).WithSize(Dim.Px(FramePreviewSize), Dim.Px(FramePreviewSize));
            views.InsertFillingChild(_sheetView);
            views.InsertChild(_framePreview);
            layout.InsertFillingChild(views);

            layout.InsertSpace(SectionGap, true);

            Row steppers = new Row(StepperRowGap, RowArrangement.SpreadEvenly);
            _columnsStepper = new IntStepper("Columns", _cut.Columns, SpriteSheetCut.MinCells, Math.Min(MaxCells, texture.Width));
            _rowsStepper = new IntStepper("Rows", _cut.Rows, SpriteSheetCut.MinCells, Math.Min(MaxCells, texture.Height));
            _columnsStepper.ValueChanged += _ => UpdateCut();
            _rowsStepper.ValueChanged += _ => UpdateCut();
            steppers.InsertChild(_columnsStepper);
            steppers.InsertChild(_rowsStepper);
            layout.InsertChild(steppers);

            _infoText = new UIText(string.Empty, InfoTextScale);
            _warningText = new UIText(string.Empty, InfoTextScale);
            _warningText.TextColor = WarningColor;
            layout.InsertChild(_infoText);
            layout.InsertChild(_warningText);

            layout.InsertSpace(SectionGap);
            layout.InsertChild(BuildButtonRow());

            background.Append(layout);
            Append(background);

            ApplyCut();
        }

        private void UpdateCut()
        {
            _cut = SpriteSheetCut.Create(_texture.Width, _texture.Height, _columnsStepper.Value, _rowsStepper.Value);
            ApplyCut();
        }

        private void ApplyCut()
        {
            _sheetView.Cut = _cut;
            _framePreview.Cut = _cut;

            _infoText.SetText($"{_cut.FrameCount} frame(s) of {_cut.FrameWidth} x {_cut.FrameHeight} px");

            if (_cut.DividesEvenly)
            {
                _warningText.SetText(string.Empty);
            }
            else
            {
                int unusedRight = _cut.SheetWidth - (_cut.Columns * _cut.FrameWidth);
                int unusedBottom = _cut.SheetHeight - (_cut.Rows * _cut.FrameHeight);
                _warningText.SetText($"Doesn't divide evenly: {unusedRight} px on the right and {unusedBottom} px at the bottom are not used.");
            }
        }

        private Row BuildButtonRow()
        {
            Row buttons = new Row(ButtonRowGap, RowArrangement.SpreadEvenly);

            LabeledButton cancel = new LabeledButton("Cancel", ButtonWidth, ButtonHeight, ButtonTextScale);
            cancel.OnLeftClick += (evt, element) => Cancelled?.Invoke();

            LabeledButton confirm = new LabeledButton("Confirm", ButtonWidth, ButtonHeight, ButtonTextScale);
            confirm.OnLeftClick += (evt, element) => Confirmed?.Invoke(_cut);

            buttons.InsertChild(cancel);
            buttons.InsertChild(confirm);
            return buttons;
        }
    }
}
