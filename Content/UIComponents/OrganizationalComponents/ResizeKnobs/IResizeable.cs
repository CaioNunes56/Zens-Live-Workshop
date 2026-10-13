namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents.ResizeKnobs
{
    /// <summary>
    /// An element that accepts <see cref="ResizeKnob"/>s. The owner places the knob, subscribes to its
    /// drag events and decides how a drag changes its own layout. The knob never calls back into the owner directly.
    /// </summary>
    public interface IResizeable
    {
        /// <summary>Which knob edges this element supports.</summary>
        ResizeEdge SupportedEdges { get; }

        /// <summary>Takes ownership of the knob: positions it, appends it and subscribes to its events.</summary>
        void AttachKnob(ResizeKnob knob);
    }
}
