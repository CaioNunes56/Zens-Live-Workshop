using System;
using System.Collections.Generic;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// Runs UI changes after <c>UserInterface.Update</c> has finished.
    /// Mouse events fire before the update pass, but code running inside an element's <c>Update</c>
    /// is called from a parent's loop over its children: appending or removing elements there throws
    /// "Collection was modified". Such code enqueues the change here instead.
    /// </summary>
    internal static class DeferredUIActions
    {
        private static readonly Queue<Action> Pending = new Queue<Action>();

        public static void Enqueue(Action action)
        {
            if (action != null)
                Pending.Enqueue(action);
        }

        /// <summary>Called by <see cref="WorkshopMenuSystem"/> right after the UI update pass.</summary>
        public static void RunPending()
        {
            // Snapshot the count: actions enqueued while running wait for the next frame.
            int count = Pending.Count;
            for (int i = 0; i < count; i++)
            {
                Pending.Dequeue().Invoke();
            }
        }

        public static void Clear() => Pending.Clear();
    }
}
