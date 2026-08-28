using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Melee;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.SimulationTick;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Status;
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
    /// Между ними стоит боевой конвейер, и его порядок тоже содержательный. Сначала источники
    /// эффектов — способности, оружие, снаряды, — потом статусы, которые добавляют к ним свои
    /// периодические эффекты. Дальше статы: они обязаны увидеть все модификаторы этого тика,
    /// иначе пересчёт опоздал бы на тик. За ними процессоры толчка, прерывания и ресурса,
    /// и только потом здоровье, которое применяет весь накопленный урон разом.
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
                _systems.Get<AbilityFeature>(),
                _systems.Get<MeleeFeature>(),
                _systems.Get<ProjectileFeature>(),
                _systems.Get<StatusFeature>(),
                _systems.Get<StatsFeature>(),
                _systems.Get<CombatEffectsFeature>(),
                _systems.Get<HealthFeature>(),
                _systems.Get<NetworkSyncFeature>()
            };
        }
    }
}
