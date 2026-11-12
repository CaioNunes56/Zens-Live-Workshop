using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.BlockPicker
{
    /// <summary>
    /// The Behaviour panel's left column: the action blocks under expandable group headers (Motion, Collision,
    /// Appearance, Audio: <see cref="BlockGroup"/>, only the groups that have blocks). An accordion: exactly one group
    /// is open, showing its blocks (<see cref="ActionBlockPicker"/>) under its header; clicking another header opens
    /// that one instead, clicking the open one does nothing. Built as a <see cref="StackPanel"/> whose one filling child
    /// is the open group's grid, so the grid takes the height the headers leave (pattern ui-accordion.md).
    /// The group opened last is remembered while the game runs: the panel is recreated on every tab switch.
    /// </summary>
    internal class BlockGroupPicker : UIElement
    {
        /// <summary>The group opened last, in any picker (null until one was opened: the first group in use is then shown).</summary>
        private static BlockGroup? _lastOpenGroup;

        private readonly StackPanel _sections;
        private readonly IReadOnlyList<BlockGroup> _groups;
        private BlockGroup _openGroup;

        /// <summary>A block button was clicked: a fresh instance of its block, not added to anything yet.</summary>
        public event Action<ActionBlock> BlockPicked;

        /// <summary>The column's width: three block buttons, their grid's scrollbar and the panel's padding.</summary>
        public static float ColumnWidth =>
            ActionBlockPicker.WidthForColumns(BehaviourPanelLayout.PickerColumns) + (2f * BehaviourPanelLayout.PickerPanelPadding);

        public BlockGroupPicker()
        {
            _groups = ActionBlockLoader.GroupsInUse();

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithPadding(BehaviourPanelLayout.PickerPanelPadding);

            _sections = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());
            _sections.ChildGap = BehaviourPanelLayout.GroupGap;
            background.Append(_sections);
            Append(background);

            if (_groups.Count == 0)
                return;

            _openGroup = _lastOpenGroup.HasValue && Contains(_lastOpenGroup.Value) ? _lastOpenGroup.Value : _groups[0];
            BuildSections();
        }

        private bool Contains(BlockGroup group)
        {
            foreach (BlockGroup candidate in _groups)
            {
                if (candidate == group)
                    return true;
            }
            return false;
        }

        private void Open(BlockGroup group)
        {
            if (group == _openGroup)
                return;

            _openGroup = group;
            _lastOpenGroup = group;

            // The clicked header is one of the elements being replaced: rebuild after the UI update, never while its
            // own click is still being handled (as ParameterEditor does).
            DeferredUIActions.Enqueue(() =>
            {
                BuildSections();
                _sections.Activate();
                _sections.Recalculate();
            });
        }

        /// <summary>One header per group, and the open group's blocks right under its header as the stack's filling child.</summary>
        private void BuildSections()
        {
            _sections.Clear();

            foreach (BlockGroup group in _groups)
            {
                BlockGroup headerGroup = group;
                GroupHeader header = new GroupHeader(group).WithWidth(Dim.Fill());
                header.Selected = group == _openGroup;
                header.OnLeftClick += (evt, element) => Open(headerGroup);
                _sections.InsertChild(header);

                if (group != _openGroup)
                    continue;

                ActionBlockPicker blocks = new ActionBlockPicker(group).WithWidth(Dim.Fill());
                blocks.BlockPicked += block => BlockPicked?.Invoke(block);
                _sections.InsertFillingChild(blocks);
            }
        }

        /// <summary>A group's header button; hovering it says what the group's blocks do.</summary>
        private sealed class GroupHeader : LabeledButton
        {
            private readonly string _description;

            public GroupHeader(BlockGroup group)
                : base(BlockGroupInfo.Label(group), 0f, BehaviourPanelLayout.GroupHeaderHeight, BehaviourPanelLayout.GroupHeaderTextScale)
            {
                _description = BlockGroupInfo.Description(group);
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                base.DrawSelf(spriteBatch);
                if (IsMouseHovering)
                    Main.instance.MouseText(_description);
            }
        }
    }
}
