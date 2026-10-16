using _Project.Code.EntryPoint.Content;
using _Project.Code.Server.Features.Combat;
using _Project.Code.Server.Features.Mobs;
using _Project.Code.Server.Features.Players;
using _Project.Code.Server.Net;
using _Project.Code.Server.World;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Shared.World.Meshing;
using _Project.Code.Shared.World.Streaming;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>Авторитет, серверные фабрики и источники данных мира.</summary>
    public sealed class ServerGameplayInstaller : Installer<GameplayAssets, ServerGameplayInstaller>
    {
        private readonly GameplayAssets _assets;

        public ServerGameplayInstaller(GameplayAssets assets)
        {
            _assets = assets;
        }

        public override void InstallBindings()
        {
            Container.Bind<NetworkIdAllocator>().AsSingle();
            Container.Bind<IChunkResidencySource>().To<PlayerResidencySource>().AsSingle();

#if UNITY_SERVER
            Container.Bind<IChunkMeshSink>().To<NullChunkMeshSink>().AsSingle();
#endif

            BindServer();
        }

        /// <remarks>Сервер передаёт клиенту свой сид и параметры рельефа до начала генерации.</remarks>
        private void BindServer()
        {
            Container.Bind<NetworkObjectRegistry>().AsSingle();
            Container.Bind<NetworkObjectSpawner>().AsSingle();
            Container.Bind<ICombatVisualSender>().To<CombatVisualBroadcaster>().AsSingle();
            Container.Bind<TerrainSettings>().FromInstance(_assets.TerrainSettings).AsSingle();
            Container.Bind<PlayerSettings>().FromInstance(_assets.PlayerSettings).AsSingle();
            Container.Bind<SpawnSettings>().FromInstance(_assets.SpawnSettings).AsSingle();
            Container.BindInterfacesAndSelfTo<CombatHistory>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatHistoryCleaner>().AsSingle();
            Container.Bind<IAppearanceStorage>().To<EmptyAppearanceStorage>().AsSingle();
            Container.BindInterfacesAndSelfTo<AppearanceAuthority>().AsSingle();
            Container.Bind<PlayerFactory>().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayerSpawner>().AsSingle();
            Container.BindInterfacesAndSelfTo<WorldSeedBroadcaster>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatContentBroadcaster>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatDebugAuthority>().AsSingle();
            BindServerMobs();
        }

        /// <remarks>
        /// Отладочный спавн мобов существует рядом с лагерями только в редакторе и dev-сборке:
        /// запрос не ограничен, и в релизе любой клиент засыпал бы сервер мобами.
        /// </remarks>
        private void BindServerMobs()
        {
            Container.Bind<MobSettings>().FromInstance(_assets.MobSettings).AsSingle();
            Container.Bind<PathSearchSettings>().FromInstance(_assets.PathSearchSettings).AsSingle();
            Container.BindInterfacesAndSelfTo<ParallelPathfinder>().AsSingle();
            Container.Bind<PackEntityFactory>().AsSingle();
            Container.Bind<IPackGroupRelations>().To<FactionPackGroupRelations>().AsSingle();
            Container.Bind<MobBrain>().AsSingle();
            Container.Bind<MobEntityFactory>().AsSingle();
            Container.BindInterfacesAndSelfTo<MobFactory>().AsSingle();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Container.BindInterfacesAndSelfTo<MobDebugSpawner>().AsSingle();
#endif
        }
    }
}
