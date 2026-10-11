using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System.Collections.Generic;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.DataControl
{

    /// <summary>
    /// Utility class to help create UI elements in a single line
    /// </summary>
    internal static class UIManager
    {


        public static T CreateNewWidget<T>(float alignHorizontal, float alignVertical, float widthPct, float heightPct, bool usePct = true) where T : UIElement, new()
        {

            T widget = new T();


            widget.HAlign = alignHorizontal;
            widget.VAlign = alignVertical;

            if (usePct)
            {
                widget.Width.Set(0, widthPct);
                widget.Height.Set(0, heightPct);
            }
            else
            {
                widget.Width.Set(widthPct, 0);
                widget.Height.Set(heightPct, 0);
            }


            return widget;
        }

        public static UIImage CreateNewImageWidget(Asset<Texture2D> texture, float alignHorizontal, float alignVertical, float widthPct, float heightPct)
        {

            UIImage widget = new UIImage(texture);

            widget.HAlign = alignHorizontal;
            widget.VAlign = alignVertical;
            widget.Width.Set(0, widthPct);
            widget.Height.Set(0, heightPct);

            return widget;
        }

        public static UIList CreateStackPanel(float alignHorizontal, float alignVertical, float widthPct, float heightPct, float spacingBetweenItems)
        {
            UIList list = new UIList();

            list.HAlign = alignHorizontal;
            list.VAlign = alignVertical;
            list.Width.Set(0, widthPct);
            list.Height.Set(0, heightPct);

            list.ListPadding = spacingBetweenItems;

            return list;


        }

        public static UIElement CreateRow(float alignHorizontal, float alignVertical, float widthPct, float heightPct, List<UIElement> children)
        {
            UIElement row = new UIElement();

            float currentLeft = 0f;
            float padding = 4f;

            foreach (var element in children)
            {
                element.Left.Set(currentLeft, 0f);
                element.Top.Set(0f, 0f);

                row.Append(element);


                currentLeft += element.Width.Pixels + padding;
            }
            row.HAlign = alignHorizontal;
            row.VAlign = alignVertical;
            row.Width.Set(0, widthPct);
            row.Height.Set(0, heightPct);
            return row;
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
