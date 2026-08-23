using System;
using System.Collections.Generic;
using System.Threading;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.SimulationTick;
using Cysharp.Threading.Tasks;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>
    /// Собирает состав симуляции и запускает игровую сцену.
    /// </summary>
    /// <remarks>
    /// Список фич собирается именно здесь, потому что только сборка композиции видит
    /// одновременно Shared, Client и Server. Фича, которую забыли добавить в этот список,
    /// не запустится молча: ни исключения, ни предупреждения не будет — это самая частая
    /// ошибка в Entitas, и искать её надо в первую очередь здесь.
    /// </remarks>
    public sealed class GameplayBootstrap : IInitializable, IDisposable
    {
        private readonly ECSRunner _runner;
        private readonly SystemsFactory _systems;
        private readonly PlayerFactory _playerFactory;
        private readonly FollowCamera _camera;
        private readonly CancellationTokenSource _sceneLifetime = new CancellationTokenSource();

        public GameplayBootstrap(
            ECSRunner runner,
            SystemsFactory systems,
            PlayerFactory playerFactory,
            FollowCamera camera)
        {
            _runner = runner;
            _systems = systems;
            _playerFactory = playerFactory;
            _camera = camera;
        }

        public void Initialize()
        {
            _runner.Initialize(CreateFeatures());
            SpawnLocalPlayerAsync().Forget();
        }

        public void Dispose()
        {
            _sceneLifetime.Cancel();
            _sceneLifetime.Dispose();
            _runner.TearDown();
        }

        /// <summary>
        /// Порядок фич — часть архитектуры, а не деталь реализации: сначала ось времени,
        /// затем сбор намерений игрока, затем симуляция, и только в конце отображение.
        /// Любая перестановка меняет то, какой тик увидит каждая система.
        /// </summary>
        private IEnumerable<Feature> CreateFeatures()
        {
            return new Feature[]
            {
                _systems.Get<SimulationTickFeature>(),
                _systems.Get<InputFeature>(),
                _systems.Get<MovementFeature>(),
                _systems.Get<PresentationFeature>()
            };
        }

        private async UniTaskVoid SpawnLocalPlayerAsync()
        {
            try
            {
                EntityView view = await _playerFactory.CreateLocalPlayerAsync(float3.zero, _sceneLifetime.Token);
                _camera.SetTarget(view.transform);
            }
            catch (OperationCanceledException)
            {
                // Сцену выгрузили, пока грузился префаб. Штатный выход, а не ошибка.
            }
        }
    }
}
