using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents
{
    internal interface IDynamic
    {

        CalculatedStyle Height { get; set; }

        CalculatedStyle Width { get; set; }


        public void SetToHorizontalLayout();

        public void SetToVerticalLayout();
        
        
    }
}
