using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// A <see cref="SpriteBodyEditor"/> in a popup panel, with a title and a Done button: edits a sprite other than the
    /// projectile's own (a Transform Block's), which the motion panel can't show. Edits go straight to the target (for a
    /// block, its config menu's draft, so the menu's Cancel still discards them); Done or Escape raise <see cref="Closed"/>
    /// and the opener closes the popup (IPopupHost.ClosePopup). The projectile-wide Simple / Rigid body switch is not
    /// offered here (it is in the motion panel).
    /// </summary>
    internal class SpriteBodyPopup : UIPanel, ICancellable
    {
        public const float PopupWidth = 560f;
        public const float PopupHeight = 300f;
        private const float Padding = 12f;
        private const float TitleTextScale = 0.9f;
        private const float SectionGap = 8f;
        private const float ViewWidth = 180f;
        /// <summary>Narrower switch options than the motion panel's, so the controls fit beside the larger view.</summary>
        private const float OptionWidth = 90f;
        private const float DoneWidth = 120f;
        private const float DoneHeight = 32f;
        private const float DoneTextScale = 0.9f;
        private const string DoneText = "Done";

        /// <summary>Done or Escape: the opener closes the popup. The edits are already in the target.</summary>
        public event Action Closed;

        public SpriteBodyPopup(string title, ISpriteBodyTarget target)
        {
            this.WithSize(Dim.Px(PopupWidth), Dim.Px(PopupHeight)).WithPadding(Padding);

            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());
            layout.ChildGap = SectionGap;
            layout.InsertChild(new UIText(title, TitleTextScale));

            SpriteBodyEditor editor = new SpriteBodyEditor(target, ViewWidth, showPhysicsModel: false, OptionWidth).WithWidth(Dim.Fill());
            layout.InsertFillingChild(editor);

            LabeledButton done = new LabeledButton(DoneText, DoneWidth, DoneHeight, DoneTextScale).WithHAlign(1f);
            done.OnLeftClick += (evt, element) => Closed?.Invoke();
            layout.InsertChild(done);

            Append(layout);
        }

        /// <summary>Escape on the topmost popup: the same as Done (nothing to undo here).</summary>
        public void Cancel() => Closed?.Invoke();
    }
}
