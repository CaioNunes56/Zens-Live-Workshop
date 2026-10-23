using System.Globalization;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>Formatting of values written into generated C#.</summary>
    internal static class GeneratedCodeFormat
    {
        /// <summary>
        /// C# float literal with '.' as decimal separator whatever the user's locale (a pt-BR locale would write
        /// "1,5"), shortest form that reads back as the same float, and never "-0".
        /// </summary>
        public static string Float(float value)
        {
            float normalized = value == 0f ? 0f : value;
            return normalized.ToString(CultureInfo.InvariantCulture) + "f";
        }
    }
}
