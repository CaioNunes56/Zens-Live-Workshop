using SubworldLibrary;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Items;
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
    /// subworld generated fresh every time), <c>/zlw leave</c> back to the world they came from. A dev fallback: the
    /// HUD button (<c>UI.Hud.WorkshopHudSystem</c>) does the same through the same <see cref="WorkshopArena.TryEnter"/> /
    /// <see cref="WorkshopArena.TryLeave"/>. The workshop UI is always open in the arena, so there's no command for it.</item>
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
        private const int ItemStack = 1;
        private const string GivenText = "Gave you the workshop weapon: it shoots the projectile you designed in the workshop.";
        private const string AlreadyInArenaText = $"You are already in the workshop arena. Leave it with /{CommandName} {LeaveArgument}.";
        private const string NotInArenaText = $"You are not in the workshop arena. Enter it with /{CommandName} {ArenaArgument}.";
        private const string SwitchingText = "A world switch is already in progress.";

        public override CommandType Type => CommandType.Chat;

        public override string Command => CommandName;

        public override string Usage => $"/{CommandName} {ItemArgument} | {ArenaArgument} | {LeaveArgument}";

        public override string Description =>
            $"Zen's Live Workshop: {ItemArgument} = get the workshop weapon, {ArenaArgument} = go to the test arena, {LeaveArgument} = go back to your world";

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

            // False only while another world switch is running. On success the game shows the loading screen right
            // away, so there's nothing to reply.
            if (!WorkshopArena.TryEnter())
                caller.Reply(SwitchingText);
        }

        private static void LeaveArena(CommandCaller caller)
        {
            if (!WorkshopArena.TryLeave())
                caller.Reply(NotInArenaText);
        }
    }
}
