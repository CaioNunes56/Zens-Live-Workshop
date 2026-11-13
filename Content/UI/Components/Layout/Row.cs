using System;
using System.Collections.Generic;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components.Layout
{
    /// <summary>How a <see cref="Row"/> places its children horizontally.</summary>
    public enum RowArrangement
    {
        /// <summary>Children are placed one after another from the left, separated by <see cref="Row.Padding"/>.
        /// One child may be a filling child that takes the remaining width.</summary>
        Stack,

        /// <summary>Children are spread across the full width with equal gaps before, between and after them
        /// (like CSS "space-evenly"). Padding is ignored and filling children are not supported.</summary>
        SpreadEvenly,
    }

    /// <summary>
    /// Horizontal counterpart of <see cref="StackPanel"/>. Add children with <see cref="InsertChild"/> and, in
    /// <see cref="RowArrangement.Stack"/> mode, one <see cref="InsertFillingChild"/> that takes whatever width is left.
    /// Positions are computed in <see cref="Recalculate"/>, when this element's dimensions are valid.
    /// </summary>
    public class Row : UIElement
    {
        private readonly List<UIElement> _layoutChildren = new List<UIElement>();
        private readonly UIElement _arrangementContainer;
        private UIElement _fillingChild;
        private float _currentHeight = 0f;

        /// <summary>Horizontal gap between children in <see cref="RowArrangement.Stack"/> mode, in pixels.</summary>
        public float Padding { get; set; }

        public RowArrangement Arrangement { get; }

        /// <summary>
        /// When true (default), the row's height grows to the tallest child's pixel height as children are inserted, and
        /// again in <see cref="Recalculate"/> when a child grew during layout (an OptionToggle that wrapped onto a second
        /// line, pattern ui-text-fit.md). It never shrinks. Turn it off when the row's height is set by the caller (e.g. a
        /// full-height row).
        /// </summary>
        public bool AutoHeight { get; set; } = true;

        public Row(float padding, RowArrangement arrangement = RowArrangement.Stack)
        {
            Padding = padding;
            Arrangement = arrangement;

            Width.Set(0, 1f);

            _arrangementContainer = new UIElement();
            _arrangementContainer.Width.Set(0, 1f);
            _arrangementContainer.Height.Set(0, 1f);
            base.Append(_arrangementContainer);
        }

        public void InsertChild(UIElement element)
        {
            if (AutoHeight && element.Height.Pixels > _currentHeight)
            {
                _currentHeight = element.Height.Pixels;
                Height.Set(_currentHeight, 0f);
            }

            _layoutChildren.Add(element);
            _arrangementContainer.Append(element);
        }

        /// <summary>
        /// Adds a child whose width is set to the space left after the other children and the padding.
        /// Only one filling child is allowed, and only in <see cref="RowArrangement.Stack"/> mode.
        /// Only the width is set: give the child a height yourself (e.g. <c>Dim.Fill()</c>), a bare UIElement is 0 px tall.
        /// </summary>
        public void InsertFillingChild(UIElement element)
        {
            if (Arrangement != RowArrangement.Stack)
                throw new InvalidOperationException("InsertFillingChild is only supported by rows in RowArrangement.Stack mode.");
            if (_fillingChild != null)
                throw new InvalidOperationException("A Row can only have one filling child.");

            _fillingChild = element;
            InsertChild(element);
        }

        /// <summary>
        /// Horizontal counterpart of <see cref="StackPanel.InsertSpace"/>: adds an empty gap <paramref name="widthPx"/> pixels wide
        /// and as tall as the row, optionally with a vertical <see cref="Separator"/> centered in it.
        /// The gap has no pixel height, so it never grows an <see cref="AutoHeight"/> row; give the row a height
        /// (or other children) for the separator line to be visible. In Stack mode the row's <see cref="Padding"/>
        /// is still added on both sides of the gap.
        /// </summary>
        public void InsertSpace(float widthPx, bool withSeparator = false)
        {
            UIElement space = UIFactory.Create<UIElement>(Dim.Px(widthPx), Dim.Fill());

            if (withSeparator)
            {
                Separator sep = new Separator(SeparatorOrientation.Vertical).WithHAlign(0.5f);
                space.Append(sep);
            }

            InsertChild(space);
        }

        [Obsolete("Use InsertChild instead of Append on Row.", true)]
        public new void Append(UIElement element)
        {
            throw new InvalidOperationException("Do not use Append() on a Row. Use InsertChild() instead.");
        }

        /// <summary>
        /// Own dimensions (and therefore the available width) are only valid after base.Recalculate,
        /// so the stack layout is applied here and the children are re-laid out afterwards.
        /// </summary>
        public override void Recalculate()
        {
            base.Recalculate();

            if (_layoutChildren.Count == 0)
                return;

            if (Arrangement == RowArrangement.Stack)
            {
                ApplyStack();
            }
            else
            {
                ApplyEvenSpread();
            }

            GrowToTallestChild();
        }

        /// <summary>An <see cref="AutoHeight"/> row whose child became taller while it was laid out grows to it, then lays out again.</summary>
        private void GrowToTallestChild()
        {
            if (!AutoHeight)
                return;

            float tallest = 0f;
            foreach (UIElement child in _layoutChildren)
            {
                tallest = Math.Max(tallest, child.GetOuterDimensions().Height);
            }

            if (tallest <= _currentHeight + 0.5f)
                return;

            _currentHeight = tallest;
            Height.Set(_currentHeight, 0f);
            Recalculate();
        }

        /// <summary>
        /// Splits the free width into equal gaps around the children. The old HAlign = (i + 1) / (n + 1) approach
        /// ignored the children's widths, so wide children (e.g. text buttons) overlapped.
        /// </summary>
        private void ApplyEvenSpread()
        {
            float availableWidth = _arrangementContainer.GetInnerDimensions().Width;

            float childrenWidth = 0f;
            foreach (UIElement child in _layoutChildren)
            {
                childrenWidth += child.GetOuterDimensions().Width;
            }

            float gap = Math.Max(0f, availableWidth - childrenWidth) / (_layoutChildren.Count + 1);

            float left = gap;
            foreach (UIElement child in _layoutChildren)
            {
                child.HAlign = 0f;
                child.Left.Set(left, 0f);
                child.Recalculate();

                left += child.GetOuterDimensions().Width + gap;
            }
        }

        private void ApplyStack()
        {
            float availableWidth = _arrangementContainer.GetInnerDimensions().Width;
            float totalPadding = Padding * (_layoutChildren.Count - 1);

            float fixedWidth = 0f;
            foreach (UIElement child in _layoutChildren)
            {
                if (child != _fillingChild)
                    fixedWidth += child.GetOuterDimensions().Width;
            }

            if (_fillingChild != null)
            {
                float remainingWidth = Math.Max(0f, availableWidth - fixedWidth - totalPadding);
                _fillingChild.Width.Set(remainingWidth, 0f);
            }

            float left = 0f;
            foreach (UIElement child in _layoutChildren)
            {
                child.HAlign = 0f;
                child.Left.Set(left, 0f);
                child.Recalculate();

                left += child.GetOuterDimensions().Width + Padding;
            }
        }
    }
}
