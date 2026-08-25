using System;
using System.Collections.Generic;
using _Project.Code.Shared.Diagnostics;
using Unity.Profiling;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>
    /// Владелец корневой фичи и единственная точка, из которой шагает симуляция.
    /// </summary>
    /// <remarks>
    /// Список фич приходит снаружи и не собирается здесь намеренно: <c>_Project.Shared</c>
    /// не видит ни клиента, ни сервера, поэтому собрать полный набор фич способна только
    /// сборка композиции. Попытка завести список внутри сделала бы клиентские фичи
    /// нерегистрируемыми.
    /// </remarks>
    public sealed class ECSRunner
    {
        /// <summary>Маркер шага симуляции: по нему отладочный оверлей читает время тика.</summary>
        private static readonly ProfilerMarker TickMarker = new ProfilerMarker("Simulation.Tick");

        private readonly Feature _root = new Feature("Game");
        private readonly SmoothedDuration _tickDuration = new SmoothedDuration();

        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;

        /// <summary>Сколько миллисекунд занимает шаг симуляции. Ноль на процессе, который её не шагает.</summary>
        public double TickMilliseconds => _tickDuration.Milliseconds;

        public void Initialize(IEnumerable<Feature> features)
        {
            if (_isInitialized)
                throw new InvalidOperationException($"{nameof(ECSRunner)} уже инициализирован.");

            foreach (Feature feature in features)
                _root.Add(feature);

            _root.Initialize();
            _isInitialized = true;
        }

        /// <summary>
        /// Один шаг симуляции: выполнение всех систем, затем очистка однотиковых компонентов.
        /// Вызывается строго с фиксированной частотой, см. <see cref="SimulationTime"/>.
        /// </summary>
        public void Tick()
        {
            if (_isInitialized == false)
                return;

            _tickDuration.Begin();

            using (TickMarker.Auto())
            {
                _root.Execute();
                _root.Cleanup();
            }

            _tickDuration.End();
        }

        public void TearDown()
        {
            if (_isInitialized == false)
                return;

            _root.TearDown();
            _isInitialized = false;
        }
    }
}
