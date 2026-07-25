using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.Menu;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
using System.IO;
using Newtonsoft.Json.Serialization;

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
            
            ActionBlockLoader.Unload();
            base.Unload();
        }

        private void SetupProductionDataFolders()
        {
            string[] classFolders = new string[] { "Melee", "Ranged", "Magic", "Throwable" };
            string parentFolder = Path.Combine(Main.SavePath, "ZensWeaponWorkshop");


            string generatedWeaponsRoot = Path.Combine(parentFolder, "GeneratedWeapons");
            string inputFolderRoot = Path.Combine(parentFolder, "InputFolder");

  
            foreach (string className in classFolders)
            {
               
                Directory.CreateDirectory(Path.Combine(generatedWeaponsRoot, className));
                Directory.CreateDirectory(Path.Combine(inputFolderRoot, className));
            }
        }
    }
}