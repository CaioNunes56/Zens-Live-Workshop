using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
    public enum ActionBlockType
    {
        Timed,
        Reactive,
        Control

    }
    internal abstract class ActionBlock : UIElement
    {
        private ActionBlockType _type;
        private Texture2D icon;

        public abstract bool Execute();


    }
}
