using System.Diagnostics;

namespace ZensLiveWorkshop.Content.Widgets.PlayerPreview
{
    /// <summary>
    /// A timer-like class to get DT, since terraria always runs at 60 cycles per second
    /// </summary>
    public static class MenuTimeTracker
    {
        private static readonly Stopwatch _stopwatch = Stopwatch.StartNew();
        private static double _lastTime = 0;

        public static float GetDeltaTime()
        {
            double currentTime = _stopwatch.Elapsed.TotalSeconds;
            float deltaTime = (float)(currentTime - _lastTime);
            _lastTime = currentTime;

            if (deltaTime > 0.1f) deltaTime = 1f / 60f;

            return deltaTime;
        }
    }
}
