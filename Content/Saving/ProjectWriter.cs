using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// <see cref="ProjectState"/> -> the project JSON (format in Plans/ProjectSaveLoad.md, pattern project-save-load).
    /// <see cref="WriteContent"/> is everything the user made, without the parts that change on every save (savedAt, the
    /// mod version, the files section): the same project always gives the same content, which is how ProjectSession
    /// tells "changed since the last save". <see cref="Compose"/> adds those parts for the file. The one serializer:
    /// the network will send the same JObject later (ARCHITECTURE_REVIEW decision 5).
    /// </summary>
    internal static class ProjectWriter
    {
        /// <summary>The ids of the one item and the one projectile (lists from day one: tabs and several projectiles later).</summary>
        public const int FirstDefinitionId = 1;

        public static JObject WriteContent(ProjectState state, FileIdTable files)
        {
            IReadOnlyDictionary<AutomationCurve, int> ranks = LaneRanks(state);

            JObject item = new JObject
            {
                [ProjectKeys.Id] = new JValue((long)FirstDefinitionId),
                [ProjectKeys.Stats] = SettingsCodec.Write(state.Weapon.Settings, ranks, files),
            };

            ProjectileSprite sprite = new ProjectileSprite(state.SpritePath, state.SpriteCut, state.SpriteFacing, state.CenterOfMass, state.Hitbox);
            JObject projectile = new JObject
            {
                [ProjectKeys.Id] = new JValue((long)FirstDefinitionId),
                [ProjectKeys.Stats] = SettingsCodec.Write(state.Stats.Settings, ranks, files),
                [ProjectKeys.Motion] = SettingsCodec.Write(state.Motion.Settings, ranks, files),
                [ProjectKeys.Sprite] = SpriteCodec.Write(sprite, files),
                [ProjectKeys.FrameTicks] = new JValue((long)state.FrameTicks),
                [ProjectKeys.Physics] = new JValue(state.Physics.ToString()),
                [ProjectKeys.Graph] = WriteGraph(state.Graph, ranks, files),
            };

            return new JObject
            {
                [ProjectKeys.Id] = new JValue(state.ProjectId),
                [ProjectKeys.Name] = new JValue(state.Name),
                [ProjectKeys.WeaponClass] = new JValue(state.WeaponClass.ToString()),
                [ProjectKeys.ExportFolder] = state.ExportFolder != null ? new JValue(state.ExportFolder) : JValue.CreateNull(),
                [ProjectKeys.Items] = new JArray(item),
                [ProjectKeys.Projectiles] = new JArray(projectile),
                [ProjectKeys.Stage] = new JObject
                {
                    [ProjectKeys.PlayerPosition] = new JValue(state.PlayerPosition.ToString()),
                    [ProjectKeys.Aim] = ProjectJson.Vector(state.Aim),
                    [ProjectKeys.AutoSwing] = new JValue(state.AutoSwing),
                },
            };
        }

        /// <summary>The file: format and versions first, then <paramref name="content"/> with the files section after the export folder.</summary>
        public static JObject Compose(JObject content, JObject files, string modVersion, DateTime savedAtUtc)
        {
            JObject root = new JObject
            {
                [ProjectKeys.Format] = new JValue(ProjectKeys.FormatName),
                [ProjectKeys.FormatVersion] = new JValue((long)ProjectKeys.CurrentVersion),
                [ProjectKeys.ModVersion] = new JValue(modVersion),
                [ProjectKeys.SavedAt] = new JValue(ProjectJson.SavedAt(savedAtUtc)),
            };
            foreach (JProperty property in content.Properties())
            {
                root[property.Name] = property.Value.DeepClone();
                if (property.Name == ProjectKeys.ExportFolder)
                    root[ProjectKeys.Files] = files ?? new JObject();
            }
            return root;
        }

        private static JObject WriteGraph(BehaviorGraph graph, IReadOnlyDictionary<AutomationCurve, int> ranks, FileIdTable files)
        {
            JArray nodes = new JArray();
            foreach (GraphNode node in graph.Nodes)
            {
                nodes.Add(WriteNode(node, ranks, files));
            }

            JArray links = new JArray();
            foreach (GraphLink link in graph.Links)
            {
                JObject saved = new JObject
                {
                    [ProjectKeys.Id] = new JValue((long)link.Id),
                    [ProjectKeys.From] = new JValue((long)link.From.Id),
                    [ProjectKeys.Pin] = new JValue((long)link.FromPin),
                    [ProjectKeys.To] = new JValue((long)link.To.Id),
                };
                if (link.Limit != null)
                    saved[ProjectKeys.Limit] = SettingsCodec.Write(link.Limit.Settings, ranks, files);
                if (link.Repeat != null)
                    saved[ProjectKeys.Repeat] = SettingsCodec.Write(link.Repeat.Settings, ranks, files);
                if (link.Bundle != null)
                    saved[ProjectKeys.Bundle] = new JValue((long)link.Bundle.Id);
                links.Add(saved);
            }

            JArray bundles = new JArray();
            foreach (TimelineBundle bundle in graph.Bundles)
            {
                bundles.Add(new JObject
                {
                    [ProjectKeys.Id] = new JValue((long)bundle.Id),
                    [ProjectKeys.Name] = new JValue(bundle.Name),
                    [ProjectKeys.Start] = new JValue(bundle.StartTime),
                    [ProjectKeys.Color] = new JValue((long)bundle.ColorIndex),
                    [ProjectKeys.Repeat] = SettingsCodec.Write(bundle.Repeat.Settings, ranks, files),
                });
            }

            return new JObject
            {
                [ProjectKeys.NextId] = new JValue((long)graph.NextId),
                [ProjectKeys.NextBundleColor] = new JValue((long)graph.NextBundleColor),
                [ProjectKeys.Nodes] = nodes,
                [ProjectKeys.Links] = links,
                [ProjectKeys.Bundles] = bundles,
            };
        }

        private static JObject WriteNode(GraphNode node, IReadOnlyDictionary<AutomationCurve, int> ranks, FileIdTable files)
        {
            JObject saved = new JObject { [ProjectKeys.Id] = new JValue((long)node.Id) };
            switch (node)
            {
                case EventNode eventNode:
                    saved[ProjectKeys.Kind] = ProjectKeys.KindEvent;
                    saved[ProjectKeys.Event] = eventNode.EventType.ToString();
                    break;

                case ActionNode actionNode:
                    ActionBlock block = actionNode.Action;
                    saved[ProjectKeys.Kind] = ProjectKeys.KindAction;
                    saved[ProjectKeys.Block] = block.Key;
                    saved[ProjectKeys.Start] = new JValue(block.StartTime);
                    if (block is TimedActionBlock timed)
                        saved[ProjectKeys.Duration] = new JValue(timed.Duration);
                    saved[ProjectKeys.Color] = ProjectJson.Color(block.DisplayColor);
                    saved[ProjectKeys.Settings] = SettingsCodec.Write(block.Settings, ranks, files);
                    break;

                case FlowNode flowNode:
                    saved[ProjectKeys.Kind] = flowNode.GetType().Name;
                    saved[ProjectKeys.Settings] = SettingsCodec.Write(flowNode.Settings, ranks, files);
                    if (flowNode is BranchNode branch)
                    {
                        JObject conditions = new JObject();
                        foreach (var condition in branch.ConditionInstances)
                        {
                            conditions[condition.Key] = SettingsCodec.Write(condition.Settings, ranks, files);
                        }
                        saved[ProjectKeys.Conditions] = conditions;
                    }
                    break;
            }
            if (node.CanvasPosition is Microsoft.Xna.Framework.Vector2 position)
                saved[ProjectKeys.Canvas] = ProjectJson.Vector(position);
            return saved;
        }

        /// <summary>Every lane of the project with its place in the lanes list (AutomationCurve.Order sorted: 0, 1, 2...).</summary>
        private static IReadOnlyDictionary<AutomationCurve, int> LaneRanks(ProjectState state)
        {
            List<AutomationCurve> curves = AllSettings(state).SelectMany(set => set.Automations.Select(lane => lane.Curve)).ToList();
            Dictionary<AutomationCurve, int> ranks = new Dictionary<AutomationCurve, int>();
            int rank = 0;
            foreach (AutomationCurve curve in curves.OrderBy(curve => curve.Order))
            {
                ranks[curve] = rank++;
            }
            return ranks;
        }

        /// <summary>Every ParameterSet the project holds.</summary>
        private static IEnumerable<ParameterSet> AllSettings(ProjectState state)
        {
            yield return state.Weapon.Settings;
            yield return state.Stats.Settings;
            yield return state.Motion.Settings;
            foreach (GraphNode node in state.Graph.Nodes)
            {
                if (node is ActionNode actionNode)
                    yield return actionNode.Action.Settings;
                if (node is FlowNode flowNode)
                    yield return flowNode.Settings;
                if (node is BranchNode branch)
                {
                    foreach (var condition in branch.ConditionInstances)
                    {
                        yield return condition.Settings;
                    }
                }
            }
            foreach (GraphLink link in state.Graph.Links)
            {
                if (link.Limit != null)
                    yield return link.Limit.Settings;
                if (link.Repeat != null)
                    yield return link.Repeat.Settings;
            }
            foreach (TimelineBundle bundle in state.Graph.Bundles)
            {
                yield return bundle.Repeat.Settings;
            }
        }
    }
}
