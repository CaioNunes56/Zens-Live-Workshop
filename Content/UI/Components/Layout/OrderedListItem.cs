using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components.Layout
{
    /// <summary>
    /// An item of a vanilla UIList that keeps the order it was added in: UIList.Add sorts its items with
    /// <see cref="UIElement.CompareTo"/> (0 by default), and List.Sort only keeps equal items in order up to 16 of them
    /// (pattern ui-accordion.md). The owner numbers the items (<see cref="ListOrder"/>) as it adds them.
    /// </summary>
    internal class OrderedListItem : UIElement
    {
        /// <summary>Position in the list: lower first.</summary>
        public int ListOrder { get; set; }

        public override int CompareTo(object obj) =>
            obj is OrderedListItem other ? ListOrder.CompareTo(other.ListOrder) : base.CompareTo(obj);
    }
}
