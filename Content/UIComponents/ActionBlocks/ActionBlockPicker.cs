using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
    internal class ActionBlockPicker : UIElement
    {


        private List<ActionBlockButton> _availableActionBlocks = new List<ActionBlockButton>();

       
        public event Action<ActionBlock> OnBlockPicked;

        public void PopulateButtons()
        {
           
            _availableActionBlocks.Clear();
            RemoveAllChildren();

            StringBuilder logBuilder = new StringBuilder();
            var templates = ActionBlockLoader.GetTemplates().ToList();

            logBuilder.AppendLine($"[Picker Log] Found {templates.Count} templates in Loader.");

            
            foreach (var block in templates)
            {
                ActionBlockButton actionBlockButton = new ActionBlockButton(block.Type);
                _availableActionBlocks.Add(actionBlockButton);

                logBuilder.AppendLine($"-> Built Button for: {block.BlockName} (Type ID: {block.Type})");
            }

          
            for (int i = 0; i < _availableActionBlocks.Count; i++)
            {
                ActionBlockButton actionBlock = _availableActionBlocks[i];

                actionBlock.Left.Set(i * 50, 0f);
                actionBlock.Top.Set(0, 0.5f);

                actionBlock.OnBlockSelected += (clonedBlock) => {
                    OnBlockPicked?.Invoke(clonedBlock);
                };

                Append(actionBlock);
            }

            WorkshopValues.TempLog2 = logBuilder.ToString();

            // Force the layout engine to draw the freshly added elements
            Recalculate();
        }

        public override void OnInitialize()
        {
            Width.Set(0, 0.5f);
            Height.Set(0, 0.5f);
            HAlign = 0f;
            VAlign = 1f;

            
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            
            //spriteBatch.Draw(ModContent.Request<Texture2D>("ZensLiveWorkshop/Content/Assets/Textures/DefaultIcon").Value, GetDimensions().ToRectangle(), Color.White * 0.5f);
        }
    }
}
