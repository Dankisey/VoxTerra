using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.UI.CombatDebug;
using _Project.Code.Client.UI.Crosshair;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Client.World;
using _Project.Code.Server.Features.Combat;
using _Project.Code.Server.Features.Players;
using _Project.Code.Server.Net;
using _Project.Code.Server.World;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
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
    /// <summary>
    /// Состав игровой сцены: контексты Entitas, раннер систем, сервер, ввод и отображение.
    /// </summary>
    /// <remarks>
    /// Системы и фичи здесь не биндятся: их создаёт SystemsFactory в момент сборки
    /// раннера. В контейнере лежит только то, что системам нужно получить в конструктор.
    ///
    /// Серверная и клиентская половины биндятся обе, потому что разработка идёт от
    /// listen-server: хост — это сервер и клиент в одном процессе. Серверные сервисы
    /// на чистом клиенте существуют, но ничего не делают: события подключения приходят
    /// только серверу, а раннер систем без сервера не тикает.
    /// </remarks>
    public sealed class GameplayInstaller : MonoInstaller
    {
        [SerializeField] private WorldSettings _worldSettings;
        [SerializeField] private TerrainSettings _terrainSettings;
        [SerializeField] private MovementSettings _movementSettings;
        [SerializeField] private PlayerSettings _playerSettings;
        [SerializeField] private SpawnSettings _spawnSettings;
        [SerializeField] private CombatCatalog _combatCatalog;
        [SerializeField] private CharacterPartCatalog _characterCatalog;
        [SerializeField] private WeaponVisualCatalog _weaponVisualCatalog;
        [SerializeField] private CombatAnimationCatalog _combatAnimationCatalog;
        [SerializeField] private CombatVisualCatalog _combatVisualCatalog;
        [SerializeField] private Material _characterMaterial;
        [SerializeField] private Material _areaMaterial;
        [SerializeField] private Material _outlineMaterial;
        [SerializeField] private CharacterAnimationSettings _characterAnimation;
        [SerializeField] private CameraSettings _cameraSettings;
        [SerializeField] private CreatureDebugSettings _creatureDebugSettings;

        public override void InstallBindings()
        {
            BindSimulation();
            BindWorld();
            BindServer();
            BindInput();
            BindPresentation();

            Container.BindInterfacesAndSelfTo<GameplayBootstrap>().AsSingle();
        }

        private void BindSimulation()
        {
            Container.Bind<Contexts>().AsSingle();
            Container.Bind<SystemsFactory>().AsSingle();

            // Настройки лежат в контейнере наравне с сервисами: системы получают их
            // конструктором, а не читают статически.
            Container.Bind<MovementSettings>().FromInstance(_movementSettings).AsSingle();

            Container.Bind<NetworkIdAllocator>().AsSingle();
            Container.Bind<ECSRunner>().AsSingle();

            // NetworkManager берётся через InstanceFinder, а не FromComponentInHierarchy:
            // FishNet помечает его DontDestroyOnLoad в Awake, который благодаря
            // [DefaultExecutionOrder(short.MinValue)] успевает отработать раньше SceneContext.
            // К моменту сборки контейнера объекта в сцене уже нет, и поиск по иерархии падает.
            Container.Bind<NetworkManager>().FromMethod(_ => InstanceFinder.NetworkManager).AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkSimulationClock>().AsSingle();
            Container.BindInterfacesAndSelfTo<NetworkLauncher>().AsSingle();
        }

        /// <remarks>
        /// Мир биндится в контекст сцены, а не проекта: он принадлежит сессии, а не приложению.
        /// Экземпляр один на процесс — в host-билде серверная и клиентская половины смотрят
        /// в один и тот же мир.
        ///
        /// Сервисы с нативной памятью биндятся через <c>BindInterfacesAndSelfTo</c>. При
        /// обычном <c>Bind</c> Zenject не увидит <c>IDisposable</c>, и при выходе из play mode
        /// Unity напишет «A Native Collection has not been disposed».
        ///
        /// Приёмник геометрии выбирается сборкой, а не проверкой в рантайме: у выделенного
        /// сервера нет ни материалов, ни рендерера, а решать это по состоянию сети поздно —
        /// мир строится до того, как соединение поднято.
        /// </remarks>
        private void BindWorld()
        {
            Container.Bind<WorldSettings>().FromInstance(_worldSettings).AsSingle();
            Container.Bind<WorldSeed>().AsSingle();

            // Ёмкость хранилища берётся из настроек, потому что она зависит от радиуса
            // выгрузки, а его перебирают при профилировании.
            Container.BindInterfacesAndSelfTo<ChunkStore>()
                .FromMethod(_ => new ChunkStore(_worldSettings.ChunkSlotCapacity))
                .AsSingle();

            Container.BindInterfacesAndSelfTo<BlockPropertyTables>().AsSingle();
            Container.Bind<IChunkGenerator>().To<TerrainGenerator>().AsSingle();

            // Центры резидентности приходят из обеих половин: сервер держит данные вокруг
            // игроков, клиент — картинку вокруг камеры. На хосте работают оба, и множества
            // нужных чанков объединяются в один мир, а не в два.
            Container.Bind<IChunkResidencySource>().To<PlayerResidencySource>().AsSingle();

#if UNITY_SERVER
            Container.Bind<IChunkMeshSink>().To<NullChunkMeshSink>().AsSingle();
#else
            Container.BindInterfacesAndSelfTo<ChunkViewPool>().AsSingle();
            Container.Bind<IChunkResidencySource>().To<CameraResidencySource>().AsSingle();
#endif

            Container.BindInterfacesAndSelfTo<WorldService>().AsSingle();

            // Конвейер чанков идёт раньше камеры и после того, как известны позиции игроков.
            Container.BindExecutionOrder<WorldService>(-100);
        }

        private void BindServer()
        {
            Container.Bind<NetworkObjectRegistry>().AsSingle();

            // Каталог частей нужен обеим половинам: клиент по нему собирает персонажа,
            // сервер — проверяет запрос смены внешности.
            Container.Bind<CharacterPartCatalog>().FromInstance(_characterCatalog).AsSingle();

            // Параметры рельефа читает только сервер: он превращает их в сообщение и шлёт
            // клиенту. Клиент свой ассет не читает никогда, иначе два ассета в двух
            // процессах разойдутся и сломают инвариант 4.
            Container.Bind<TerrainSettings>().FromInstance(_terrainSettings).AsSingle();

            Container.Bind<PlayerSettings>().FromInstance(_playerSettings).AsSingle();
            Container.Bind<SpawnSettings>().FromInstance(_spawnSettings).AsSingle();
            Container.Bind<CombatCatalog>().FromInstance(_combatCatalog).AsSingle();
            Container.BindInterfacesAndSelfTo<CombatHistory>().AsSingle();

            // За интерфейсом хранилища внешности до вехи M10 стоит заглушка: сохранения нет
            // никогда, игрок всегда получает набор по умолчанию из каталога.
            Container.Bind<IAppearanceStorage>().To<EmptyAppearanceStorage>().AsSingle();
            Container.BindInterfacesAndSelfTo<AppearanceAuthority>().AsSingle();

            Container.Bind<PlayerFactory>().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayerSpawner>().AsSingle();
            Container.BindInterfacesAndSelfTo<WorldSeedBroadcaster>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatContentBroadcaster>().AsSingle();

            // Отладочная смена команды и флага PvP. Живёт на сервере, потому что решение
            // «кто кому враг» принимает он, а не тот, кто нажал клавишу.
            Container.BindInterfacesAndSelfTo<CombatDebugAuthority>().AsSingle();

#if !UNITY_SERVER
            // Приёмник сида — клиентская половина рукопожатия. На хосте сообщение приходит
            // самому себе, и это нормальный путь: присвоение сида идемпотентно.
            Container.BindInterfacesAndSelfTo<WorldSeedReceiver>().AsSingle();
            Container.Bind<CombatContentState>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatContentReceiver>().AsSingle();

            // Зеркало сущностей — тоже клиентская половина. На хосте оно ничего не делает:
            // серверные сущности игроков там уже есть.
            Container.Bind<ClientEntityRegistry>().AsSingle();
            Container.BindInterfacesAndSelfTo<ClientEntityMirror>().AsSingle();
#endif
        }

        private void BindInput()
        {
            Container.Bind<InputHistory>().AsSingle();
            Container.Bind<CameraSettings>().FromInstance(_cameraSettings).AsSingle();
            Container.Bind<CombatCameraInputState>().AsSingle();
            Container.BindInterfacesAndSelfTo<MouseLook>().AsSingle();
            Container.BindInterfacesAndSelfTo<DesktopInputSource>().AsSingle();
            Container.BindInterfacesAndSelfTo<CursorLock>().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalInputSender>().AsSingle();

#if !UNITY_SERVER
            // Отладочная клавиша смены внешности. В вехе M9 её заменит экран редактора
            // персонажа, а канал запроса останется тем же.
            Container.BindInterfacesAndSelfTo<AppearanceDebugKey>().AsSingle();

            // Отладочные клавиши команды и PvP: без них таблица PvP вдвоём не проверяется.
            Container.BindInterfacesAndSelfTo<CombatDebugKeys>().AsSingle();
#endif
        }

        private void BindPresentation()
        {
            Container.BindInterfacesAndSelfTo<FollowCamera>().FromComponentInHierarchy().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalPlayerCameraBinder>().AsSingle();

            // Порядок кадрового прохода задан явно: сначала камера получает цель,
            // потом следует за ней. Полагаться на порядок исполнения скриптов Unity
            // здесь нельзя — он не гарантирован.
            Container.BindExecutionOrder<LocalPlayerCameraBinder>(0);
            Container.BindExecutionOrder<FollowCamera>(100);

#if !UNITY_SERVER
            // Сборка персонажа — чистое отображение, на выделенном сервере её нет.
            Container.Bind<CharacterAssembler>()
                .FromMethod(_ => new CharacterAssembler(_characterCatalog, _characterMaterial, _outlineMaterial))
                .AsSingle();

            // Материал у оружия тот же, что у частей тела: цвет приезжает вершинами меша,
            // и второй материал ради этого не нужен.
            Container.Bind<WeaponAssembler>()
                .FromMethod(_ => new WeaponAssembler(_weaponVisualCatalog, _characterMaterial))
                .AsSingle();
            // Каталог отображения боя: по номеру анимации из боевого каталога находит клип.
            // Числа боя он не содержит и в хэш контента не входит.
            Container.Bind<CombatAnimationCatalog>().FromInstance(_combatAnimationCatalog).AsSingle();

            // Каталог мира боя: модели снарядов и вид областей. Тоже чистая косметика —
            // симуляция знает только номера, и в хэш контента он не входит.
            Container.Bind<CombatVisualCatalog>().FromInstance(_combatVisualCatalog).AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterViewRegistry>().AsSingle();
            Container.BindInterfacesAndSelfTo<ProjectilePresentationService>()
                .AsSingle()
                .WithArguments(_combatVisualCatalog, _characterMaterial);

            // Области зон рисуются своим прозрачным материалом: он unlit, потому что подсветка
            // поверх мира не имеет права уходить в тень вместе с ним.
            Container.BindInterfacesAndSelfTo<ZonePresentationService>()
                .AsSingle()
                .WithArguments(_combatVisualCatalog, _areaMaterial, _characterMaterial);
            Container.BindInterfacesAndSelfTo<CombatFeedbackPresentationService>()
                .AsSingle();

            // Искры парирования — тем же материалом областей: вспышка обязана светиться
            // сама, а не уходить в тень вместе с миром.
            Container.BindInterfacesAndSelfTo<ParrySparkPresentationService>()
                .AsSingle()
                .WithArguments(_combatVisualCatalog, _combatAnimationCatalog, _areaMaterial);

            // Шагатель: правит кости после аниматора и до подтяжки торса.
            Container.Bind<CharacterAnimationSettings>().FromInstance(_characterAnimation).AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterRigDriver>().AsSingle();

            // Существа вехи M6 живут только у клиента: их собирает тот же материал, что
            // части игрока, а по миру их гоняет отладочный водитель — ИИ появится в M7.
            Container.Bind<CreatureAssembler>()
                .FromMethod(_ => new CreatureAssembler(_characterMaterial))
                .AsSingle();
            Container.Bind<CreatureDebugSettings>().FromInstance(_creatureDebugSettings).AsSingle();
            Container.BindInterfacesAndSelfTo<CreatureDebugDriver>().AsSingle();

            // Порядок кадрового прохода задан явно. Сначала стопы встают в свои точки мира,
            // потом по костям подтягивается торс, и только потом камера следует за телом.
            Container.BindExecutionOrder<CharacterRigDriver>(40);
            Container.BindExecutionOrder<CharacterViewRegistry>(50);

            // Водитель существ двигает корень в обычном проходе, а позу кладёт в позднем —
            // после персонажей, но до камеры: камере до существа дела нет.
            Container.BindExecutionOrder<CreatureDebugDriver>(60);

            // Оверлей читает числа конвейера чанков, поэтому идёт последним в кадре:
            // иначе он показывал бы состояние до работы WorldService.
            Container.BindInterfacesAndSelfTo<WorldDebugOverlay>().AsSingle();
            Container.BindExecutionOrder<WorldDebugOverlay>(1000);

            // Прицел: середина экрана и есть направление луча прицеливания, поэтому
            // считать ему нечего и настроек у него нет.
            Container.BindInterfacesAndSelfTo<Crosshair>().AsSingle();

            // Боевой оверлей читает снимок владельца, который мост обновляет в тике,
            // а не в кадре, поэтому порядок ему безразличен — но пусть идёт рядом
            // с соседом по углу экрана.
            Container.BindInterfacesAndSelfTo<CombatDebugOverlay>().AsSingle();
            Container.BindExecutionOrder<CombatDebugOverlay>(1001);
#endif
        }
    }
}
