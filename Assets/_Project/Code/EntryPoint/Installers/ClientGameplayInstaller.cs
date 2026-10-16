#if !UNITY_SERVER
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using _Project.Code.Client.Presentation.WorldDebug;
#endif
using _Project.Code.Client.UI.CombatDebug;
using _Project.Code.Client.UI.Crosshair;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Client.UI.Vitals;
using _Project.Code.Client.World;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World.Meshing;
using _Project.Code.Shared.World.Streaming;
using Zenject;

namespace _Project.Code.EntryPoint.Installers
{
    /// <summary>Ввод, клиентское сетевое состояние и отображение.</summary>
    public sealed class ClientGameplayInstaller : Installer<GameplayAssets, ClientGameplayInstaller>
    {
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
        private const int BODY_SHAPES_ORDER = 121;
        private const int WORLD_OVERLAY_ORDER = 1000;
        private const int COMBAT_OVERLAY_ORDER = 1001;

        private readonly GameplayAssets _assets;

        public ClientGameplayInstaller(GameplayAssets assets)
        {
            _assets = assets;
        }

        public override void InstallBindings()
        {
            BindWorld();
            BindInput();
            BindCamera();
            BindClientHandshake();
            BindInputDebugKeys();
            BindCharacters();
            BindCombatPresentation();
            BindCreatures();
            BindMobs();
            BindCombatants();
            BindDebugUI();
        }

        private void BindWorld()
        {
            Container.BindInterfacesAndSelfTo<ChunkViewPool>().AsSingle();
            Container.Bind<IChunkResidencySource>().To<CameraResidencySource>().AsSingle();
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
            Container.BindInterfacesAndSelfTo<ClientEntityMirror>().AsSingle();
        }

        private void BindInputDebugKeys()
        {
            Container.BindInterfacesAndSelfTo<NetworkDebugKeys>().AsSingle();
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
            Container.Bind<GliderWingAssembler>()
                .AsSingle()
                .WithArguments(_assets.CharacterAnimation);
            Container.BindInterfacesAndSelfTo<UpdraftStreakEmitter>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.Bind<CharacterAnimationSettings>().FromInstance(_assets.CharacterAnimation).AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterViewRegistry>().AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterRigDriver>().AsSingle();
            Container.BindExecutionOrder<CharacterRigDriver>(CHARACTER_RIG_ORDER);
            Container.BindExecutionOrder<CharacterViewRegistry>(CHARACTER_VIEWS_ORDER);
        }

        /// <remarks>Области и искры рисуются unlit-материалом: подсветка не должна уходить в тень вместе с миром.</remarks>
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

        /// <remarks>Отладочный водитель — клиентский инструмент проверки походок глазами; в симуляции и сети его существ нет.</remarks>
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
        /// Полоска здоровья рисуется unlit-материалом областей: она не уходит в тень вместе с миром.
        /// Кубики смерти рисуются материалом тела: они и есть тело.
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
            Container.BindInterfacesAndSelfTo<CombatantShapeDisplay>().AsSingle().WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<CombatantShapeDisplay>(BODY_SHAPES_ORDER);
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
#endif
