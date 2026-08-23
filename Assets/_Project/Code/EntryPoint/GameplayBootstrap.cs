using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.SimulationTick;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>
    /// Собирает состав и порядок фич симуляции и отдаёт их раннеру.
    /// </summary>
    /// <remarks>
    /// Порядок фич — часть поведения игры, а не деталь оформления: время идёт первым, потом
    /// движение, и последним — слой синхронизации, который раскладывает уже посчитанное
    /// состояние по сетевым объектам.
    ///
    /// Фичи собираются здесь, а не внутри раннера: <c>_Project.Shared</c> не видит ни клиента,
    /// ни сервера, поэтому полный набор известен только сборке композиции. Незарегистрированная
    /// фича не запустится молча, без единой ошибки.
    ///
    /// Игроков здесь не спавним: их заводит сервер на подключение клиента.
    /// </remarks>
    public sealed class GameplayBootstrap : IInitializable, IDisposable
    {
        private readonly ECSRunner _runner;
        private readonly SystemsFactory _systems;

        public GameplayBootstrap(ECSRunner runner, SystemsFactory systems)
        {
            _runner = runner;
            _systems = systems;
        }

        public void Initialize()
        {
            _runner.Initialize(CreateFeatures());
        }

        public void Dispose()
        {
            _runner.TearDown();
        }

        private IEnumerable<Feature> CreateFeatures()
        {
            return new Feature[]
            {
                _systems.Get<SimulationTickFeature>(),
                _systems.Get<MovementFeature>(),
                _systems.Get<NetworkSyncFeature>()
            };
        }
    }
}
