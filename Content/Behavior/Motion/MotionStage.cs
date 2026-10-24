namespace ZensLiveWorkshop.Content.Behavior.Motion
{
    /// <summary>
    /// Where an action block's effect on the velocity goes in the per-tick motion pipeline (<see cref="MotionPipeline"/>),
    /// declared by the block (ActionBlocks.ActionBlock.MotionStage). The pipeline runs the same fixed stages in the
    /// previewer and in the generated AI(): default forces, steering, overrides, rotation; then Terraria moves the
    /// projectile and collides it with tiles.
    /// </summary>
    public enum MotionStage
    {
        /// <summary>
        /// Doesn't change the velocity, so it never touches the motion (Sound, Transform; Teleport moves the position and
        /// keeps the velocity). Runs where the graph reaches it; the default forces still apply that tick.
        /// </summary>
        None,

        /// <summary>
        /// Changes the default forces themselves (the future Gravity switch: writes <see cref="MotionPipeline.GravityOnSlot"/>).
        /// Runs where the graph reaches it, before stage 1 of that tick, so the change already applies that tick.
        /// </summary>
        DefaultForces,

        /// <summary>
        /// Adds to or blends the velocity (Recall; Homing, Orbit, Magnet later). Timed: every tick of its window, in stage 2,
        /// after the default forces, in timeline order. Instant: an impulse, applied where the graph reaches it (before
        /// the stages, so the default forces still apply after it unless it also replaces them).
        /// </summary>
        Steering,

        /// <summary>
        /// Sets the velocity, as the last word (Speed, Freeze). Timed: every tick of its window, in stage 3, after the
        /// steering, in timeline order. Instant: applied where the graph reaches it and, inside AI(), it claims the tick:
        /// no default forces and no steering after it that tick (only a timed override can still change it).
        /// </summary>
        Override,

        /// <summary>
        /// Impact blocks (Bounce): run in OnTileCollide, after the move's tile collision, outside the per-tick stages.
        /// </summary>
        Collision,
    }
}
