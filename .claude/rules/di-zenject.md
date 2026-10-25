---
paths: ["**/*Installer.cs", "**/Installers/**", "**/EntryPoint/**", "Assets/_Project/Resources/ProjectContext.prefab", "Assets/_Project/Scenes/**"]
---

<a id="внедрение-зависимостей"></a>

# Dependency injection

Pitfalls: `.claude/pitfalls/fishnet.md` (FishNet spawn), `.claude/pitfalls/third-party.md` (Zenject). Decisions: `.claude/decisions/architecture.md`.

<a id="контексты-и-внедрение"></a>

## Contexts and injection

- `ProjectContext` (`Assets/_Project/Resources/ProjectContext.prefab`) holds app-lifetime services: `IAssetsLoader` / `AssetsLoader`, `AddressablesUpdateService`, `ISceneLoader` / `AddressableSceneLoader`, `ConfigLoader`, the factory and pools for regular objects, and session services: `SessionCoordinator` (`ISessionControl`), `NetworkManagerLoader`, scene loaders, `PlayerProfileStore`, `SavedServerStore`, `ProcessKey`, `SessionEndNotice`, `ServerSessionSettings`. Scene installers bind their own `MenuScreenStack`, screen Views and ViewModels, and a transient `ElementBinder` (one per View); `MenuInstaller` initializes `MainMenuView` last, because it opens the other screens.
- `ContentStartup` prepares content asynchronously from Bootstrap, which remains a plain startup scene without game assets, loads the NetworkManager prefab, and hands off to `SessionCoordinator`. Gameplay uses `SceneContext._autoRun = false`: `GameplaySceneLoader` awaits additive loading, calls SetActiveScene, then `SceneContext.Run()` and `Resolve<SceneKernel>().Initialize()`. Kernel initialization is idempotent. Constructors and ResolveRoots create procedural objects in Gameplay. `InstallBindings` is synchronous: GameplayInstaller gets ready `GameplayAssets` through ConfigLoader. The Menu scene runs its own SceneContext with `MenuInstaller` under ProjectContext.
- FishNet `_startOnHeadless = false` (on the NetworkManager prefab) prevents networking from starting before DI. `SessionCoordinator` starts networking only after Gameplay initialized all its `IInitializable` instances. Modes and startup guards: `net-layer.md`.
- `SceneContext` holds scene and session dependencies: Entitas contexts, runner, presentation, world. Recreate them on scene changes. Release configs and prefab dependencies after all services and objects that use them.
- `GameplayInstaller` combines `SharedGameplayInstaller` (shared data/world/network), `ServerGameplayInstaller` (authority/factories), and, only without `UNITY_SERVER`, `ClientGameplayInstaller` (input/camera/presentation). These are plain C# installers in one container; no extra scene components. Desktop registers both roles for host mode and the full Features graph. Server ECS runs only while the server is started. Bind `GameplayBootstrap` last to preserve Initialize/TearDown order. `WorldService` keeps Tick −100 and Dispose int.MaxValue.
- Enable `EnsureDeterministicDestructionOrderOnApplicationQuit` in ProjectContext. On app exit or leaving Play mode, Zenject tears down SceneContexts in reverse load order, then ProjectContext. Scene services are disposed before ConfigLoader/AssetsLoader. `BindDisposableExecutionOrder` controls order only within its own container.
- For normal scene changes, await `ISceneLoader.LoadAsync` / `UnloadAsync`. The OnApplicationQuit setting does not apply here, and Zenject does not await async work from `IDisposable.Dispose`.
- `GameplayInstaller` first installs `SharedCalculatorsInstaller`, `ServerCalculatorsInstaller`, and, outside `UNITY_SERVER`, `ClientCalculatorsInstaller`, then the role installers. Stateless helpers, immutable registries, and infrastructure owners have scene `AsSingle` bindings. Per-player prediction builders/runners and per-character pose scratch are separate objects; configuration assets require no injection.
- Plain classes use constructor injection. `MonoBehaviour` uses an `[Inject] Construct(...)` method, not field injection.
- Services with `IInitializable`, `ITickable`, `ILateTickable`, or `IDisposable`: `BindInterfacesAndSelfTo<T>().AsSingle()`. Other dependencies: `Bind<T>().AsSingle()`.
- Scene components: `FromComponentInHierarchy().AsSingle()`.
- Zenject also injects into unregistered scene MonoBehaviours. For the client FollowCamera in the shared Gameplay scene, exclude `[Inject]` under UNITY_SERVER; its Awake disables Camera/AudioListener. Missing client bindings alone do not protect these components.
- Do not bind systems or features. `SystemsFactory.Get<T>()` creates them; the container holds their dependencies.
- FishNet does not run Zenject injection on spawn. Server spawn and client mirror factories explicitly inject clones before linking. Headless injects only shared bridge/replicator components. Procedural view factories inject added components before `Bind`; `CreatureRigView` initializes its serialized rig from `InjectCalculators`, after its collaborators arrive, rather than from `Awake`.
- Set `ITickable` and `ILateTickable` order through `Container.BindExecutionOrder<T>(order)`, independent of binding order or Unity script order.

<a id="состояние-и-диагностика"></a>

## State and diagnostics

- Game state lives in Entitas components. Global counters use `[Unique]`, not service fields or static state.
- The only exception is the native voxel cache `ChunkStore`; see `voxel-world.md`.
- For a `NullReferenceException` in a system, check `SceneContext`, the installer, the dependency binding, and creation through `SystemsFactory`.
