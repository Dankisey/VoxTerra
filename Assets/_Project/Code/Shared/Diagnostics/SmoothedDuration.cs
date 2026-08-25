using System.Diagnostics;

namespace _Project.Code.Shared.Diagnostics
{
    /// <summary>
    /// Замер длительности куска кода со сглаживанием: сколько миллисекунд он занимает обычно.
    /// </summary>
    /// <remarks>
    /// Заведено вместо <c>ProfilerRecorder</c> по маркеру. Рекордер ищет маркер по имени
    /// в момент создания, и если тип, который этот маркер объявляет, ещё не тронут, маркера
    /// в списке нет — рекордер навсегда остаётся невалидным и молча показывает прочерк.
    /// В редакторе порядок создания сервисов совпадал и всё работало, а в билде разъехался.
    /// Свой замер от порядка не зависит и работает в любом билде, не только Development.
    ///
    /// Сглаживание нужно потому, что одиночный тик скачет вдвое от кадра к кадру, и глазами
    /// в таком числе ничего не прочитать. Пики оно, наоборот, прячет — за пиками смотри
    /// на худший кадр в оверлее.
    /// </remarks>
    public sealed class SmoothedDuration
    {
        /// <summary>Вес нового замера. Чем меньше, тем спокойнее число и тем позже оно реагирует.</summary>
        private const double NEW_SAMPLE_WEIGHT = 0.1;

        private readonly Stopwatch _watch = new Stopwatch();

        private double _milliseconds;

        /// <summary>Сглаженная длительность в миллисекундах. Ноль означает, что замер ещё ни разу не делался.</summary>
        public double Milliseconds => _milliseconds;

        public void Begin()
        {
            _watch.Restart();
        }

        public void End()
        {
            _watch.Stop();

            double sample = _watch.Elapsed.TotalMilliseconds;

            _milliseconds = _milliseconds == 0d
                ? sample
                : _milliseconds + (sample - _milliseconds) * NEW_SAMPLE_WEIGHT;
        }
    }
}
