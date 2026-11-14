using System;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.UI.Components;

namespace ZensLiveWorkshop.Content.UI.Projects
{
    /// <summary>
    /// The project list as the workshop's "Open another project..." popup: a panel taking most of the window
    /// (<see cref="WidthShare"/> x <see cref="HeightShare"/>) around a <see cref="ProjectPickerWindow"/> with a Cancel
    /// button. Escape (ICancellable) first closes the list's own message, then the popup.
    /// </summary>
    internal sealed class ProjectPickerPopup : UIPanel, ICancellable
    {
        public const float WidthShare = 0.9f;
        public const float HeightShare = 0.85f;
        private const float Padding = 12f;

        private readonly ProjectPickerWindow _picker;

        public ProjectPickerPopup(Func<string, bool, string> open, Action close)
        {
            this.WithSize(Dim.Pct(WidthShare), Dim.Pct(HeightShare)).WithPadding(Padding);
            _picker = new ProjectPickerWindow(open, showCancelButton: true).WithSize(Dim.Fill(), Dim.Fill());
            _picker.Cancelled += close;
            Append(_picker);
        }

        public void Cancel() => _picker.Cancel();
    }
}
