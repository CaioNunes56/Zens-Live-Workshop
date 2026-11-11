namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// How <see cref="WorkshopUIState"/> lays out the workshop on the screen. Chosen by the host that creates the state
    /// (<see cref="WorkshopMenuSystem"/>, <see cref="WorkshopWorldUISystem"/>), never read from game state inside the UI.
    /// </summary>
    internal enum WorkshopUILayout
    {
        /// <summary>
        /// The main menu: a background panel over the whole screen, the windows centred in it, and the simulated
        /// <see cref="Previewer.PlayerPreviewerBox"/> inside the workshop window (Plans/StageMode.md decision 4: unchanged).
        /// </summary>
        FullScreen,

        /// <summary>
        /// The workshop arena (stage mode): the windows fill the left part of the screen (<c>ArenaLayout.UIScreenWidthFraction</c>),
        /// no background over the world, and no previewer box: the arena itself is the previewer, so the rest of the screen
        /// shows it and keeps the mouse.
        /// </summary>
        ArenaLeftPart,
    }
}
