using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.DataControl
{
    internal static class UIManager
    {
        public static T CreateNewWidget<T>(float alignHorizontal, float alignVertical, float widthPct, float heightPct) where T : UIElement, new()
        {
            
            T widget = new T();
            
            widget.HAlign= alignHorizontal;
            widget.VAlign = alignVertical;
            widget.Width.Set(0, widthPct);
            widget.Height.Set(0, heightPct);

            
            return widget;
        }

        public static void AppendChildren(UIElement parent, List<UIElement> children)
        {
            foreach (var child in children)
            {
                parent.Append(child);
            }
        }
    }
}
