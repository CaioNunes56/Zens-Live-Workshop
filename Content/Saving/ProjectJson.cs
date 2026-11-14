using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Globalization;
using System.IO;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// The JSON side of the project file (Newtonsoft.Json, shipped with tModLoader): parsing and writing text, and the
    /// small value shapes (numbers, vectors, colours, int pairs). Culture-invariant everywhere: Newtonsoft writes floats
    /// as the shortest text that reads back as the same float ("0.1", "-1.5707964", "1E-07") whatever the user's culture
    /// (checked headless under pt-BR, Plans/ProjectSaveLoad.md step 3). Dates are never parsed (savedAt stays a string).
    /// </summary>
    internal static class ProjectJson
    {
        /// <summary>savedAt's text form (UTC).</summary>
        public const string SavedAtFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

        /// <summary>The project file's text: indented, the same text for the same project.</summary>
        public static string ToText(JObject root) => root.ToString(Formatting.Indented);

        /// <summary>Parses a project file; false with the parser's message (it names the line) when it isn't JSON or isn't an object.</summary>
        public static bool TryParse(string text, out JObject root, out string error)
        {
            root = null;
            error = null;
            try
            {
                using JsonTextReader reader = new JsonTextReader(new StringReader(text ?? string.Empty))
                {
                    DateParseHandling = DateParseHandling.None,
                    FloatParseHandling = FloatParseHandling.Double,
                };
                JToken token = JToken.ReadFrom(reader);
                root = token as JObject;
                if (root == null)
                    error = "it doesn't hold a project";
                return root != null;
            }
            catch (JsonException exception)
            {
                error = exception.Message;
                return false;
            }
        }

        public static string SavedAt(DateTime utc) => utc.ToString(SavedAtFormat, CultureInfo.InvariantCulture);

        // ---------------------------------------------------------------- reading values (never throw)

        public static bool TryFloat(JToken token, out float value)
        {
            value = 0f;
            if (token is JValue { Type: JTokenType.Float or JTokenType.Integer } number)
            {
                double raw = Convert.ToDouble(number.Value, CultureInfo.InvariantCulture);
                value = (float)raw;
                return float.IsFinite(value);
            }
            return false;
        }

        public static bool TryInt(JToken token, out int value)
        {
            value = 0;
            if (token is JValue { Type: JTokenType.Integer } number)
            {
                long raw = Convert.ToInt64(number.Value, CultureInfo.InvariantCulture);
                if (raw >= int.MinValue && raw <= int.MaxValue)
                {
                    value = (int)raw;
                    return true;
                }
            }
            return false;
        }

        public static bool TryBool(JToken token, out bool value)
        {
            value = false;
            if (token is JValue { Type: JTokenType.Boolean } flag)
            {
                value = (bool)flag.Value;
                return true;
            }
            return false;
        }

        public static string String(JToken token) => token is JValue { Type: JTokenType.String } text ? (string)text.Value : null;

        public static float Float(JToken token, float fallback) => TryFloat(token, out float value) ? value : fallback;

        public static int Int(JToken token, int fallback) => TryInt(token, out int value) ? value : fallback;

        public static bool Bool(JToken token, bool fallback) => TryBool(token, out bool value) ? value : fallback;

        public static bool TryEnum<TEnum>(JToken token, out TEnum value) where TEnum : struct, Enum
        {
            value = default;
            string name = String(token);
            return name != null && Enum.TryParse(name, ignoreCase: false, out value) && Enum.IsDefined(value);
        }

        // ---------------------------------------------------------------- shapes

        public static JObject Vector(Vector2 vector) => new JObject
        {
            [ProjectKeys.X] = new JValue(vector.X),
            [ProjectKeys.Y] = new JValue(vector.Y),
        };

        public static bool TryVector(JToken token, out Vector2 vector)
        {
            vector = Vector2.Zero;
            if (token is JObject shape && TryFloat(shape[ProjectKeys.X], out float x) && TryFloat(shape[ProjectKeys.Y], out float y))
            {
                vector = new Vector2(x, y);
                return true;
            }
            return false;
        }

        public static JArray Pair(int first, int second) => new JArray(new JValue((long)first), new JValue((long)second));

        public static bool TryPair(JToken token, out int first, out int second)
        {
            first = 0;
            second = 0;
            return token is JArray { Count: 2 } pair && TryInt(pair[0], out first) && TryInt(pair[1], out second);
        }

        /// <summary>"#RRGGBBAA".</summary>
        public static JValue Color(Color color) => new JValue(string.Create(CultureInfo.InvariantCulture, $"#{color.R:X2}{color.G:X2}{color.B:X2}{color.A:X2}"));

        public static bool TryColor(JToken token, out Color color)
        {
            color = default;
            string text = String(token);
            const int HexDigits = 8;
            if (text == null || text.Length != HexDigits + 1 || text[0] != '#'
                || !uint.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgba))
                return false;

            color = new Color((int)((rgba >> 24) & 0xFF), (int)((rgba >> 16) & 0xFF), (int)((rgba >> 8) & 0xFF), (int)(rgba & 0xFF));
            return true;
        }
    }
}
