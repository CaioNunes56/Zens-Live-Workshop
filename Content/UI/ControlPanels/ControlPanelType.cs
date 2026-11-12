namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The control panels, one per selector tab (ControlPanelSelector), used by ControlPanelFactory to create the right one.
    /// </summary>
    public enum ControlPanelType
    {
        /// <summary>Motion: ProjectileMotionPanel.</summary>
        ProjectileMotion,
        /// <summary>Behaviour: TimelineControlPanel (timeline lanes / graph view).</summary>
        LifeTime,
        /// <summary>Stats: the weapon item's stats and the projectile's lifetime (ItemStatsPanel).</summary>
        ItemStats,
    }
}
