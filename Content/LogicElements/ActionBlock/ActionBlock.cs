using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;

namespace ZensLiveWorkshop.Content.LogicElements.ActionBlock
{
    internal class ActionBlock
    {
        private float _duration;
        private float _elapsedTime;
        private float _activationTime;
        private ActionBlockType _type;

        public float ActivationTime { get; set; }


        public Action<Projectile> Behavior { get; set; }

        public bool Active => _elapsedTime < _duration;

        public ActionBlock(float duration, float startTime)
        {
            _duration = duration;
            _elapsedTime = 0f;
            _activationTime = startTime;
        }
       
    }
}
