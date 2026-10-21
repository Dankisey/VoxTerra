using System.Diagnostics;

namespace _Project.Code.Shared.Diagnostics
{
    public sealed class SmoothedDuration
    {
        private const double NEW_SAMPLE_WEIGHT = 0.1;

        private readonly Stopwatch _watch = new();

        public double Milliseconds { get; private set; }

        public void Begin()
        {
            _watch.Restart();
        }

        public void End()
        {
            _watch.Stop();

            double sample = _watch.Elapsed.TotalMilliseconds;
            bool isFirstSample = Milliseconds == 0d;

            Milliseconds = isFirstSample ? sample : Milliseconds + (sample - Milliseconds) * NEW_SAMPLE_WEIGHT;
        }
    }
}
