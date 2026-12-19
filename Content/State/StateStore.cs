using System;
using System.Collections.Generic;

namespace ZensLiveWorkshop.Content.State
{
    /// <summary>
    /// The state values of ONE projectile, keyed by (owner, slot): what the previewer's SimulatorProjectile keeps (and
    /// what the in-world RealProjectileFacade keeps), the counterpart of the generated code's one field per
    /// (owner, slot). A value never written reads as the slot's <see cref="StateSlot{T}.Initial"/>, so a new
    /// projectile (a new store) starts every slot fresh. Owners are compared by reference.
    /// </summary>
    public sealed class StateStore
    {
        private readonly Dictionary<(IStateOwner Owner, StateSlot Slot), object> _values = new();

        /// <summary>How many (owner, slot) values have been written.</summary>
        public int Count => _values.Count;

        public T Get<T>(IStateOwner owner, StateSlot<T> slot) where T : struct
        {
            return _values.TryGetValue(Key(owner, slot), out object value) ? (T)value : slot.Initial;
        }

        public void Set<T>(IStateOwner owner, StateSlot<T> slot, T value) where T : struct
        {
            _values[Key(owner, slot)] = value;
        }

        /// <summary>A value as an object (int, float, bool or Vector2), for code that handles any slot type (multiplayer sync).</summary>
        public object GetBoxed(IStateOwner owner, StateSlot slot) =>
            _values.TryGetValue(Key(owner, slot), out object value) ? value : slot.InitialValue;

        /// <summary>Writes a value of the slot's type given as an object (multiplayer sync: what ReceiveExtraAI read).</summary>
        public void SetBoxed(IStateOwner owner, StateSlot slot, object value)
        {
            if (value == null || value.GetType() != slot.ValueType)
                throw new ArgumentException($"State slot \"{slot.Key}\" holds {slot.ValueType.Name}, not {value?.GetType().Name ?? "null"}.", nameof(value));
            _values[Key(owner, slot)] = value;
        }

        /// <summary>Back to the initial values (as for a new projectile).</summary>
        public void Clear() => _values.Clear();

        private static (IStateOwner, StateSlot) Key(IStateOwner owner, StateSlot slot)
        {
            if (owner == null)
                throw new ArgumentNullException(nameof(owner));
            if (slot == null)
                throw new ArgumentNullException(nameof(slot));
            return (owner, slot);
        }
    }
}
