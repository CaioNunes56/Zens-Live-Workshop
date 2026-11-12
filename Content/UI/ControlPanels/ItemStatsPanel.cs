using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The weapon item's stats (everything that isn't motion), built from <see cref="WeaponState"/>'s parameters
    /// (<see cref="ParameterEditor"/>). First cut (item stats panel, step 1: the text-field spike): only Damage, typed
    /// into a <see cref="NumberField"/>. The edits apply to the in-world weapon on its next use (RuntimeItem.CanUseItem)
    /// and to the generated item on export. The grouped layout (Combat / Use / Item / Shop / Projectile) comes later.
    /// </summary>
    internal class ItemStatsPanel : UIElement
    {
        private const float StackPadding = 10f;
        private const float HeaderGap = 8f;
        private const float HeaderTextScale = 0.8f;
        /// <summary>Width of the stats column: a label and a number box side by side.</summary>
        private const float StatsColumnWidth = 260f;
        private const string HeaderText = "Item Stats";

        public override void OnInitialize()
        {
            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            UIText header = new UIText(HeaderText, HeaderTextScale, large: false).WithHAlign(0.5f);
            header.TextColor = Color.Gold;

            StackPanel stats = new StackPanel().WithWidth(Dim.Px(StatsColumnWidth));
            new ParameterEditor(stats, WorkshopValues.CurrentWeapon.Settings);

            StackPanel layout = new StackPanel(StackPadding).WithSize(Dim.Fill(), Dim.Fill());
            layout.InsertChild(header);
            layout.InsertSpace(HeaderGap);
            layout.InsertFillingChild(stats);

            background.Append(layout);
            Append(background);
        }
    }
}
