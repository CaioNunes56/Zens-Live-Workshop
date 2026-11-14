using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Parameters.Automation;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// What reading one project shares: the report, the resolved user files, and the automation lanes read so far. Lanes
    /// are bound only at the end (<see cref="BindLanes"/>), in their saved rank order, so each new curve's Order (which
    /// sorts the lanes list) follows the saved order whatever owner they belong to.
    /// </summary>
    internal sealed class ReadContext
    {
        private readonly List<PendingLane> _lanes = new();

        public ReadContext(LoadReport report, FileResolver files)
        {
            Report = report;
            Files = files;
        }

        public LoadReport Report { get; }

        public FileResolver Files { get; }

        public void AddLane(ParameterSet set, Parameter parameter, int rank, float[] times, float[] levels) =>
            _lanes.Add(new PendingLane(set, parameter, rank, times, levels));

        /// <summary>Creates and binds every lane read, by rank (ties keep reading order).</summary>
        public void BindLanes()
        {
            foreach (PendingLane lane in _lanes.OrderBy(lane => lane.Rank))
            {
                lane.Set.SetAutomation(lane.Parameter, AutomationCurve.FromPoints(lane.Times, lane.Levels));
            }
            _lanes.Clear();
        }

        private readonly record struct PendingLane(ParameterSet Set, Parameter Parameter, int Rank, float[] Times, float[] Levels);
    }
}
