using System.Collections.Generic;

namespace ZensLiveWorkshop.Content.State
{
    /// <summary>
    /// Something in the behaviour graph that needs per-projectile state: an action block, a flow node (Delay timer,
    /// Branch "first N" counter) or a link (its trigger limit's counter). The owner object is half of the state key
    /// (owner, slot), so every projectile has its own value for every owner, even when two owners share a slot
    /// descriptor. Blocks are shared by every projectile: never keep per-projectile state in a block field.
    /// </summary>
    public interface IStateOwner
    {
        /// <summary>
        /// The slots this owner currently needs, from <c>static readonly</c> descriptors (empty when none). May depend
        /// on the owner's settings (a Branch only counts in "first N times" mode): the code generator allocates fields
        /// for the slots listed when it runs.
        /// </summary>
        IReadOnlyList<StateSlot> StateSlots { get; }
    }
}
