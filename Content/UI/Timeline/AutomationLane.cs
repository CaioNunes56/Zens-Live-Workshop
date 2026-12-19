using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// One automation lane (Plans/AutomationTracks.md): a parameter's value over the projectile's lifetime. A
    /// <see cref="Row"/> like <see cref="TimelineLane"/>, with the same widths so the curve's time axis lines up with the
    /// block lanes': the name box (owner and parameter; hover: the range), the curve (<see cref="AutomationCurveTrack"/>:
    /// drag the points) and the remove button. A view: it edits the lane's points in place (the previewer reads them
    /// live) and raises <see cref="RemoveRequested"/>; the owner unbinds and rebuilds the lanes.
    /// </summary>
    internal class AutomationLane : OrderedListItem
    {
        private const string NameHoverFormat = "{0}\nAutomated over the lifetime: {1} at the bottom, {2} at the top.\nDrag the points; the control is greyed out while this lane exists.";
        private const string RemoveHoverText = "Removes this automation: the value goes back to its control's";

        private readonly AutomationTarget _target;

        /// <summary>The user clicked the remove button. Nothing has been removed yet.</summary>
        public event Action<AutomationTarget> RemoveRequested;

        /// <summary>A point was double-clicked (index, its square on screen): open its numbers. Nothing has changed yet.</summary>
        public event Action<AutomationTarget, int, Microsoft.Xna.Framework.Rectangle> PointEditRequested;

        public AutomationLane(AutomationTarget target)
        {
            _target = target;

            this.WithSize(Dim.Fill(), Dim.Px(BehaviourPanelLayout.AutomationTrackHeight));

            Row parts = new Row(BehaviourPanelLayout.LaneGap).WithHeight(Dim.Fill());
            parts.AutoHeight = false;

            parts.InsertChild(BuildNameBox());
            parts.InsertFillingChild(BuildCurveCell());
            parts.InsertChild(BuildRemoveButton());

            Append(parts);
        }

        private UIElement BuildNameBox()
        {
            Parameter parameter = _target.Parameter;
            string hover = string.Format(NameHoverFormat, _target.Label, FormatValue(parameter, parameter.AutomationMin), FormatValue(parameter, parameter.AutomationMax));
            LaneHoverPanel box = new LaneHoverPanel(hover, highlightOnHover: false)
                .WithSize(Dim.Px(BehaviourPanelLayout.ActiveBoxWidth), Dim.Px(BehaviourPanelLayout.AutomationTrackHeight))
                .WithPadding(BehaviourPanelLayout.ActiveBoxPadding);

            // Two lines cut to the box's inner width (ui-text-fit.md): the owner in gold, the parameter under it.
            float width = BehaviourPanelLayout.ActiveBoxWidth - (2f * BehaviourPanelLayout.ActiveBoxPadding);
            float scale = BehaviourPanelLayout.AutomationNameTextScale;
            UIText owner = new UIText(TextShortener.Shorten(_target.OwnerName, width, scale), scale).WithVAlign(0.3f);
            owner.TextColor = Color.Gold;
            owner.IgnoresMouseInteraction = true;
            UIText label = new UIText(TextShortener.Shorten(parameter.Label, width, scale), scale).WithVAlign(0.7f);
            label.IgnoresMouseInteraction = true;
            box.Append(owner);
            box.Append(label);
            return box;
        }

        /// <summary>The outlined panel as a background only, the curve over it filling the cell (as TimelineLane's track cell).</summary>
        private UIElement BuildCurveCell()
        {
            UIElement cell = new UIElement().WithHeight(Dim.Fill());

            UIPanel outline = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());
            outline.IgnoresMouseInteraction = true;
            cell.Append(outline);

            AutomationCurveTrack track = new AutomationCurveTrack(_target, WorkshopValues.Lifetime).WithSize(Dim.Fill(), Dim.Fill());
            track.PointEditRequested += (index, anchor) => PointEditRequested?.Invoke(_target, index, anchor);
            cell.Append(track);
            return cell;
        }

        private UIElement BuildRemoveButton()
        {
            LaneHoverPanel button = new LaneHoverPanel(RemoveHoverText, highlightOnHover: true)
                .WithSize(Dim.Px(BehaviourPanelLayout.DeleteWidth), Dim.Px(BehaviourPanelLayout.AutomationTrackHeight))
                .WithPadding(0f);

            ScaledIcon icon = new ScaledIcon(TextureFetcher.RemoveLaneButton, BehaviourPanelLayout.LaneIconSize).WithAlign(0.5f, 0.5f);
            icon.IgnoresMouseInteraction = true;
            button.Append(icon);

            button.OnLeftClick += (evt, element) => RemoveRequested?.Invoke(_target);
            return button;
        }

        /// <summary>A value as its control shows it: the slider's decimals for a float, none for an int.</summary>
        public static string FormatValue(Parameter parameter, float value)
        {
            int decimals = parameter is FloatParameter number ? number.DisplayDecimals ?? DefaultDisplayDecimals : 0;
            return Math.Round(value, decimals).ToString(decimals == 0 ? "0" : "0." + new string('#', decimals), CultureInfo.InvariantCulture);
        }

        /// <summary>Decimals shown for a float parameter that doesn't say (LinearSlider shows 3 by default; 2 is plenty in a tooltip).</summary>
        private const int DefaultDisplayDecimals = 2;
    }
}
