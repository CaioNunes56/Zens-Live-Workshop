using Microsoft.Xna.Framework.Input;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Whether one of our text fields (<see cref="TextInputBox"/>) is taking keyboard input, so the UI hosts' own keys
    /// (Escape: close the menu workshop, cancel the top popup in the arena) leave it alone. A field claims the focus in
    /// every UI update while it is typing (<see cref="Claim"/>); the host calls <see cref="BeginUpdate"/> right before its
    /// key checks and UI update. A field that leaves the UI tree while typing (e.g. the panel is switched) simply stops
    /// claiming, so the flag can never get stuck. See the ui-text-input pattern (DRAFT).
    /// </summary>
    internal static class TextInputFocus
    {
        private const Keys EscapeKey = Keys.Escape;

        /// <summary>The field that claimed the focus during the current UI update, or null.</summary>
        private static object _claimedBy;
        /// <summary>A field was typing during the last UI update.</summary>
        private static bool _typingLastUpdate;
        /// <summary>The Escape that ended typing is still held: the menu host checks the key level, not its press.</summary>
        private static bool _escapeHeldAfterTyping;

        /// <summary>A field took keyboard input during the last UI update.</summary>
        public static bool IsTyping => _typingLastUpdate;

        /// <summary>
        /// True while a field is typing, and until the Escape key that ended the typing is released: the host's own
        /// Escape action must not run then (Escape while typing only cancels the typing).
        /// </summary>
        public static bool BlocksEscape => _typingLastUpdate || _escapeHeldAfterTyping;

        /// <summary>Called by a typing field from its Update, every UI update while it takes input.</summary>
        public static void Claim(object field)
        {
            _claimedBy = field;
        }

        /// <summary>
        /// Called by each UI host once per UI update, before it checks its keys and updates its UI: moves this update's
        /// claim into <see cref="IsTyping"/>.
        /// </summary>
        public static void BeginUpdate()
        {
            bool wasTyping = _typingLastUpdate;
            _typingLastUpdate = _claimedBy != null;
            _claimedBy = null;

            bool escapeDown = Keyboard.GetState().IsKeyDown(EscapeKey);
            if (wasTyping && !_typingLastUpdate && escapeDown)
                _escapeHeldAfterTyping = true;
            if (!escapeDown)
                _escapeHeldAfterTyping = false;
        }
    }
}
