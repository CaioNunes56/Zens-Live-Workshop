using System;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Items;

namespace ZensLiveWorkshop.Content.Commands
{
    /// <summary>
    /// Chat command for testing the workshop in a world: <c>/zlw item</c> gives the calling player the RuntimeItem, the
    /// workshop's weapon (it shoots the interpreter projectile with the workshop's current settings). Same shape as
    /// ExampleMod's ExampleItemCommand (CommandType.Chat, Player.QuickSpawnItem with an EntitySource_DebugCommand).
    /// Chat: usable in singleplayer and multiplayer; in multiplayer the item would shoot with each machine's own
    /// workshop state until the project is synced (WorkshopProject).
    /// </summary>
    public class WorkshopCommand : ModCommand
    {
        private const string CommandName = "zlw";
        private const string ItemArgument = "item";
        private const int ItemStack = 1;
        private const string GivenText = "Gave you the workshop weapon: it shoots the projectile you designed in the workshop.";

        public override CommandType Type => CommandType.Chat;

        public override string Command => CommandName;

        public override string Usage => $"/{CommandName} {ItemArgument}";

        public override string Description => "Zen's Live Workshop: get the workshop weapon to test your projectile in this world";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (args.Length == 0 || !string.Equals(args[0], ItemArgument, StringComparison.OrdinalIgnoreCase))
                throw new UsageException(Usage);

            caller.Player.QuickSpawnItem(new EntitySource_DebugCommand($"{nameof(ZensLiveWorkshop)}_{nameof(WorkshopCommand)}"), ModContent.ItemType<RuntimeItem>(), ItemStack);
            caller.Reply(GivenText);
        }
    }
}
