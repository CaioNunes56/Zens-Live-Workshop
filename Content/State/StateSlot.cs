using Microsoft.Xna.Framework;
using System;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.State
{
    /// <summary>Whether a <see cref="StateSlot"/>'s value is sent to the other machines in multiplayer.</summary>
    public enum StateSync
    {
        /// <summary>
        /// Every machine keeps its own copy (the default). Right for state written by hooks that run on every machine
        /// (AI, OnTileCollide, OnKill), and for state only read where it is written (OnHitNPC runs on the owner only).
        /// </summary>
        Local,

        /// <summary>
        /// The owner's value is sent to the server and the other clients (ModProjectile.SendExtraAI / ReceiveExtraAI,
        /// on every SyncProjectile message), and writing it in generated code sets Projectile.netUpdate. For values the
        /// owner decides and every machine reads (a target chosen in OnHitNPC, a random or cursor-based choice). Not
        /// for counters every machine updates itself: a late packet would set them back and re-run what they gate.
        /// </summary>
        Synced,
    }

    /// <summary>
    /// One piece of per-projectile state a node needs (a counter, a timer, a flag, a stored position): a stable key,
    /// a type, the value a new projectile starts with and its multiplayer sync. Descriptors are immutable and shared
    /// (declare them <c>static readonly</c>, like parameters); the values live per projectile, keyed by
    /// (owner, slot): in the previewer's <see cref="StateStore"/>, and in one generated field per (owner, slot).
    /// Owners declare their slots through <see cref="IStateOwner"/>. See the state-slots pattern (DRAFT).
    /// </summary>
    public abstract class StateSlot
    {
        /// <summary>Stable identifier, unique within its owner; also the end of the generated field's name (e.g. delay0FireTick).</summary>
        public string Key { get; }

        public StateSync Sync { get; }

        public bool IsSynced => Sync == StateSync.Synced;

        public abstract Type ValueType { get; }

        /// <summary>The value every new projectile starts with.</summary>
        public abstract object InitialValue { get; }

        private protected StateSlot(string key, StateSync sync)
        {
            if (!Parameter.IsValidKey(key))
                throw new ArgumentException($"State slot key \"{key}\" must be a C#-style identifier (letters, digits, '_', not starting with a digit).", nameof(key));

            Key = key;
            Sync = sync;
        }

        /// <summary>
        /// The value types a slot can hold: the generated code declares, initializes and (when synced) writes and reads
        /// each of them (CodeGeneration.GeneratedStateFields). Add a type there before allowing it here.
        /// </summary>
        public static bool IsSupportedType(Type type) =>
            type == typeof(int) || type == typeof(float) || type == typeof(bool) || type == typeof(Vector2);

        /// <summary>Writes the slot's initial value for <paramref name="owner"/> on <paramref name="projectile"/> (a repeating block's new cycle).</summary>
        public abstract void ResetIn(Behavior.IBehaviorProjectile projectile, IStateOwner owner);
    }

    /// <summary>A slot holding a <typeparamref name="T"/> (int, float, bool or Vector2, see <see cref="StateSlot.IsSupportedType"/>).</summary>
    public sealed class StateSlot<T> : StateSlot where T : struct
    {
        public T Initial { get; }

        public override Type ValueType => typeof(T);

        public override object InitialValue => Initial;

        public StateSlot(string key, T initial = default, StateSync sync = StateSync.Local)
            : base(key, sync)
        {
            if (!IsSupportedType(typeof(T)))
                throw new ArgumentException($"State slot \"{key}\": {typeof(T).Name} is not a supported state type (int, float, bool, Vector2).", nameof(T));

            Initial = initial;
        }

        public override void ResetIn(Behavior.IBehaviorProjectile projectile, IStateOwner owner) => projectile.SetState(owner, this, Initial);
    }
}
