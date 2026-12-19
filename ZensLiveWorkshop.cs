using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using System.IO;
using Newtonsoft.Json.Serialization;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior.Conditions;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop
{
    public class ZensLiveWorkshop : Mod
    {
        public override void Load()
        {
            base.Load();
            SetupProductionDataFolders();
        }

        public override void Unload()
        {
            // First, while every block is still registered: a reload (or closing the game, if it unloads mods) keeps the
            // last changes of the open project. Never let a save problem stop the unload.
            try
            {
                ProjectSession.SaveIfChanged();
            }
            catch (Exception exception)
            {
                Logger.Warn($"Couldn't save the open project while unloading: {exception.Message}");
            }
            ActionBlockLoader.Unload();
            BehaviorConditionLoader.Unload();
            AudioFileLoader.Unload();
            base.Unload();
        }

        private void SetupProductionDataFolders()
        {
            string[] classFolders = Enum.GetNames<SupportedWeaponClass>();
            string parentFolder = WeaponCompiler.WorkshopFolder;

            string generatedWeaponsRoot = Path.Combine(parentFolder, "GeneratedWeapons");
            string inputFolderRoot = Path.Combine(parentFolder, WeaponCompiler.InputFolderName);

            foreach (string className in classFolders)
            {
                Directory.CreateDirectory(Path.Combine(generatedWeaponsRoot, className));
                Directory.CreateDirectory(Path.Combine(inputFolderRoot, className));
            }
            // Saved projects (Plans/ProjectSaveLoad.md): one folder each.
            Directory.CreateDirectory(ProjectLibrary.RootFolder);
        }
    }
}
