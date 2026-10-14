using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.Generation;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    internal class TimelineTrack : UIElement
    {
        private readonly UIElement _timeLineContainer = new UIElement();
        private readonly TimelineBlockSlider _blockSlider;

        /// <summary>Forwarded from the block slider: the user deleted this block's marker.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        /// <summary>Forwarded from the block slider: the user double-clicked this block's marker.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        public TimelineTrack(IReadOnlyList<ActionBlock> blocks)
        {
            _blockSlider = new(0, WorkshopValues.Lifetime, blocks);
            _blockSlider.BlockDeleteRequested += block => BlockDeleteRequested?.Invoke(block);
            _blockSlider.BlockEditRequested += block => BlockEditRequested?.Invoke(block);
            _blockSlider.VAlign = 0.5f;
            _blockSlider.Height.Set(0f, 1f);
            _blockSlider.Width.Set(0, 1f);

            _timeLineContainer.Width.Set(0, 1f);
            _timeLineContainer.Height.Set(0, 1f);
            DrawTimeDivisions();
            _timeLineContainer.Append(_blockSlider);

            Append(_timeLineContainer);
        }

        private void DrawTimeDivisions()
        {
            TimelineDivision division;

            for (float j = 0; j < 5; j++)
            {
                for (float i = 0; i < 5; i++)
                {
                    TimelineDivision divisionNext = new();
                    divisionNext.Left.Set(0f, (0.04f * i) + (0.2f * j));
                    divisionNext.VAlign = 0.5f;
                    _timeLineContainer.Append(divisionNext);
                }

                division = new(true, (WorkshopValues.Lifetime / 5) * j);
                division.Left.Set(0f, 0.2f * j);
                division.VAlign = 0.5f;
                _timeLineContainer.Append(division);
            }

            division = new(true, WorkshopValues.Lifetime);
            division.Left.Set(0f, 1f);
            division.VAlign = 0.5f;
            _timeLineContainer.Append(division);
        }
    }
}
