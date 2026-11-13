using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// Builds <see cref="StyleDimension"/> values (pixels + percent of the parent's inner size) for <see cref="UIFactory"/>.
    /// <code>
    /// Dim.Px(50)      // 50 px                   == Set(50, 0f)
    /// Dim.Pct(0.5f)   // 50 % of the parent        == Set(0, 0.5f)
    /// Dim.Fill()      // 100 %                     == Set(0, 1f)
    /// Dim.Fill(-50)   // 100 % minus 50 px         == Set(-50, 1f)
    /// Dim.Of(-10, 0.5f) // any combination         == Set(-10, 0.5f)
    /// </code>
    /// </summary>
    internal static class Dim
    {
        public static StyleDimension Px(float pixels) => new StyleDimension(pixels, 0f);

        public static StyleDimension Pct(float percent) => new StyleDimension(0f, percent);

        public static StyleDimension Fill(float pixelOffset = 0f) => new StyleDimension(pixelOffset, 1f);

        public static StyleDimension Of(float pixels, float percent) => new StyleDimension(pixels, percent);
    }

    /// <summary>
    /// Creates and lays out UI elements in one expression instead of a chain of Width.Set / Height.Set / Top.Set /
    /// Left.Set / HAlign / VAlign lines. Every method sets only what it names and returns the element, so calls chain:
    /// <code>
    /// UIPanel panel = UIFactory.Create&lt;UIPanel&gt;(Dim.Fill(), Dim.Fill()).WithAlign(0.5f, 0.5f);
    /// UIText title = new UIText("Title", 0.8f).WithPosition(Dim.Px(10), Dim.Px(20)).WithAlign(0.5f, 0f);
    /// UIList list = new UIList().WithSize(Dim.Fill(-30), Dim.Fill(-20)).WithPosition(Dim.Px(10), Dim.Px(10));
    /// </code>
    /// For elements with constructor arguments, construct them and use the With* extensions.
    /// Runtime layout (Recalculate overrides, drag code) keeps using the raw StyleDimension API.
    /// See the ui-factory-layout pattern (DRAFT).
    /// </summary>
    internal static class UIFactory
    {
        /// <summary>Creates a <typeparamref name="T"/> with the given width and height.</summary>
        public static T Create<T>(StyleDimension width, StyleDimension height) where T : UIElement, new()
        {
            return new T().WithSize(width, height);
        }

        public static T WithSize<T>(this T element, StyleDimension width, StyleDimension height) where T : UIElement
        {
            element.Width = width;
            element.Height = height;
            return element;
        }

        public static T WithWidth<T>(this T element, StyleDimension width) where T : UIElement
        {
            element.Width = width;
            return element;
        }

        public static T WithHeight<T>(this T element, StyleDimension height) where T : UIElement
        {
            element.Height = height;
            return element;
        }

        /// <summary>Sets the Left and Top offsets. With a non-zero HAlign/VAlign the offset is added to the aligned position.</summary>
        public static T WithPosition<T>(this T element, StyleDimension left, StyleDimension top) where T : UIElement
        {
            element.Left = left;
            element.Top = top;
            return element;
        }

        public static T WithLeft<T>(this T element, StyleDimension left) where T : UIElement
        {
            element.Left = left;
            return element;
        }

        public static T WithTop<T>(this T element, StyleDimension top) where T : UIElement
        {
            element.Top = top;
            return element;
        }

        /// <summary>Sets HAlign and VAlign (0 = left/top, 0.5 = centre, 1 = right/bottom of the parent's inner area).</summary>
        public static T WithAlign<T>(this T element, float hAlign, float vAlign) where T : UIElement
        {
            element.HAlign = hAlign;
            element.VAlign = vAlign;
            return element;
        }

        public static T WithHAlign<T>(this T element, float hAlign) where T : UIElement
        {
            element.HAlign = hAlign;
            return element;
        }

        public static T WithVAlign<T>(this T element, float vAlign) where T : UIElement
        {
            element.VAlign = vAlign;
            return element;
        }

        /// <summary>
        /// A sentence that wraps inside its parent's width instead of running past its edge (a plain UIText never wraps or
        /// shrinks). Full width, so it wraps at the parent's inner width; vanilla UIText wraps to its own inner width and
        /// sets its MinHeight to the wrapped height, which a StackPanel / UIList stacks it by. Use it for every
        /// description, hint or explanation; short labels go in controls that fit them (pattern ui-text-fit.md).
        /// </summary>
        public static UIText WrappedText(string text, float textScale)
        {
            UIText wrapped = new UIText(text, textScale).WithWidth(Dim.Fill());
            wrapped.IsWrapped = true;
            return wrapped;
        }

        /// <summary>Same padding on all four sides (SetPadding).</summary>
        public static T WithPadding<T>(this T element, float padding) where T : UIElement
        {
            element.SetPadding(padding);
            return element;
        }
    }
}
