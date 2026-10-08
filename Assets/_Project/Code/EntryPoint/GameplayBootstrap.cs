using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Breath;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Navigation;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.SimulationTick;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.Features.Status;
using _Project.Code.Shared.Gameplay.Features.Zone;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>Собирает состав и порядок фич симуляции и отдаёт их раннеру.</summary>
    /// <remarks>
    /// Порядок — часть поведения: источники эффектов, затем статусы, затем статы, затем процессоры
    /// эффектов и последним здоровье. Незарегистрированная фича молча не запустится.
    /// Cleanup Entitas исполняет после всех <c>Execute</c>, поэтому событие видно
    /// и слою синхронизации в конце.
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
            Feature capabilities = _systems.Get<CharacterCapabilitiesFeature>();

            return new Feature[]
            {
                _systems.Get<SimulationTickFeature>(),
                capabilities,
                _systems.Get<MobFeature>(),
                capabilities,
                _systems.Get<MovementFeature>(),
                _systems.Get<DodgeFeature>(),
                _systems.Get<AbilityFeature>(),
                _systems.Get<CombatActionFeature>(),
                _systems.Get<ProjectileFeature>(),
                _systems.Get<ZoneFeature>(),
                _systems.Get<BreathFeature>(),
                _systems.Get<StatusFeature>(),
                _systems.Get<StatsFeature>(),
                _systems.Get<CombatEffectsFeature>(),
                _systems.Get<HealthFeature>(),
                _systems.Get<ProjectileRestFeature>(),
                capabilities,
                _systems.Get<MobPerceptionFeature>(),
                _systems.Get<PackFeature>(),
                _systems.Get<MobBehaviourFeature>(),
                _systems.Get<MobSpawnFeature>(),
                _systems.Get<NavigationFeature>(),
                _systems.Get<MobSteeringFeature>(),
                _systems.Get<NetworkSyncFeature>()
            };
        }
    }
}
