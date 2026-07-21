using Ionic.Zip;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;

namespace ZensLiveWorkshop.Content.DataControl
{

    public enum ActionBlockId
    {
        FreezeBlock,
    }
    internal static class WorkshopValues
    {

        public static float GRAVITY;
        public static float SPEED_MULTIPLIER;
        public static float AIR_DRAG;
        public static float LIFETIME;
        public static List<ActionBlock> SELECTED_ACTION_BLOCKS = new List<ActionBlock>();
        public static Item RUNTIME_ITEM = new();

        public static List<ActionBlock> AVAILABLE_BLOCKS = new List<ActionBlock>()
        {
            
        };

        public static string TempLog => ActionBlockLoader.Count.ToString();

        public static string TempLog2
        {
            get;
            set;
            
        }


        public static void ResetValues()
        {
            GRAVITY = 0.1f;
            SPEED_MULTIPLIER = 1f;
            AIR_DRAG = 0.99f;
            LIFETIME = 300f;
            SELECTED_ACTION_BLOCKS.Clear();
        }

        //public static string ActionBlockAssetsPath => ""
    }
}
