using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents
{
    /// <summary>
    /// My custom implementation of a row container to allign UIElements in a horizontal sequence
    /// </summary>
    public class Row : UIElement
    {
        private readonly List<UIElement> _layoutChildren = new List<UIElement>();
        private readonly UIElement _arrangementContainer;
        private float _currentHeight = 0f;

        public float Padding { get; set; }

        public Row(float padding)
        {
            Padding = padding;
            _arrangementContainer = new UIElement();
            _arrangementContainer.Width.Set(0, 1f);
            _arrangementContainer.Height.Set(0, 1f);
        }

        public override void OnInitialize()
        {
            Width.Set(0, 1f);

            base.Append(_arrangementContainer);
        }

        public void InsertChild(UIElement element)
        {
            if (element.Height.Pixels > _currentHeight)
            {
                _currentHeight = element.Height.Pixels;
                Height.Set(_currentHeight, 0f);
            }
            _layoutChildren.Add(element);
            RecalculateLayout();

            // --- Commented-out / temporary code ---
            //arrangementContainer.Append(element);

            //arrangementContainer.Append(element);
        }

        [Obsolete("Use InsertChild instead of Append on Row.", true)]
        public new void Append(UIElement element)
        {
            throw new InvalidOperationException("Do not use Append() on a Row. Use InsertChild() instead.");
        }

        private void RecalculateLayout()
        {
            _arrangementContainer.RemoveAllChildren();

            int totalItems = _layoutChildren.Count;

            for (int i = 0; i < totalItems; i++)
            {
                var element = _layoutChildren[i];

                float percentLeft = (float)(i + 1) / (totalItems + 1);

                element.HAlign = percentLeft;

                _arrangementContainer.Append(element);
            }
        }
    }
}
