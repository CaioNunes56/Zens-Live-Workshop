using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.UI.BlockPicker;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// Every size of the Behaviour control panel (Plans/BehaviourControlPanel.md), in pixels unless said otherwise: the
    /// block-group column, the event strips, the timeline lanes, the track's scale and the needles. One place, so the
    /// parts that must agree (the lane's height and the needle's overhang, the track's padding and the bubble's width)
    /// are derived from each other instead of repeated. The same layout is used in the menu and in the arena.
    /// </summary>
    internal static class BehaviourPanelLayout
    {
        // --- The panel: sidebar (block groups + "Graph view" toggle) | overlay area (strips + lanes, or the graph view) ---

        /// <summary>Horizontal gap between the sidebar and the overlay area, and between the group column and the toggle under it.</summary>
        public const float SidebarGap = 8f;
        public const float ViewToggleHeight = 30f;
        public const float ViewToggleTextScale = 0.8f;
        /// <summary>Same scrollbar width as the other scrollable lists (SpritePickerWindow, SelectionCardGrid).</summary>
        public const float ScrollbarWidth = 15f;
        public const float ScrollbarGap = 5f;

        // --- Block-group column (BlockGroupPicker, ActionBlockPicker) ---

        /// <summary>Number of block buttons per row in an open group.</summary>
        public const int PickerColumns = 3;
        /// <summary>Padding of the column's panel, around the headers and the open group's grid.</summary>
        public const float PickerPanelPadding = 4f;
        /// <summary>Vertical gap between two group headers, and between an open header and its blocks.</summary>
        public const float GroupGap = 4f;
        public const float GroupHeaderHeight = 26f;
        public const float GroupHeaderTextScale = 0.8f;
        /// <summary>Space between two block buttons (their borders are inside the button), also used between rows.</summary>
        public const float PickerButtonGap = 4f;
        /// <summary>Extra width so float rounding never makes a grid wrap one column early (and, for the strips,
        /// never makes it wrap one column earlier than the height was computed for).</summary>
        public const float ColumnFitSlack = 1f;

        // --- Event strips (EventActionStrip), side by side above the lanes ---

        /// <summary>Gap between two strips, and between the strip row and the lanes below.</summary>
        public const float EventStripGap = 4f;
        public const float StripPadding = 4f;
        public const float StripTitleTextScale = 0.8f;
        /// <summary>Width of the title when it sits beside the buttons.</summary>
        public const float StripTitleWidth = 84f;
        /// <summary>Height of the title line when it sits above the buttons (a narrow strip).</summary>
        public const float StripTitleHeight = 18f;
        /// <summary>A strip narrower than this puts its title above the buttons instead of beside them (the arena at 720p).</summary>
        public const float TitleBesideMinWidth = 200f;
        /// <summary>Gap between the title and the buttons (beside or above).</summary>
        public const float StripRowGap = 6f;
        public const float StripButtonGap = 4f;
        /// <summary>A strip grows up to this many button rows; past it, it scrolls with the mouse wheel (no scrollbar is drawn).</summary>
        public const int MaxStripRows = 3;
        public const float StripEmptyTextScale = 0.7f;

        /// <summary>Height of the buttons area showing <paramref name="rows"/> rows of block buttons.</summary>
        public static float StripRowsHeight(int rows) =>
            (rows * ActionBlockButton.ButtonSize) + ((rows - 1) * StripButtonGap);

        // --- Timeline lanes (TimelineLane): [active box] [track] [remove button] ---

        /// <summary>
        /// Size of the lanes (and everything drawn in them: track, ticks' labels, needles, counters) relative to their
        /// first design. Every lane size below is a base value times this, so changing it keeps the proportions. The
        /// arena forces the UI scale to 100 %, so this is what makes the counters readable there.
        /// </summary>
        public const float LaneScale = 1.35f;

        /// <summary>Vertical gap between two lanes.</summary>
        public const float LaneSpacing = 4f * LaneScale;
        /// <summary>Horizontal gap between a lane's three parts.</summary>
        public const float LaneGap = 6f * LaneScale;
        /// <summary>Height of the track's panel (its outline), the active box and the remove button.</summary>
        public const float TrackHeight = 30f * LaneScale;
        /// <summary>How far a needle's counter bubble hangs below the track's outline.</summary>
        public const float BubbleOverhang = 10f * LaneScale;
        /// <summary>
        /// Height of the whole lane element: the track plus the bubble overhang. The lanes' UIList only draws and
        /// hit-tests inside its items' rectangles, so nothing of a lane may stick out of the lane element itself.
        /// </summary>
        public const float LaneHeight = TrackHeight + BubbleOverhang;
        public const float ActiveBoxWidth = 112f * LaneScale;
        public const float ActiveBoxPadding = 2f * LaneScale;
        /// <summary>Empty space around the block icon inside its square cell, so it doesn't touch the box's border.</summary>
        public const float LaneIconPadding = 4f * LaneScale;
        /// <summary>The block icon's square cell: the active box's inner height.</summary>
        public const float LaneIconCellSize = TrackHeight - (2f * ActiveBoxPadding);
        /// <summary>The block icon (and the remove button's icon) inside its padding.</summary>
        public const float LaneIconSize = LaneIconCellSize - (2f * LaneIconPadding);
        /// <summary>Gap between the icon's cell and the "active: N" text.</summary>
        public const float ActiveBoxGap = 2f * LaneScale;
        public const float ActiveTextScale = 0.7f * LaneScale;
        /// <summary>Width of the remove-lane button at the side of the track.</summary>
        public const float DeleteWidth = 44f * LaneScale;

        // --- Track (TimelineTrack, TimelineBlockSlider, TimelineDivision, TimelineScale) ---

        /// <summary>Space between the track's outline and its content, top and bottom.</summary>
        public const float TrackPanelPadding = 2f * LaneScale;
        /// <summary>Height of the ticks' and needles' area inside the track's outline.</summary>
        public const float TrackInnerHeight = TrackHeight - (2f * TrackPanelPadding);
        /// <summary>Width of a needle's counter bubble, which is also the needle element's width (the mouse target).</summary>
        public const float BubbleWidth = 40f * LaneScale;
        /// <summary>
        /// Space between the track's outline and the time axis on the left and right: 0 s and the last tick sit inside
        /// the outline, and half a bubble fits, so a needle at 0 s or at the end keeps its whole bubble inside the track.
        /// </summary>
        public const float TrackPadding = (BubbleWidth / 2f) + TrackPanelPadding;
        /// <summary>Up to this lifetime (seconds) the scale has a labelled tick every whole second.</summary>
        public const float WholeSecondsUpTo = 10f;
        /// <summary>Minor steps per second on the whole-seconds scale (4 = every 0.25 s).</summary>
        public const int WholeSecondsMinorsPerMajor = 4;
        /// <summary>Labelled steps over the whole lifetime on the scale of a longer lifetime.</summary>
        public const int LongLifetimeMajors = 5;
        public const int LongLifetimeMinorsPerMajor = 5;
        /// <summary>Tick widths are not scaled with the lane: they stay thin lines.</summary>
        public const float MajorTickWidth = 2f;
        public const float MinorTickWidth = 1f;
        /// <summary>Tick heights as a fraction of <see cref="TrackInnerHeight"/>, from its top: the time labels sit below the major ticks.</summary>
        public const float MajorTickHeightFraction = 0.5f;
        public const float MinorTickHeightFraction = 0.3f;
        public const float LabelTextScale = 0.7f * LaneScale;

        // --- Needle + counter (TimelineBlockIndicator, TimedBlockIndicator) ---

        /// <summary>Not scaled with the lane, like the ticks.</summary>
        public const float NeedleWidth = 4f;
        /// <summary>A dense repeat's ghost tick (runs closer than GhostMinSpacing): thinner than a needle, still visible.</summary>
        public const int GhostTickWidth = 2;
        public const float BubbleHeight = 18f * LaneScale;
        public const float ValueTextScale = 0.65f * LaneScale;
        /// <summary>The grip under the counter: this many vertical lines, each <see cref="GripLineWidth"/> x <see cref="GripLineHeight"/>.</summary>
        public const int GripLines = 3;
        public const int GripLineWidth = 1;
        public const int GripLineHeight = (int)(3f * LaneScale);
        /// <summary>Distance between two grip lines (left edge to left edge).</summary>
        public const int GripLineSpacing = (int)(3f * LaneScale);
        /// <summary>Space between the grip and the bubble's bottom edge.</summary>
        public const int GripBottomMargin = (int)(2f * LaneScale);
        /// <summary>The mouse must move this far after pressing before a needle starts dragging, so clicks and double-clicks never move it.</summary>
        public const float DragThresholdPixels = 3f;
        /// <summary>A timed block's duration bar uses the block's DisplayColor at this opacity, so the needles stand out.</summary>
        public const float DurationBarOpacity = 0.4f;

        // --- Automation lanes (Timeline/AutomationLane, AutomationCurveTrack; Plans/AutomationTracks.md): under the block
        // lanes, the same three parts and widths ([name box] [curve] [remove button]) so the curve's time axis lines up
        // with the block lanes' (same TrackPadding). Taller, so the points have room to move up and down. ---

        /// <summary>Height of an automation lane: its name box, curve and remove button.</summary>
        public const float AutomationTrackHeight = 60f * LaneScale;
        /// <summary>The name box's two lines (owner, parameter).</summary>
        public const float AutomationNameTextScale = 0.6f * LaneScale;
        /// <summary>Space between the curve's outline and its highest / lowest point (plus half a point).</summary>
        public const float AutomationCurvePadding = 4f * LaneScale;
        /// <summary>A point's square handle (side, pixels).</summary>
        public const float AutomationPointSize = 7f * LaneScale;
        /// <summary>A press this close to a point (pixels) grabs it.</summary>
        public const float AutomationPointHitRadius = 9f * LaneScale;
        /// <summary>Not scaled with the lane, like the ticks.</summary>
        public const float AutomationLineThickness = 2f;
        /// <summary>The faint grid on the curve: vertical lines at the scale's labelled ticks, and the middle level.</summary>
        public const float AutomationGridOpacity = 0.25f;
        /// <summary>The "+ Automation" button under the lanes.</summary>
        public const float AddAutomationHeight = 30f;
        public const float AddAutomationTextScale = 0.8f;

        // --- Automation picker (Timeline/AutomationPicker, the "+ Automation" list) ---

        public const float PickerOptionHeight = 24f;
        public const float PickerOptionTextScale = 0.8f;
        public const float PickerListPadding = 4f;
        /// <summary>The list never grows taller than this; longer lists scroll.</summary>
        public const float PickerMaxListHeight = 360f;
        /// <summary>
        /// Each list is as wide as its longest label needs, between the minimum and its maximum (a longer label is cut with
        /// "..."): both lists at their widest (+ scrollbars, gap, padding) are about 596 px, inside the arena's left part at
        /// 1280x720 (640 - 2 x 10 px margin).
        /// </summary>
        public const float PickerMinWidth = 140f;
        /// <summary>The second list (values: parameter labels).</summary>
        public const float PickerMaxWidth = 320f;
        /// <summary>The first list (owners: Projectile, Weapon, Motion, block labels of up to ActionBlock.MaxLabelLength).</summary>
        public const float PickerOwnerMaxWidth = 220f;
        /// <summary>Between the owner list and the value list beside it.</summary>
        public const float PickerColumnGap = 6f;
        public const float PickerTitleHeight = 22f;
        public const float PickerTitleTextScale = 0.8f;

        // --- An automation point's popup (Timeline/AutomationPointEditor: double-click a point) ---

        /// <summary>Wide enough for "Time (s)" / "Value" (scale 0.9, about 60 px) and a box showing "-8888.888" (about 90 px), and the title cut to it.</summary>
        public const float PointEditorWidth = 240f;
        public const float PointEditorPadding = 8f;
        /// <summary>Between the title, the two boxes and the Done button.</summary>
        public const float PointEditorGap = 6f;
        public const float PointEditorTitleHeight = 20f;
        public const float PointEditorTitleTextScale = 0.8f;
        public const float PointEditorTextScale = 0.8f;
        public const float PointEditorButtonHeight = 26f;

        // --- Timeline bundles (Plans/Bundles.md): a thin strip in the bundle's colour beside each member's start needle
        // (and its ghost repeats), over the track's height: a lane can hold members of different bundles ---

        /// <summary>The tag colours, one per bundle (TimelineBundle.ColorIndex, wrapping around).</summary>
        public static readonly Color[] BundleColors = { Color.Cyan, Color.Orange, Color.LimeGreen, Color.HotPink, Color.MediumPurple, Color.Gold };
        /// <summary>The strip beside a bundled needle: its width and its gap from the needle (to the needle's right).</summary>
        public const int BundleStripWidth = 3;
        public const int BundleStripGap = 1;
        /// <summary>The Bundles popup's colour swatches (one per BundleColors entry).</summary>
        public const float BundleSwatchSize = 20f;
        public const float BundleSwatchGap = 6f;

        public static Color BundleColor(int colorIndex) => BundleColors[((colorIndex % BundleColors.Length) + BundleColors.Length) % BundleColors.Length];

        /// <summary>The Bundles button beside "+ Automation" (BundleManager popup).</summary>
        public const float BundleManagerListWidth = 150f;
        public const float BundleManagerEditorWidth = 280f;
        public const float BundleManagerGap = 8f;
        public const float BundleManagerPadding = 8f;
        /// <summary>The repeat controls' area: scrolls if the repeat's controls grow past it (Repeats + Every + Until + Times fit).</summary>
        public const float BundleManagerRepeatHeight = 170f;
        public const float BundleManagerRowHeight = 24f;
        public const float BundleManagerTextScale = 0.8f;
        public const float BundleManagerTitleHeight = 22f;
        public const float BundleManagerButtonHeight = 26f;
        public const float BundleManagerNoteHeight = 20f;

        // --- Timeline repeat ghosts (Plans/TimelineRepeat.md): fainter copies at every later run within the lifetime ---

        /// <summary>A ghost needle's opacity (of the block's colour), and a ghost duration bar's (of DurationBarOpacity's colour).</summary>
        public const float GhostOpacity = 0.45f;
        public const float GhostBarOpacity = 0.2f;
        /// <summary>Closer than this (pixels) between two runs, the ghosts become thin short ticks so a dense repeat stays readable.</summary>
        public const float GhostMinSpacing = 6f;
        /// <summary>The thin ticks' height, as a fraction of the track's inner height (from its top).</summary>
        public const float GhostTickHeightFraction = 0.35f;
    }
}
