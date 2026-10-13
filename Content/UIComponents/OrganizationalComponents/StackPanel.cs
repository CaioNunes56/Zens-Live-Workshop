using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents
{
    /// <summary>
    /// My custom implementation of the WPFs stack panel. Is used to arrange UIElements in a vertical sequence
    /// </summary>
    public class StackPanel : UIElement
    {
        private readonly UIList _layoutChildren = new UIList();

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

        // Call this to add an element that takes up all remaining vertical space

        //FIX FOR BUG: reappend after Appending main element to ui tree
        public void InsertFillingChild(UIElement element)
        {
            // 1. Get the total outer container size
            // Note: If this is 0 early in the game load, fallback to a safe default
            float totalPanelHeight = GetInnerDimensions().Height;

            // 2. Sum up the heights of everything already in the list
            float usedHeight = 0f;
            foreach (var child in _layoutChildren._items)
            {
                // Include the element's height plus any list padding
                usedHeight += child.Height.Pixels + _layoutChildren.ListPadding;
            }

            // 3. Calculate remaining space
            float remainingHeight = totalPanelHeight - usedHeight;

            // Guard against negative heights if the list is already overflowing
            if (remainingHeight < 0) remainingHeight = 0;

            // 4. Force the element to explicitly use the exact remaining pixel height
            element.Height.Set(remainingHeight, 0f);

            InsertChild(element);

            // --- Commented-out / temporary code ---
            // (was right after "float totalPanelHeight = ...")
            //if (totalPanelHeight <= 0)
            //{
            //    // If the UI hasn't rendered yet, we might need to defer layout
            //    // or look at its assigned Height property.
            //    totalPanelHeight = Height.Pixels;
            //}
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
