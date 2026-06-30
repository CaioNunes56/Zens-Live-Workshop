using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZensLiveWorkshop.Content
{
    public static class LogCollector
    {
        public static List<string> Logs = new List<string>();
        public static void AddLog(string log)
        {
            Logs.Add(log);
        }

        public static string GetAllLogs()
        {
            return string.Join(Environment.NewLine, Logs);
        }
    }
}
