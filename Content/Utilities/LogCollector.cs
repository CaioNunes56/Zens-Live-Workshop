using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ModLoader;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.Utilities
{
    public static class LogCollector
    {
        private static readonly List<string> _logs = new List<string>();

        public static void AddLog(string log)
        {
            _logs.Add(log);
        }

        public static string GetAllLogs()
        {
            return string.Join(Environment.NewLine, _logs);
        }

        public static void LogHierarchy(UIElement element, int depth = 0)
        {
            if (element == null) return;

            // Create indentation based on how deep the element is
            string indent = new string(' ', depth * 4);

            // Get the actual calculated pixel dimensions
            var dimensions = element.GetDimensions();

            // Log the details to Environment.GetFolderPath(Environment.SpecialFolder.Personal) + "/My Games/Terraria/tModLoader/Logs/Launch.log"
            ModContent.GetInstance<ZensLiveWorkshop>().Logger.Info(
                $"{indent}[{element.GetType().Name}] -> Width: {dimensions.Width}px, Height: {dimensions.Height}px, X: {dimensions.X}, Y: {dimensions.Y}"
            );

            // Recursively log all children
            // Use a traditional for loop to avoid invalid operation exceptions if the collection modifies
            for (int i = 0; i < element.Children.Count(); i++)
            {
                LogHierarchy(element.Children.ToList()[i], depth + 1);
            }
        }
    }
}
