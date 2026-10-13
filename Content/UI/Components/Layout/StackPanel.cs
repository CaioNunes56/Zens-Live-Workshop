using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components.Layout
{
    /// <summary>
    /// My custom implementation of the WPFs stack panel. Is used to arrange UIElements in a vertical sequence
    /// </summary>
    public class StackPanel : UIElement
    {
        private readonly UIList _layoutChildren = new UIList();
        private UIElement _fillingChild;

        public float Padding { get; set; }

        public StackPanel(float padding = 0)
        {
            _layoutChildren.Width.Set(0, 1f);
            _layoutChildren.Height.Set(0, 1f);
            SetPadding(padding);
            base.Append(_layoutChildren);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            // --- Commented-out / temporary code ---
            //Microsoft.Xna.Framework.Rectangle rect;
            //foreach (var child in _layoutChildren._items)
            //{
            //    rect = child.GetInnerDimensions().ToRectangle();
            //    spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Microsoft.Xna.Framework.Color.White);
            //}
        }

        public void InsertChild(UIElement element)
        {
            _layoutChildren.Add(element);

            // --- Commented-out / temporary code ---
            //UIElement wrapper = new UIElement();
            //wrapper.Width.Set(0, 1f);
            //wrapper.Height.Set(element.Height.Pixels, 0);
            //wrapper.Append(element);
            //_layoutChildren.Add(wrapper);
        }

        /// <summary>
        /// Adds an element that takes up all the vertical space left by the other children.
        /// Its pixel height is recomputed in <see cref="Recalculate"/>, so this can be called at any time
        /// (before or after the panel is in the UI tree). Only one filling child is allowed; <see cref="Clear"/> resets it.
        /// </summary>
        public void InsertFillingChild(UIElement element)
        {
            if (_fillingChild != null)
                throw new InvalidOperationException("A StackPanel can only have one filling child. Call Clear() first.");

            _fillingChild = element;
            InsertChild(element);
        }

        /// <summary>
        /// Own dimensions are only valid after base.Recalculate, so the filling child's height is computed here
        /// and the list is re-laid out with it.
        /// </summary>
        public override void Recalculate()
        {
            base.Recalculate();

            if (_fillingChild == null)
                return;

            float totalPanelHeight = _layoutChildren.GetInnerDimensions().Height;

            float usedHeight = 0f;
            foreach (UIElement child in _layoutChildren._items)
            {
                if (child != _fillingChild)
                    usedHeight += child.GetOuterDimensions().Height + _layoutChildren.ListPadding;
            }

            float remainingHeight = Math.Max(0f, totalPanelHeight - usedHeight);
            _fillingChild.Height.Set(remainingHeight, 0f);

            _layoutChildren.Recalculate();
        }

        public void InsertSpace(float heightPct, bool withSeparator = false)
        {
            UIElement space = new UIElement();
            space.Width.Set(0, 1f);
            space.Height.Set(heightPct, 0);

            if (withSeparator)
            {
                Separator sep = new Separator();
                sep.VAlign = 0.5f;

                space.Append(sep);
            }
            space.Activate();
            InsertChild(space);
        }

        public void Clear()
        {
            _layoutChildren.Clear();
            _fillingChild = null;
        }

        [Obsolete("Use InsertChild instead of Append on StackPanel.", true)]
        public new void Append(UIElement element)
        {
            throw new InvalidOperationException("Do not use Append() on a StackPanel. Use InsertChild() instead.");
        }

        [Obsolete("Use InsertChild instead of Append on StackPanel.", true)]
        public new void RemoveAllChildren()
        {
            throw new InvalidOperationException("Do not use  RemoveAllChildren() on a StackPanel. Use Clear() instead.");
        }
    }
}
