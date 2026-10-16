using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net.Launch;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using FishNet;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>Общие зависимости симуляции, сетевых мостов и мира.</summary>
    public sealed class SharedGameplayInstaller : Installer<GameplayAssets, SharedGameplayInstaller>
    {
        private const int WORLD_ORDER = -100;
        private const int WORLD_DISPOSAL_ORDER = int.MaxValue;
        private const int NETWORK_STARTUP_ORDER = int.MaxValue;

        private readonly GameplayAssets _assets;

        public SharedGameplayInstaller(GameplayAssets assets)
        {
            _assets = assets;
        }

        public override void InstallBindings()
        {
            BindSimulation();
            BindContent();
            BindWorld();
        }

        private void BindContent()
        {
            Container.Bind<CharacterPartCatalog>().FromInstance(_assets.CharacterCatalog).AsSingle();
            Container.Bind<CombatCatalog>().FromInstance(_assets.CombatCatalog).AsSingle();
        }

        /// <remarks>
        /// <c>NetworkManager</c> берётся через <c>InstanceFinder</c>: FishNet уносит его
        /// в DontDestroyOnLoad раньше, чем собирается контейнер, и поиск по иерархии падает.
        /// </remarks>
        private void BindSimulation()
        {
            Container.Bind<Contexts>().AsSingle();
            Container.Bind<SystemsFactory>().AsSingle();
            Container.Bind<SimulationFeatureOrder>().AsSingle();
            Container.Bind<MovementSettings>().FromInstance(_assets.MovementSettings).AsSingle();
            Container.Bind<ECSRunner>().AsSingle();
            Container.Bind<NetworkManager>().FromMethod(_ => InstanceFinder.NetworkManager).AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkSimulationClock>().AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkLauncher>().AsSingle();
            Container.Bind<NetworkLaunchArguments>().AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkStartup>().AsSingle();
            Container.BindInitializableExecutionOrder<NetworkStartup>(NETWORK_STARTUP_ORDER);
        }

        /// <remarks>
        /// Хранилище мира одно на мир: серверная и клиентская половины хоста делят его.
        /// Dispose мира первым завершает Jobs, пока хранилище,
        /// таблицы блоков и клиентский приёмник мешей ещё доступны.
        /// </remarks>
        private void BindWorld()
        {
            Container.Bind<WorldSettings>().FromInstance(_assets.WorldSettings).AsSingle();
            Container.Bind<WorldSeed>().AsSingle();
            Container.BindInterfacesAndSelfTo<ChunkStore>()
                .FromMethod(_ => new ChunkStore(_assets.WorldSettings.ChunkSlotCapacity))
                .AsSingle();
            Container.BindInterfacesAndSelfTo<BlockPropertyTables>().AsSingle();
            Container.BindInterfacesAndSelfTo<PathGraph>().AsSingle();
            Container.Bind<IChunkGenerator>().To<TerrainGenerator>().AsSingle();

            Container.BindInterfacesAndSelfTo<WorldService>().AsSingle();
            Container.BindTickableExecutionOrder<WorldService>(WORLD_ORDER);
            Container.BindDisposableExecutionOrder<WorldService>(WORLD_DISPOSAL_ORDER);
        }
    }
}
