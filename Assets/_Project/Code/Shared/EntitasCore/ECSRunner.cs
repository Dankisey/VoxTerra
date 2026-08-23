using System;
using System.Collections.Generic;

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
        private readonly Feature _root = new Feature("Game");
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;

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

            _root.Execute();
            _root.Cleanup();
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
