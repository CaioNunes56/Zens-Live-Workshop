namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// A named moment on the timeline (Plans/Bundles.md): a start time and a timeline repeat that several timeline blocks
    /// share. Not a runtime concept: <see cref="BehaviorGraph.SyncBundles"/> copies <see cref="StartTime"/> and
    /// <see cref="Repeat"/> onto every member (its ActionBlock.StartTime and its Spawn link's GraphLink.Repeat), so the
    /// previewer, the in-world interpreter and the export behave exactly as if each member had them set by hand. It holds no
    /// duration: each timed member keeps its own. Membership is the Spawn link's <see cref="GraphLink.Bundle"/>; the list
    /// is <see cref="BehaviorGraph.Bundles"/>. See the timeline-bundles pattern (DRAFT).
    /// </summary>
    public sealed class TimelineBundle
    {
        /// <summary>Auto names: "Bundle 1", "Bundle 2"... (BehaviorGraph.NextBundleName).</summary>
        public const string NamePrefix = "Bundle ";
        public const int MaxNameLength = 24;

        private string _name;

        /// <summary>The bundle's stable id in its graph (given by BehaviorGraph.AddBundle, never reused). Saved with the project; links name their bundle by it.</summary>
        public int Id { get; internal set; }

        /// <summary>What the user calls it (the config menu's dropdown, the bundles popup, the needles' hover, generated comments).</summary>
        public string Name
        {
            get => _name;
            set => _name = string.IsNullOrWhiteSpace(value) ? _name : Clip(value.Trim());
        }

        /// <summary>When every member starts, in seconds (the block's StartTime: TickRule.TimelineTick turns it into the start tick).</summary>
        public float StartTime { get; set; }

        /// <summary>The members' repeat (Every, Until it dies / N runs); never null, <see cref="TimelineRepeat.Repeats"/> false = runs once.</summary>
        public TimelineRepeat Repeat { get; set; }

        /// <summary>Which colour its needles' strips share on the lanes (UI: BehaviourPanelLayout.BundleColors); the next one when it is made, the user can pick another (the Bundles popup).</summary>
        public int ColorIndex { get; set; }

        public TimelineBundle(string name, float startTime, TimelineRepeat repeat, int colorIndex)
        {
            _name = Clip(string.IsNullOrWhiteSpace(name) ? NamePrefix.Trim() : name.Trim());
            StartTime = startTime;
            Repeat = repeat ?? new TimelineRepeat();
            ColorIndex = colorIndex;
        }

        private static string Clip(string name) => name.Length > MaxNameLength ? name.Substring(0, MaxNameLength).TrimEnd() : name;
    }
}
