using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.BlockPicker
{
    /// <summary>
    /// The Behaviour panel's left column: the action blocks under collapsible group headers (Motion, Collision,
    /// Appearance, Audio: <see cref="BlockGroup"/>, only the groups that have blocks). Each header opens or closes its
    /// own group, any number can be open at once; an open group shows its blocks (<see cref="ActionBlockPicker"/>)
    /// right under its header, exactly as tall as its rows of buttons. The headers and grids are the items of one
    /// scrollable list, so the column only scrolls when the open groups don't fit (pattern ui-accordion.md).
    /// Which groups are open is remembered while the game runs: the panel is recreated on every tab switch.
    /// </summary>
    internal class BlockGroupPicker : UIElement
    {
        /// <summary>The groups open in any picker (null until the user toggled one: every group starts open).</summary>
        private static HashSet<BlockGroup> _rememberedOpenGroups;

        private readonly UIList _sections;
        private readonly IReadOnlyList<BlockGroup> _groups;
        private readonly HashSet<BlockGroup> _openGroups;

        /// <summary>A block button was clicked: a fresh instance of its block, not added to anything yet.</summary>
        public event Action<ActionBlock> BlockPicked;

        /// <summary>The column's width: three block buttons, the column's scrollbar and the panel's padding.</summary>
        public static float ColumnWidth =>
            ActionBlockPicker.WidthForColumns(BehaviourPanelLayout.PickerColumns)
            + BehaviourPanelLayout.ScrollbarGap + BehaviourPanelLayout.ScrollbarWidth
            + (2f * BehaviourPanelLayout.PickerPanelPadding);

        public BlockGroupPicker()
        {
            _groups = ActionBlockLoader.GroupsInUse();
            _openGroups = _rememberedOpenGroups != null ? new HashSet<BlockGroup>(_rememberedOpenGroups) : new HashSet<BlockGroup>(_groups);

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithPadding(BehaviourPanelLayout.PickerPanelPadding);

            float scrollbarRoom = BehaviourPanelLayout.ScrollbarWidth + BehaviourPanelLayout.ScrollbarGap;
            _sections = UIFactory.Create<UIList>(Dim.Fill(-scrollbarRoom), Dim.Fill());
            _sections.ListPadding = BehaviourPanelLayout.GroupGap;

            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(BehaviourPanelLayout.ScrollbarWidth), Dim.Fill()).WithHAlign(1f);
            _sections.SetScrollbar(scrollbar);

            background.Append(_sections);
            background.Append(scrollbar);
            Append(background);

            BuildSections();
        }

        private void Toggle(BlockGroup group)
        {
            if (!_openGroups.Remove(group))
                _openGroups.Add(group);
            _rememberedOpenGroups = new HashSet<BlockGroup>(_openGroups);

            // The clicked header is one of the elements being replaced: rebuild after the UI update, never while its
            // own click is still being handled (as ParameterEditor does).
            DeferredUIActions.Enqueue(() =>
            {
                BuildSections();
                _sections.Activate();
                _sections.Recalculate();
            });
        }

        /// <summary>
        /// One header per group, and each open group's blocks right under its header. The list keeps the insertion
        /// order: its items all compare equal and List.Sort is an insertion sort for up to 16 items (as StackPanel
        /// relies on); a header + grid per group stays far below that.
        /// </summary>
        private void BuildSections()
        {
            _sections.Clear();

            foreach (BlockGroup group in _groups)
            {
                BlockGroup headerGroup = group;
                bool open = _openGroups.Contains(group);

                GroupHeader header = new GroupHeader(group).WithWidth(Dim.Fill());
                header.Selected = open;
                header.OnLeftClick += (evt, element) => Toggle(headerGroup);
                _sections.Add(header);

                if (!open)
                    continue;

                ActionBlockPicker blocks = new ActionBlockPicker(group).WithWidth(Dim.Fill());
                blocks.BlockPicked += block => BlockPicked?.Invoke(block);
                _sections.Add(blocks);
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
