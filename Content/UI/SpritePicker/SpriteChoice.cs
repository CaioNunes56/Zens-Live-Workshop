using System;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.SpriteCutter;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.SpritePicker
{
    /// <summary>
    /// A block's own sprite choice: the projectile's sprite list and sprite cutter (<see cref="SpritePickerWindow"/>) in a
    /// popup over the workshop. Used by the Transform Block and the Wave Block's "Choose sprite..." buttons.
    /// </summary>
    internal static class SpriteChoice
    {
        /// <summary>Padding of the picker popup's panel. The picker inside must still fit the sprite cutter.</summary>
        private const float PickerPadding = 12f;
        private const float PickerWidth = SpriteCutterWindow.WindowWidth + (2f * PickerPadding);
        private const float PickerHeight = SpriteCutterWindow.WindowHeight + (2f * PickerPadding);

        /// <summary>
        /// Opens the picker; confirming a cut calls <paramref name="chosen"/> with the image's path and its cut, then closes
        /// the popup (Cancel just closes it). <paramref name="currentPath"/> is drawn as the current choice.
        /// </summary>
        public static void Open(IPopupHost popupHost, string title, string currentPath, Action<string, SpriteSheetCut> chosen)
        {
            UIPanel popup = UIFactory.Create<UIPanel>(Dim.Px(PickerWidth), Dim.Px(PickerHeight)).WithPadding(PickerPadding);
            SpritePickerWindow picker = new SpritePickerWindow(WorkshopValues.SelectedWeaponClass, title, showCancelButton: true, currentPath: currentPath)
                .WithSize(Dim.Fill(), Dim.Fill());

            picker.SpriteChosen += (path, cut) =>
            {
                chosen(path, cut);
                popupHost.ClosePopup(popup);
            };
            picker.Cancelled += () => popupHost.ClosePopup(popup);

            popup.Append(picker);
            popupHost.ShowPopup(popup);
        }
    }
}
