using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using System.Text;
using System.Threading.Tasks;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;

namespace ZensLiveWorkshop.Content.DataControl
{
    internal static class WorkshopValues
    {

        public static float GRAVITY;
        public static float SPEED_MULTIPLIER;
        public static float AIR_DRAG;
        public static float LIFETIME;
        public static List<ActionBlockButton> ACTIVE_ACTION_BLOCKS = new List<ActionBlockButton>();
    }
}
