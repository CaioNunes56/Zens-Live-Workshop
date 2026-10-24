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

        public override T Normalize(T value) => value;
    }
}
