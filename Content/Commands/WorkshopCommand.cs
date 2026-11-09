using SubworldLibrary;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.World;

namespace ZensLiveWorkshop.Content.Commands
{
    /// <summary>
    /// Chat command for testing the workshop in a world:
    /// <list type="bullet">
    /// <item><c>/zlw item</c> gives the calling player the RuntimeItem, the workshop's weapon (it shoots the interpreter
    /// projectile with the workshop's current settings). Same shape as ExampleMod's ExampleItemCommand
    /// (CommandType.Chat, Player.QuickSpawnItem with an EntitySource_DebugCommand).</item>
    /// <item><c>/zlw arena</c> takes the player to the workshop arena (<see cref="WorkshopArena"/>, a SubworldLibrary
    /// subworld generated fresh every time), <c>/zlw leave</c> back to the world they came from.</item>
    /// <item><c>/zlw ui</c> shows or hides the workshop UI in the arena (<see cref="WorkshopWorldUISystem"/>: the arena
    /// opens it on entry and closes it on exit).</item>
    /// </list>
    /// Chat: runs on the machine that typed it, in singleplayer and multiplayer. In multiplayer the item would shoot with
    /// each machine's own workshop state until the project is synced (WorkshopProject), and SubworldSystem.Enter on a
    /// client asks the server to move only that player to the arena's subserver (pattern <c>subworld-arena.md</c>).
    /// </summary>
    public class WorkshopCommand : ModCommand
    {
        private const string CommandName = "zlw";
        private const string ItemArgument = "item";
        private const string ArenaArgument = "arena";
        private const string LeaveArgument = "leave";
        private const string UIArgument = "ui";
        private const int ItemStack = 1;
        private const string GivenText = "Gave you the workshop weapon: it shoots the projectile you designed in the workshop.";
        private const string AlreadyInArenaText = $"You are already in the workshop arena. Leave it with /{CommandName} {LeaveArgument}.";
        private const string NotInArenaText = $"You are not in the workshop arena. Enter it with /{CommandName} {ArenaArgument}.";
        private const string SwitchingText = "A world switch is already in progress.";
        private const string OpenedText = $"Showing the workshop. Hide it with Escape or /{CommandName} {UIArgument}.";
        private const string ClosedText = $"Hid the workshop. Show it again with /{CommandName} {UIArgument}.";

        public override CommandType Type => CommandType.Chat;

        public override string Command => CommandName;

        public override string Usage => $"/{CommandName} {ItemArgument} | {ArenaArgument} | {LeaveArgument} | {UIArgument}";

        public override string Description =>
            $"Zen's Live Workshop: {ItemArgument} = get the workshop weapon, {ArenaArgument} = go to the test arena, {LeaveArgument} = go back to your world, {UIArgument} = show/hide the workshop in the arena";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0)
                throw new UsageException(Usage);

            switch (args[0].ToLowerInvariant())
            {
                case ItemArgument:
                    GiveItem(caller);
                    break;
                case ArenaArgument:
                    EnterArena(caller);
                    break;
                case LeaveArgument:
                    LeaveArena(caller);
                    break;
                case UIArgument:
                    ToggleUI(caller);
                    break;
                default:
                    throw new UsageException(Usage);
            }
        }

        private static void GiveItem(CommandCaller caller)
        {
            caller.Player.QuickSpawnItem(new EntitySource_DebugCommand($"{nameof(ZensLiveWorkshop)}_{nameof(WorkshopCommand)}"), ModContent.ItemType<RuntimeItem>(), ItemStack);
            caller.Reply(GivenText);
        }

        private static void EnterArena(CommandCaller caller)
        {
            if (SubworldSystem.IsActive<WorkshopArena>())
            {
                caller.Reply(AlreadyInArenaText);
                return;
            }

            // False only while another world switch is running (SubworldSystem.Enter: current != cache). On success the
            // game shows the loading screen right away, so there's nothing to reply.
            if (!SubworldSystem.Enter<WorkshopArena>())
                caller.Reply(SwitchingText);
        }

        private static void ToggleUI(CommandCaller caller)
        {
            if (!WorkshopWorldUISystem.InArena)
            {
                caller.Reply(NotInArenaText);
                return;
            }

            WorkshopWorldUISystem.Toggle();
            caller.Reply(WorkshopWorldUISystem.IsOpen ? OpenedText : ClosedText);
        }

        private static void LeaveArena(CommandCaller caller)
        {
            if (!SubworldSystem.IsActive<WorkshopArena>())
            {
                caller.Reply(NotInArenaText);
                return;
            }

            SubworldSystem.Exit();   // to WorkshopArena.ReturnDestination: the main world the player came from
        }
    }
}
