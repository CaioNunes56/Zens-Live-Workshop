namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>
    /// A value with no standard control (e.g. TransformBlock's sprite): the owner builds its UI itself, the parameter
    /// still gives it a key, a default and copying with the rest. Store immutable values only: clones share them.
    /// </summary>
    public class CustomParameter<T> : Parameter<T>
    {
        public CustomParameter(string key, string label, T defaultValue)
            : base(key, label, defaultValue)
        {
        }

        /// <summary>
        /// For a string parameter: the value is the full path of a user file (the Sound Block's file), so saving a project
        /// copies that file into it and opening finds it again (Saving.ProjectFiles), instead of storing it as text.
        /// </summary>
        public bool HoldsFilePath { get; init; }

        public override T Normalize(T value) => value;
    }
}
