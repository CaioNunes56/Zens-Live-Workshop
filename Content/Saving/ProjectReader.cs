using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Conditions;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>What <see cref="ProjectReader.TryRead"/> gives back.</summary>
    internal sealed class ProjectReadResult
    {
        public ProjectState State { get; init; }

        public LoadReport Report { get; init; }

        /// <summary>The file was written by a newer version of the mod (decision 4: it opens as a copy).</summary>
        public bool IsFromNewerVersion { get; init; }

        /// <summary>For each file the workshop now uses from the project's copy: the original path (kept in the next save).</summary>
        public IReadOnlyDictionary<string, string> OriginalsOfCopies { get; init; }
    }

    /// <summary>
    /// The project JSON -> a <see cref="ProjectState"/> (Plans/ProjectSaveLoad.md). Never throws on content: each section
    /// is read on its own and whatever can't be read is skipped and described in the <see cref="LoadReport"/> (that part
    /// keeps its default). Only a file that isn't a project at all (wrong format, no version) fails, leaving the workshop
    /// untouched. Blocks and conditions are found by key (ActionBlockLoader.TryCreate, BehaviorConditionLoader); the graph
    /// is rebuilt by BehaviorGraph.Restore, which checks every link.
    /// </summary>
    internal static class ProjectReader
    {
        /// <summary>Flow node kinds by class name (never rename them without a migration step).</summary>
        private static readonly Dictionary<string, Func<FlowNode>> FlowNodeKinds = new(StringComparer.Ordinal)
        {
            [nameof(DelayNode)] = () => new DelayNode(),
            [nameof(BranchNode)] = () => new BranchNode(),
            [nameof(RepeatNode)] = () => new RepeatNode(),
        };

        private const string NotAProject = "it isn't a Zen's Live Workshop project";
        private const string NoVersion = "it has no format version";

        public static bool TryRead(JObject root, string projectFolder, out ProjectReadResult result, out string error)
        {
            result = null;
            if (ProjectJson.String(root[ProjectKeys.Format]) != ProjectKeys.FormatName)
            {
                error = NotAProject;
                return false;
            }
            if (!ProjectJson.TryInt(root[ProjectKeys.FormatVersion], out int version) || version < ProjectMigrations.FirstVersion)
            {
                error = NoVersion;
                return false;
            }

            error = null;
            LoadReport report = new LoadReport();
            bool newer = version > ProjectKeys.CurrentVersion;
            if (newer)
                report.Add("It was saved by a newer version of Zen's Live Workshop: it opened as a copy (the original is untouched), and what this version doesn't know is skipped.");
            else if (version < ProjectKeys.CurrentVersion)
                root = ProjectMigrations.Migrate(root, version);

            FileResolver files = new FileResolver();
            ProjectFiles.Resolve(root[ProjectKeys.Files] as JObject, projectFolder, files, report);
            ReadContext context = new ReadContext(report, files);

            ProjectState state = new ProjectState { ProjectId = ProjectJson.String(root[ProjectKeys.Id]) ?? ProjectState.NewId() };
            Section(report, "weapon class", () =>
            {
                if (ProjectJson.TryEnum(root[ProjectKeys.WeaponClass], out SupportedWeaponClass weaponClass))
                    state.WeaponClass = weaponClass;
                else
                    report.Add($"The weapon class \"{ProjectJson.String(root[ProjectKeys.WeaponClass])}\" isn't in this version: it is {state.WeaponClass} now.");
            });
            state.ExportFolder = ProjectJson.String(root[ProjectKeys.ExportFolder]);
            if (!string.IsNullOrEmpty(state.ExportFolder) && !System.IO.Directory.Exists(state.ExportFolder))
                report.Add($"The export folder {state.ExportFolder} doesn't exist any more: choose another with the export folder button (Export would make it again).");

            JObject item = (root[ProjectKeys.Items] as JArray)?.Count > 0 ? root[ProjectKeys.Items][0] as JObject : null;
            Section(report, "weapon's stats", () => SettingsCodec.Read(state.Weapon.Settings, item?[ProjectKeys.Stats], context, "Weapon"));

            JObject projectile = (root[ProjectKeys.Projectiles] as JArray)?.Count > 0 ? root[ProjectKeys.Projectiles][0] as JObject : null;
            if (projectile != null)
            {
                Section(report, "projectile's stats", () => SettingsCodec.Read(state.Stats.Settings, projectile[ProjectKeys.Stats], context, "Projectile"));
                Section(report, "motion settings", () => SettingsCodec.Read(state.Motion.Settings, projectile[ProjectKeys.Motion], context, "Motion"));
                Section(report, "sprite", () => ReadOwnSprite(state, projectile, context));
                Section(report, "behaviour", () => state.Graph = ReadGraph(projectile[ProjectKeys.Graph] as JObject, context));
            }
            else
            {
                report.Add("The file has no projectile: it opened with a new one.");
            }

            Section(report, "stage setup", () => ReadStage(state, root[ProjectKeys.Stage] as JObject));
            Section(report, "automation lanes", context.BindLanes);

            Dictionary<string, string> originalsOfCopies = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (root[ProjectKeys.Files] is JObject fileSection)
            {
                foreach (JProperty property in fileSection.Properties())
                {
                    string original = files.OriginalOf(property.Name);
                    if (files.TryGet(property.Name, out string used) && original != null && !string.Equals(used, original, StringComparison.OrdinalIgnoreCase))
                        originalsOfCopies[used] = original;
                }
            }

            result = new ProjectReadResult { State = state, Report = report, IsFromNewerVersion = newer, OriginalsOfCopies = originalsOfCopies };
            return true;
        }

        /// <summary>Runs one section's reading; anything it throws is reported and the section keeps its defaults.</summary>
        private static void Section(LoadReport report, string what, Action read)
        {
            try
            {
                read();
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                report.Add($"Couldn't read the {what} ({exception.Message}): it keeps its defaults.");
            }
        }

        private static void ReadOwnSprite(ProjectState state, JObject projectile, ReadContext context)
        {
            if (projectile[ProjectKeys.Sprite] is JObject saved)
            {
                ProjectileSprite sprite = SpriteCodec.Read(saved, context, "Projectile", keepMissingFile: true);
                state.SpritePath = sprite.TexturePath;
                state.SpriteCut = sprite.Cut;
                state.SpriteFacing = sprite.Facing;
                state.CenterOfMass = sprite.CenterOfMass;
                state.Hitbox = sprite.Hitbox;
            }
            state.FrameTicks = Math.Max(1, ProjectJson.Int(projectile[ProjectKeys.FrameTicks], state.FrameTicks));
            if (ProjectJson.TryEnum(projectile[ProjectKeys.Physics], out ProjectilePhysicsMode physics))
                state.Physics = physics;
        }

        private static void ReadStage(ProjectState state, JObject stage)
        {
            if (stage == null)
                return;
            if (ProjectJson.TryEnum(stage[ProjectKeys.PlayerPosition], out PlayerModelPosition position))
                state.PlayerPosition = position;
            if (ProjectJson.TryVector(stage[ProjectKeys.Aim], out Vector2 aim) && aim != Vector2.Zero)
                state.Aim = aim;
            state.AutoSwing = ProjectJson.Bool(stage[ProjectKeys.AutoSwing], state.AutoSwing);
        }

        // ---------------------------------------------------------------- graph

        private static BehaviorGraph ReadGraph(JObject saved, ReadContext context)
        {
            BehaviorGraph graph = new BehaviorGraph();
            if (saved == null)
                return graph;

            List<GraphNode> nodes = new List<GraphNode>();
            Dictionary<int, GraphNode> nodesById = new Dictionary<int, GraphNode>();
            foreach (JToken token in saved[ProjectKeys.Nodes] as JArray ?? new JArray())
            {
                if (token is not JObject node)
                    continue;
                GraphNode read = ReadNode(node, context);
                if (read == null)
                    continue;
                read.Id = ProjectJson.Int(node[ProjectKeys.Id], 0);
                if (ProjectJson.TryVector(node[ProjectKeys.Canvas], out Vector2 position))
                    read.CanvasPosition = position;
                nodes.Add(read);
                nodesById.TryAdd(read.Id, read);
            }

            List<TimelineBundle> bundles = new List<TimelineBundle>();
            Dictionary<int, TimelineBundle> bundlesById = new Dictionary<int, TimelineBundle>();
            foreach (JToken token in saved[ProjectKeys.Bundles] as JArray ?? new JArray())
            {
                if (token is not JObject bundle)
                    continue;
                string name = ProjectJson.String(bundle[ProjectKeys.Name]);
                TimelineRepeat repeat = new TimelineRepeat();
                SettingsCodec.Read(repeat.Settings, bundle[ProjectKeys.Repeat], context, $"Bundle \"{name}\"");
                TimelineBundle read = new TimelineBundle(name, Math.Max(0f, ProjectJson.Float(bundle[ProjectKeys.Start], 0f)), repeat,
                    Math.Max(0, ProjectJson.Int(bundle[ProjectKeys.Color], 0)))
                {
                    Id = ProjectJson.Int(bundle[ProjectKeys.Id], 0),
                };
                bundles.Add(read);
                bundlesById.TryAdd(read.Id, read);
            }

            List<GraphLink> links = new List<GraphLink>();
            foreach (JToken token in saved[ProjectKeys.Links] as JArray ?? new JArray())
            {
                // A link to or from a skipped node is dropped quietly: the node's own line already says what happened.
                if (token is not JObject link
                    || !nodesById.TryGetValue(ProjectJson.Int(link[ProjectKeys.From], 0), out GraphNode from)
                    || !nodesById.TryGetValue(ProjectJson.Int(link[ProjectKeys.To], 0), out GraphNode to))
                    continue;

                TriggerLimit limit = null;
                if (link[ProjectKeys.Limit] is JObject savedLimit)
                {
                    limit = new TriggerLimit();
                    SettingsCodec.Read(limit.Settings, savedLimit, context, "A trigger limit");
                }
                TimelineRepeat repeat = null;
                if (link[ProjectKeys.Repeat] is JObject savedRepeat)
                {
                    repeat = new TimelineRepeat();
                    SettingsCodec.Read(repeat.Settings, savedRepeat, context, "A timeline repeat");
                }
                TimelineBundle bundle = null;
                if (ProjectJson.TryInt(link[ProjectKeys.Bundle], out int bundleId))
                    bundlesById.TryGetValue(bundleId, out bundle);

                links.Add(new GraphLink(from, ProjectJson.Int(link[ProjectKeys.Pin], GraphNode.ThenPin), to, limit)
                {
                    Id = ProjectJson.Int(link[ProjectKeys.Id], 0),
                    Repeat = repeat,
                    Bundle = bundle,
                });
            }

            graph.Restore(nodes, bundles, links, ProjectJson.Int(saved[ProjectKeys.NextId], BehaviorGraph.FirstId),
                ProjectJson.Int(saved[ProjectKeys.NextBundleColor], BehaviorGraph.UnknownBundleColor), context.Report.Add);
            return graph;
        }

        private static GraphNode ReadNode(JObject node, ReadContext context)
        {
            string kind = ProjectJson.String(node[ProjectKeys.Kind]);
            if (kind == ProjectKeys.KindEvent)
            {
                if (ProjectJson.TryEnum(node[ProjectKeys.Event], out GraphEventType eventType))
                    return new EventNode(eventType);
                context.Report.Add($"Skipped the event \"{ProjectJson.String(node[ProjectKeys.Event])}\": this version of the mod doesn't have it.");
                return null;
            }

            if (kind == ProjectKeys.KindAction)
            {
                string key = ProjectJson.String(node[ProjectKeys.Block]);
                if (!ActionBlockLoader.TryCreate(key, out ActionBlock block))
                {
                    context.Report.Add($"Skipped the block \"{key}\": this version of the mod doesn't have it.");
                    return null;
                }
                block.StartTime = Math.Max(0f, ProjectJson.Float(node[ProjectKeys.Start], block.StartTime));
                if (block is TimedActionBlock timed)
                    timed.Duration = Math.Max(0f, ProjectJson.Float(node[ProjectKeys.Duration], timed.Duration));
                if (ProjectJson.TryColor(node[ProjectKeys.Color], out Color color))
                    block.DisplayColor = color;
                SettingsCodec.Read(block.Settings, node[ProjectKeys.Settings], context, block.BlockName);
                return new ActionNode(block);
            }

            if (kind != null && FlowNodeKinds.TryGetValue(kind, out Func<FlowNode> create))
            {
                FlowNode flowNode = create();
                SettingsCodec.Read(flowNode.Settings, node[ProjectKeys.Settings], context, flowNode.DisplayName);
                if (flowNode is BranchNode branch && node[ProjectKeys.Conditions] is JObject conditions)
                {
                    foreach (JProperty property in conditions.Properties())
                    {
                        if (BehaviorConditionLoader.TryGet(property.Name, out _))
                            SettingsCodec.Read(branch.ConditionFor(property.Name).Settings, property.Value, context, branch.DisplayName);
                        else
                            context.Report.Add($"Branch: skipped the condition \"{property.Name}\" (this version of the mod doesn't have it).");
                    }
                }
                return flowNode;
            }

            context.Report.Add($"Skipped a node of the kind \"{kind}\": this version of the mod doesn't have it.");
            return null;
        }
    }
}
