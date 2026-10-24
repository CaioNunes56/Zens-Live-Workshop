namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>An on/off setting, shown as a checkbox.</summary>
    public class BoolParameter : Parameter<bool>
    {
        public BoolParameter(string key, string label, bool defaultValue)
            : base(key, label, defaultValue)
        {
        }

        public override bool Normalize(bool value) => value;

        /// <summary>Also accepts the text "true" / "false" (any case).</summary>
        protected override bool TryConvert(object value, out bool converted, out string error)
        {
            if (value is string text && bool.TryParse(text, out converted))
            {
                error = null;
                return true;
            }
            return base.TryConvert(value, out converted, out error);
        }
    }
}
