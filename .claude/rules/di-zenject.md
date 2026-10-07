---
paths: ["**/*Installer.cs", "**/Installers/**", "**/EntryPoint/**", "Assets/_Project/Resources/ProjectContext.prefab", "Assets/_Project/Scenes/**"]
---

# Внедрение зависимостей

Грабли: `.claude/pitfalls/fishnet.md` (спавн FishNet), `.claude/pitfalls/third-party.md` (Zenject). Решения: `.claude/decisions/architecture.md`.

## Контексты и внедрение

- `ProjectContext` (`Assets/_Project/Resources/ProjectContext.prefab`) — сервисы на срок приложения: `IAssetsLoader` / `AssetsLoader`, `AddressablesUpdateService`, `ISceneLoader` / `AddressableSceneLoader`, `ConfigLoader`, фабрика и пулы обычных объектов.
- Асинхронная подготовка контента выполняется в `ContentStartup` из Bootstrap, которая остаётся обычной опорной сценой без игровых ресурсов. В Gameplay `SceneContext._autoRun = false`: ContentStartup ожидает Additive-загрузку, вызывает SetActiveScene для уже загруженной Gameplay, затем `SceneContext.Run()` и `Resolve<SceneKernel>().Initialize()`. Инициализация ядра идемпотентна; запись о готовности идёт после неё. Конструкторы и ResolveRoots создают процедурные объекты уже в Gameplay. `InstallBindings` синхронен: GameplayInstaller получает готовый `GameplayAssets` через ConfigLoader.
- FishNet `_startOnHeadless = false` не позволяет NetworkManager.Start запустить сеть раньше DI. Владелец запуска — NetworkLauncher.Initialize: `-host` и `-connect` выбирают прежние режимы; `UNITY_SERVER && !UNITY_EDITOR` без них автоматически поднимает сервер после инициализации игровой сцены.
- `SceneContext` — зависимости сцены и сессии: контексты Entitas, раннер, отображение, мир. При смене сцены они пересоздаются; конфиги и prefab-зависимости освобождаются после всех использующих их сервисов и объектов.
- В ProjectContext включай `EnsureDeterministicDestructionOrderOnApplicationQuit`: при выходе и остановке Play Zenject сначала завершает SceneContext в обратном порядке загрузки, затем ProjectContext. Сервисы сцены освобождаются до ConfigLoader/AssetsLoader; `BindDisposableExecutionOrder` задаёт порядок только внутри своего контейнера.
- При обычной смене сцен ожидай завершение `ISceneLoader.LoadAsync` / `UnloadAsync`: настройка OnApplicationQuit здесь не применяется, а Zenject не ожидает асинхронную работу из `IDisposable.Dispose`.
- Обычные классы получают зависимости конструктором; `MonoBehaviour` — методом `[Inject] Construct(...)`, без внедрения в поля.
- Сервис с `IInitializable`, `ITickable`, `ILateTickable` или `IDisposable`: `BindInterfacesAndSelfTo<T>().AsSingle()`. Обычная зависимость: `Bind<T>().AsSingle()`.
- Компонент сцены: `FromComponentInHierarchy().AsSingle()`.
- Системы и фичи не биндятся: их создаёт `SystemsFactory.Get<T>()`. Контейнер содержит их зависимости.
- FishNet не запускает Zenject injection при спавне. Фабрика передаёт зависимости через `LinkEntity`; при необходимости вызывает `DiContainer.InjectGameObject` явно.
- Порядок `ITickable` и `ILateTickable` задаётся `Container.BindExecutionOrder<T>(order)`, без зависимости от порядка биндингов или скриптов Unity.

## Состояние и диагностика

- Игровое состояние — компоненты Entitas; глобальные счётчики — `[Unique]`, не поля сервиса и не статика.
- Единственное исключение — нативный кэш вокселей `ChunkStore`; см. `voxel-world.md`.
- При `NullReferenceException` в системе проверь `SceneContext`, инсталлер, биндинг зависимости и создание через `SystemsFactory`.
