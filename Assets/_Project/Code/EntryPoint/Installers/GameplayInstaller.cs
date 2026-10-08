using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using _Project.Code.Client.Presentation.WorldDebug;
#endif
using _Project.Code.Client.UI.CombatDebug;
using _Project.Code.Client.UI.Crosshair;
using _Project.Code.Client.UI.Vitals;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Client.World;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Server.Features.Combat;
using _Project.Code.Server.Features.Mobs;
using _Project.Code.Server.Features.Players;
using _Project.Code.Server.Net;
using _Project.Code.Server.World;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Shared.World.Meshing;
using _Project.Code.Shared.World.Streaming;
using FishNet;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>Состав игровой сцены: симуляция, мир, сервер, ввод и отображение.</summary>
    /// <remarks>
    /// Системы здесь не биндятся — их создаёт <c>SystemsFactory</c>. Серверная и клиентская
    /// половины биндятся обе: хост — это сервер и клиент в одном процессе, а на чистом клиенте
    /// серверные сервисы просто молчат.
    /// </remarks>
    public sealed class GameplayInstaller : MonoInstaller
    {
        private const int WORLD_ORDER = -100;
        private const int WORLD_DISPOSAL_ORDER = int.MaxValue;
        private const int CAMERA_BINDER_ORDER = 0;
        private const int CHARACTER_RIG_ORDER = 40;
        private const int CHARACTER_VIEWS_ORDER = 50;
        private const int CREATURES_ORDER = 60;
        private const int MOBS_ORDER = 65;
        private const int COMBATANT_STATE_ORDER = 67;
        private const int DEATH_SHATTER_ORDER = 68;
        private const int RESTING_PROJECTILES_ORDER = 69;
        private const int ACTION_VISUALS_ORDER = 70;
        private const int CAMERA_ORDER = 100;
        private const int STAGGER_STARS_ORDER = 110;
        private const int CHUNK_BOUNDARIES_ORDER = 120;
        private const int WORLD_OVERLAY_ORDER = 1000;
        private const int COMBAT_OVERLAY_ORDER = 1001;

        private GameplayAssets _assets;

        [Inject]
        public void Construct(ConfigLoader configs)
        {
            _assets = configs.GetLoaded<GameplayAssets>(GameplayAssets.ADDRESS);
        }

        public override void InstallBindings()
        {
            BindSimulation();
            BindWorld();
            BindServer();
            BindInput();
            BindCamera();

#if !UNITY_SERVER
            BindClientHandshake();
            BindInputDebugKeys();
            BindCharacters();
            BindCombatPresentation();
            BindCreatures();
            BindMobs();
            BindCombatants();
            BindDebugUI();
#endif

            Container.BindInterfacesAndSelfTo<GameplayBootstrap>().AsSingle();
        }

        /// <remarks>
        /// <c>NetworkManager</c> берётся через <c>InstanceFinder</c>: FishNet уносит его
        /// в DontDestroyOnLoad раньше, чем собирается контейнер, и поиск по иерархии падает.
        /// </remarks>
        private void BindSimulation()
        {
            Container.Bind<Contexts>().AsSingle();
            Container.Bind<SystemsFactory>().AsSingle();
            Container.Bind<MovementSettings>().FromInstance(_assets.MovementSettings).AsSingle();
            Container.Bind<NetworkIdAllocator>().AsSingle();
            Container.Bind<ECSRunner>().AsSingle();
            Container.Bind<NetworkManager>().FromMethod(_ => InstanceFinder.NetworkManager).AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkSimulationClock>().AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkLauncher>().AsSingle();
        }

        /// <remarks>
        /// Мир один на процесс: на хосте обе половины смотрят в него. Сервисы с нативной памятью —
        /// через <c>BindInterfacesAndSelfTo</c>, иначе Zenject не увидит <c>IDisposable</c>.
        /// Приёмник геометрии выбирает сборка: у выделенного сервера нет рендерера.
        ///
        /// Мир освобождается раньше всех: Zenject идёт по убыванию порядка, а задания меширования
        /// читают хранилище и таблицы блоков, пока мир их не дождался. С общим порядком −100 мир
        /// уходил последним, и выход из Play ловил исключение про <c>ChunkMeshJob.IsOpaque</c>.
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
            Container.Bind<IChunkResidencySource>().To<PlayerResidencySource>().AsSingle();

#if UNITY_SERVER
            Container.Bind<IChunkMeshSink>().To<NullChunkMeshSink>().AsSingle();
#else
            Container.BindInterfacesAndSelfTo<ChunkViewPool>().AsSingle();
            Container.Bind<IChunkResidencySource>().To<CameraResidencySource>().AsSingle();
#endif

            Container.BindInterfacesAndSelfTo<WorldService>().AsSingle();
            Container.BindTickableExecutionOrder<WorldService>(WORLD_ORDER);
            Container.BindDisposableExecutionOrder<WorldService>(WORLD_DISPOSAL_ORDER);
        }

        /// <remarks>Параметры рельефа читает только сервер: два ассета в двух процессах сломали бы инвариант 4.</remarks>
        private void BindServer()
        {
            Container.Bind<NetworkObjectRegistry>().AsSingle();
            Container.Bind<ICombatVisualSender>().To<CombatVisualBroadcaster>().AsSingle();
            Container.Bind<CharacterPartCatalog>().FromInstance(_assets.CharacterCatalog).AsSingle();
            Container.Bind<TerrainSettings>().FromInstance(_assets.TerrainSettings).AsSingle();
            Container.Bind<PlayerSettings>().FromInstance(_assets.PlayerSettings).AsSingle();
            Container.Bind<SpawnSettings>().FromInstance(_assets.SpawnSettings).AsSingle();
            Container.Bind<CombatCatalog>().FromInstance(_assets.CombatCatalog).AsSingle();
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
        /// Отладочный спавн по F2 существует рядом с лагерями только в редакторе и dev-сборке:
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

        private void BindInput()
        {
            Container.Bind<CameraSettings>().FromInstance(_assets.CameraSettings).AsSingle();
            Container.Bind<CombatCameraInputState>().AsSingle();
            Container.BindInterfacesAndSelfTo<MouseLook>().AsSingle();
            Container.BindInterfacesAndSelfTo<DesktopInputSource>().AsSingle();
            Container.BindInterfacesAndSelfTo<CursorLock>().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalInputSender>().AsSingle();
        }

        /// <remarks>Сначала камера получает цель, потом следует за ней: порядок скриптов Unity не гарантирован.</remarks>
        private void BindCamera()
        {
            Container.BindInterfacesAndSelfTo<FollowCamera>().FromComponentInHierarchy().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalPlayerCameraBinder>().AsSingle();
            Container.BindExecutionOrder<LocalPlayerCameraBinder>(CAMERA_BINDER_ORDER);
            Container.BindExecutionOrder<FollowCamera>(CAMERA_ORDER);
        }

        /// <remarks>На хосте сид приходит самому себе, и это нормально: присвоение идемпотентно.</remarks>
        private void BindClientHandshake()
        {
            Container.BindInterfacesAndSelfTo<WorldSeedReceiver>().AsSingle();
            Container.Bind<CombatContentState>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatContentReceiver>().AsSingle();
            Container.Bind<ClientEntityRegistry>().AsSingle();
            Container.BindInterfacesAndSelfTo<ClientEntityMirror>().AsSingle();
        }

        private void BindInputDebugKeys()
        {
            Container.BindInterfacesAndSelfTo<AppearanceDebugKey>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatDebugKeys>().AsSingle();
            Container.BindInterfacesAndSelfTo<MobDebugKeys>().AsSingle();
        }

        /// <remarks>
        /// Стопы встают в точки мира, затем по костям подтягивается торс, и только потом камера
        /// следует за телом. Оружие берёт материал тела: цвет приезжает вершинами.
        /// </remarks>
        private void BindCharacters()
        {
            Container.Bind<CharacterAssembler>()
                .FromMethod(_ => new CharacterAssembler(_assets.CharacterCatalog, _assets.CharacterMaterial, _assets.CharacterRig))
                .AsSingle();
            Container.Bind<WeaponAssembler>()
                .FromMethod(_ => new WeaponAssembler(_assets.WeaponVisualCatalog, _assets.CharacterMaterial))
                .AsSingle();
            Container.BindInterfacesAndSelfTo<GliderWingAssembler>()
                .AsSingle()
                .WithArguments(_assets.CharacterMaterial, _assets.CharacterAnimation);
            Container.BindInterfacesAndSelfTo<UpdraftStreakEmitter>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.Bind<CharacterAnimationSettings>().FromInstance(_assets.CharacterAnimation).AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterViewRegistry>().AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterRigDriver>().AsSingle();
            Container.BindExecutionOrder<CharacterRigDriver>(CHARACTER_RIG_ORDER);
            Container.BindExecutionOrder<CharacterViewRegistry>(CHARACTER_VIEWS_ORDER);
        }

        /// <remarks>
        /// Каталоги отображения боя — косметика и в хэш контента не входят. Области и искры
        /// рисуются unlit-материалом: подсветка не должна уходить в тень вместе с миром.
        /// Визуальные инструкции действий показываются после того, как кости уже стоят в позе кадра.
        /// Застрявшие стрелы следуют телам тоже после их позы (LateTick 69, после существ 65 и до камеры 100).
        /// </remarks>
        private void BindCombatPresentation()
        {
            Container.Bind<ActionPresentationCatalog>().FromInstance(_assets.ActionPresentationCatalog).AsSingle();
            Container.Bind<CombatVisualCatalog>().FromInstance(_assets.CombatVisualCatalog).AsSingle();
            Container.BindInterfacesAndSelfTo<ProjectilePresentationService>()
                .AsSingle()
                .WithArguments(_assets.CombatVisualCatalog, _assets.CharacterMaterial);
            Container.BindExecutionOrder<ProjectilePresentationService>(RESTING_PROJECTILES_ORDER);
            Container.BindInterfacesAndSelfTo<ZonePresentationService>()
                .AsSingle()
                .WithArguments(_assets.CombatVisualCatalog, _assets.AreaMaterial, _assets.CharacterMaterial);
            Container.BindInterfacesAndSelfTo<CombatFeedbackPresentationService>().AsSingle();
            Container.BindInterfacesAndSelfTo<ParrySparkPresentationService>()
                .AsSingle()
                .WithArguments(_assets.CombatVisualCatalog, _assets.ActionPresentationCatalog, _assets.AreaMaterial);
            Container.BindInterfacesAndSelfTo<ActionVisualPresentationService>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<ActionVisualPresentationService>(ACTION_VISUALS_ORDER);
        }

        /// <remarks>Существа M6 живут только у клиента, и гоняет их отладочный водитель до ИИ в M7.</remarks>
        private void BindCreatures()
        {
            Container.Bind<CreatureAssembler>()
                .FromMethod(_ => new CreatureAssembler(_assets.CharacterMaterial, Container.Resolve<GameObjectFactory>()))
                .AsSingle();
            Container.Bind<CreatureDebugSettings>().FromInstance(_assets.CreatureDebugSettings).AsSingle();
            Container.BindInterfacesAndSelfTo<CreatureDebugDriver>().AsSingle();
            Container.BindExecutionOrder<CreatureDebugDriver>(CREATURES_ORDER);
        }

        /// <remarks>Тела существ ставятся после персонажей и их отладочного водителя, на том же сборщике тел.</remarks>
        private void BindMobs()
        {
            Container.Bind<MobVisualCatalog>().FromInstance(_assets.MobVisualCatalog).AsSingle();
            Container.BindInterfacesAndSelfTo<MobViewRegistry>().AsSingle();
            Container.BindExecutionOrder<MobViewRegistry>(MOBS_ORDER);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Путь и поведение видны только хосту: они в серверных сущностях. Линия рисуется материалом зон.
            Container.BindInterfacesAndSelfTo<MobDebugDisplay>().AsSingle().WithArguments(_assets.AreaMaterial);
#endif
        }

        /// <remarks>
        /// Персонажи и существа сведены в один список целей для косметики попадания и прицела.
        /// Обводка, призрак и полоска здоровья — общие для любого бойца и ставятся после того, как
        /// тела собраны и стоят в кадре. Полоска рисуется unlit-материалом областей: она не уходит
        /// в тень вместе с миром. Кубики смерти рисуются материалом тела: они и есть тело.
        /// </remarks>
        private void BindCombatants()
        {
            Container.Bind<CombatantViews>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatantBodyStatePresentationService>()
                .AsSingle()
                .WithArguments(_assets.OutlineMaterial);
            Container.BindExecutionOrder<CombatantBodyStatePresentationService>(COMBATANT_STATE_ORDER);
            Container.BindInterfacesAndSelfTo<CombatantHealthBarPresentationService>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<CombatantHealthBarPresentationService>(COMBATANT_STATE_ORDER);
            Container.BindInterfacesAndSelfTo<StaggerStarsPresentationService>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<StaggerStarsPresentationService>(STAGGER_STARS_ORDER);
            Container.BindInterfacesAndSelfTo<DeathShatterPresentationService>()
                .AsSingle()
                .WithArguments(_assets.CharacterMaterial);
            Container.BindExecutionOrder<DeathShatterPresentationService>(DEATH_SHATTER_ORDER);
        }

        /// <remarks>Оверлей мира идёт последним в кадре, иначе показывал бы состояние до работы конвейера чанков.</remarks>
        private void BindDebugUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Container.BindInterfacesAndSelfTo<ChunkBoundaryDisplay>().AsSingle().WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<ChunkBoundaryDisplay>(CHUNK_BOUNDARIES_ORDER);
#endif
            Container.BindInterfacesAndSelfTo<WorldDebugOverlay>().AsSingle();
            Container.BindExecutionOrder<WorldDebugOverlay>(WORLD_OVERLAY_ORDER);
            Container.BindInterfacesAndSelfTo<Crosshair>().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayerVitalsHud>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatDebugOverlay>().AsSingle();
            Container.BindExecutionOrder<CombatDebugOverlay>(COMBAT_OVERLAY_ORDER);
        }
    }
}
