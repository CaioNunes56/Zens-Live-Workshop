using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// One <see cref="ParameterSet"/> as <c>{ "values": { key: value }, "automation": { key: { "rank", "points" } } }</c>,
    /// generic over the parameter's value type, so no block, node or stat has save code of its own
    /// (Plans/ProjectSaveLoad.md). Values: bool, int, float, string as JSON values; an enum by member name; a
    /// ChoiceParameter by its key; two custom types: a <see cref="ProjectileSprite"/> (<see cref="SpriteCodec"/>) and a
    /// file path (<see cref="CustomParameter{T}.HoldsFilePath"/>, a file id). Every value is written, defaults included
    /// (so a later default change never changes a saved weapon), in declaration order. Reading goes through
    /// <see cref="ParameterSet.TrySetValue(Parameter, object, out string)"/>: the parameter's own conversion and range
    /// rules; unknown keys and refused values are reported and leave the default.
    /// </summary>
    internal static class SettingsCodec
    {
        public static JObject Write(ParameterSet set, IReadOnlyDictionary<AutomationCurve, int> laneRanks, FileIdTable files)
        {
            JObject values = new JObject();
            foreach (Parameter parameter in set.Parameters)
            {
                if (TryWriteValue(parameter, set.GetBaseValue(parameter), files, out JToken token))
                    values[parameter.Key] = token;
            }

            JObject result = new JObject { [ProjectKeys.Values] = values };
            JObject automation = null;
            foreach ((Parameter parameter, AutomationCurve curve) in set.Automations)
            {
                automation ??= new JObject();
                automation[parameter.Key] = WriteLane(curve, laneRanks.TryGetValue(curve, out int rank) ? rank : 0);
            }
            if (automation != null)
                result[ProjectKeys.Automation] = automation;
            return result;
        }

        private static JObject WriteLane(AutomationCurve curve, int rank)
        {
            JArray points = new JArray();
            for (int i = 0; i < AutomationCurve.PointCount; i++)
            {
                points.Add(new JArray(new JValue(curve.TimeOf(i)), new JValue(curve.LevelOf(i))));
            }
            return new JObject
            {
                [ProjectKeys.Rank] = new JValue((long)rank),
                [ProjectKeys.Points] = points,
            };
        }

        private static bool TryWriteValue(Parameter parameter, object value, FileIdTable files, out JToken token)
        {
            token = null;
            switch (parameter)
            {
                case CustomParameter<ProjectileSprite>:
                    token = value is ProjectileSprite sprite ? SpriteCodec.Write(sprite, files) : JValue.CreateNull();
                    return true;
                case CustomParameter<string> { HoldsFilePath: true }:
                    string id = files.IdFor(value as string);
                    token = id != null ? new JValue(id) : JValue.CreateNull();
                    return true;
            }
            if (IsCustom(parameter) && parameter.ValueType != typeof(string))
                return false;   // a custom type without a codec: not saved (none today; add one here when a block needs it)

            token = value switch
            {
                null => JValue.CreateNull(),
                bool flag => new JValue(flag),
                int number => new JValue((long)number),
                float number => new JValue(number),
                string text => new JValue(text),
                Enum member => new JValue(member.ToString()),
                _ => null,
            };
            return token != null;
        }

        private static bool IsCustom(Parameter parameter)
        {
            for (Type type = parameter.GetType(); type != null; type = type.BaseType)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(CustomParameter<>))
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- reading

        /// <summary>Reads <paramref name="saved"/> into <paramref name="set"/>; <paramref name="owner"/> names the owner in report lines ("Speed Block #2").</summary>
        public static void Read(ParameterSet set, JToken saved, ReadContext context, string owner)
        {
            if (saved is not JObject settings)
                return;

            if (settings[ProjectKeys.Values] is JObject values)
            {
                foreach (JProperty property in values.Properties())
                {
                    if (!set.TryFind(property.Name, out Parameter parameter))
                    {
                        context.Report.Add($"{owner}: skipped the setting \"{property.Name}\" (this version of the mod doesn't have it).");
                        continue;
                    }
                    ReadValue(set, parameter, property.Value, context, owner);
                }
            }

            if (settings[ProjectKeys.Automation] is JObject automation)
            {
                foreach (JProperty property in automation.Properties())
                {
                    if (!set.TryFind(property.Name, out Parameter parameter) || !parameter.Automatable)
                    {
                        context.Report.Add($"{owner}: skipped the automation lane of \"{property.Name}\" (this version can't automate it).");
                        continue;
                    }
                    if (!TryReadLane(property.Value, out int rank, out float[] times, out float[] levels))
                    {
                        context.Report.Add($"{owner}: skipped a damaged automation lane (\"{property.Name}\").");
                        continue;
                    }
                    context.AddLane(set, parameter, rank, times, levels);
                }
            }
        }

        private static void ReadValue(ParameterSet set, Parameter parameter, JToken token, ReadContext context, string owner)
        {
            object value;
            switch (parameter)
            {
                case CustomParameter<ProjectileSprite>:
                    value = token is JObject sprite ? SpriteCodec.Read(sprite, context, owner, keepMissingFile: false) : null;
                    break;
                case CustomParameter<string> { HoldsFilePath: true }:
                    string id = ProjectJson.String(token);
                    value = context.Files.TryGet(id, out string path) ? path : null;
                    if (id != null && value == null)
                        context.Report.Add($"{owner}: {context.Files.NameOf(id)} can't be found, so it is unset (choose another).");
                    break;
                default:
                    if (token is not JValue raw)
                    {
                        context.Report.Add($"{owner}: the setting \"{parameter.Key}\" was damaged, it is back to its default.");
                        return;
                    }
                    value = raw.Value;
                    break;
            }

            if (!set.TrySetValue(parameter, value, out _))
            {
                context.Report.Add($"{owner}: the setting \"{parameter.Key}\" had a value it can't take, it is back to its default.");
                return;
            }
            if (parameter is ChoiceParameter && value is string chosen && !Equals(set.GetBaseValue(parameter), chosen))
                context.Report.Add($"{owner}: \"{chosen}\" isn't in this version of the mod, \"{set.GetBaseValue(parameter)}\" is used instead.");
        }

        private static bool TryReadLane(JToken token, out int rank, out float[] times, out float[] levels)
        {
            rank = 0;
            times = new float[AutomationCurve.PointCount];
            levels = new float[AutomationCurve.PointCount];
            if (token is not JObject lane || !ProjectJson.TryInt(lane[ProjectKeys.Rank], out rank)
                || lane[ProjectKeys.Points] is not JArray { Count: AutomationCurve.PointCount } points)
                return false;

            for (int i = 0; i < AutomationCurve.PointCount; i++)
            {
                if (points[i] is not JArray { Count: 2 } point || !ProjectJson.TryFloat(point[0], out times[i]) || !ProjectJson.TryFloat(point[1], out levels[i]))
                    return false;
            }
            return true;
        }
    }
}
