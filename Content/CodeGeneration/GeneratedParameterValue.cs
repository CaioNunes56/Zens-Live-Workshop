using System;
using System.Globalization;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// THE one place a parameter's value is written into generated code (Plans/AutomationTracks.md). Not automated (or
    /// outside a generation session): exactly the literal the caller used to write, so a projectile without automation
    /// exports byte-identical code. Automated: the lane's helper call at the hook's age
    /// (<see cref="GeneratedAutomation.Call"/>), optionally inside the caller's formula for a derived value (degrees to
    /// radians, seconds to ticks...), which must do the same float operations as the previewer's property.
    /// Every block's generated code, the motion constants and the per-projectile stats go through here.
    /// </summary>
    internal static class GeneratedParameterValue
    {
        /// <summary>Shown in generated comments instead of a number when the value follows a lane.</summary>
        public const string AutomatedComment = "automated";

        /// <summary>Whether <paramref name="parameter"/>'s value is written as an automation call in the file being generated.</summary>
        public static bool IsAutomated(ParameterSet settings, Parameter parameter) =>
            GeneratedAutomation.Current != null && settings.IsAutomated(parameter);

        /// <summary>
        /// <paramref name="literal"/> (what the caller wrote before automation) when not automated; otherwise the lane's
        /// call, passed through <paramref name="derived"/> (the C# twin of how the caller derives its value) when given.
        /// </summary>
        public static string Value(ParameterSet settings, Parameter parameter, string literal, Func<string, string> derived = null)
        {
            if (!IsAutomated(settings, parameter))
                return literal;

            string call = GeneratedAutomation.Current.Call(settings, parameter);
            return derived != null ? derived(call) : call;
        }

        /// <summary>A float parameter: its <see cref="GeneratedCodeFormat.Float"/> literal, or the lane's call.</summary>
        public static string Float(ParameterSet settings, FloatParameter parameter) =>
            Value(settings, parameter, GeneratedCodeFormat.Float(settings.GetBase(parameter)));

        /// <summary>An int parameter: its invariant literal, or the lane's call.</summary>
        public static string Int(ParameterSet settings, IntParameter parameter) =>
            Value(settings, parameter, settings.GetBase(parameter).ToString(CultureInfo.InvariantCulture));

        // --- Derived-value formulas (the generated twins of the C# rules, same float operations) ---

        /// <summary>TickRule.RoundedTicks of a seconds expression: <c>(int)MathF.Round(seconds * 60)</c>.</summary>
        public static string RoundedTicks(string seconds) =>
            $"(int)MathF.Round({seconds} * {TickRule.TicksPerSecond.ToString(CultureInfo.InvariantCulture)})";

        /// <summary>TickRule.WaitTicks of a seconds expression: <c>Math.Max(1, (int)MathF.Round(seconds * 60))</c>.</summary>
        public static string WaitTicks(string seconds) => $"Math.Max(1, {RoundedTicks(seconds)})";

        /// <summary>
        /// DirectionParameter.ToScreenVector with an automated length: <c>new Vector2(MathF.Round(cos * length, d), -MathF.Round(sin * length, d))</c>
        /// (each component rounded, then flipped to Y down; the cosine and sine of the fixed direction as literals).
        /// </summary>
        public static string ScreenVector(DirectionParameter direction, float radians, string length)
        {
            string decimals = direction.VectorDecimals.ToString(CultureInfo.InvariantCulture);
            string cos = GeneratedCodeFormat.Float(MathF.Cos(radians));
            string sin = GeneratedCodeFormat.Float(MathF.Sin(radians));
            return $"new Vector2(MathF.Round({cos} * {length}, {decimals}), -MathF.Round({sin} * {length}, {decimals}))";
        }

        /// <summary>For comments: <paramref name="literal"/>, or "automated".</summary>
        public static string Comment(ParameterSet settings, Parameter parameter, string literal) =>
            IsAutomated(settings, parameter) ? AutomatedComment : literal;
    }
}
