using System.Diagnostics;

namespace _Project.Code.Shared.Diagnostics
{
    /// <summary>Сглаженная длительность куска кода: сколько миллисекунд он занимает обычно.</summary>
    /// <remarks>
    /// Вместо <c>ProfilerRecorder</c>: тот на невовремя созданный маркер молча показывает прочерк,
    /// и в билде это случилось. Пики сглаживание прячет — за ними смотри на худший кадр.
    /// </remarks>
    public sealed class SmoothedDuration
    {
        /// <summary>Чем меньше, тем спокойнее число и тем позже оно реагирует.</summary>
        private const double NEW_SAMPLE_WEIGHT = 0.1;

        private readonly Stopwatch _watch = new();

        /// <summary>Ноль — замера ещё не было.</summary>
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
