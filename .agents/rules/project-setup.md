---
paths:
  - "Packages/**"
  - "Assets/packages.config*"
  - "Assets/NuGet.config*"
  - "ProjectSettings/**"
  - "Assets/Plugins/**"
  - "**/*.asmdef"
  - "**/*.asmref"
  - "Jenny/**"
  - "Jenny.properties"
  - "Jenny-Gen.bat"
  - "Assets/_Project/Scenes/**"
  - "Assets/AddressableAssetsData/**"
  - "Assets/_Project/Code/Shared/Infrastructure/**"
  - "Assets/_Project/Code/Editor/Content/**"
  - "Assets/_Project/Resources/ProjectContext.prefab"
---

<a id="стек-и-устройство-проекта"></a>

# Project stack and layout

A new library or replacement requires explicit user approval: explain purpose, alternatives, and cost first; then install and update this table. Do not use ready-made voxel engines.

<a id="установлено"></a>

## Installed

| Purpose | Solution | Version |
|---|---|---|
| Engine / renderer | Unity / URP | 6000.3.22f1 / engine package |
| Gameplay / ECS API generation | Entitas / Jenny | 1.14.1 |
| Replication codec generator | Microsoft.CodeAnalysis.CSharp, only for building `Tools/ReplicationGenerator`; not shipped | 4.3.0 (Unity 6000.3 Roslyn); added 2026-10-10 |
| DI | Extenject | 9.2.1 |
| Async | UniTask | 2.5.11 |
| UI, meta, services | R3 / ObservableCollections.R3 | 1.3.1 / 3.3.4 |
| NuGet installation | NuGetForUnity | 4.5.0 |
| R3 dependencies | System.Runtime.CompilerServices.Unsafe / System.Collections.Immutable | 6.0.0 / 6.0.0; added 2026-09-28 |
| Content | Addressables | 4.0.1 |
| Tweens | PrimeTween | 1.4.11 |
| Text | TextMeshPro | inside com.unity.ugui |
| Inspector | SaintsField | 5.25.12 |
| Network | FishNet, free core | 4.7.2 |
| Disk | MemoryPack | 1.21.4 |
| Voxel jobs | Burst / Mathematics / Collections | 1.8.30 / 1.3.3 / 2.6.8 |
| Input | new Input System | 1.20.0 |
| Editor from terminal | Unity CLI / com.unity.pipeline | 1.0.0-beta.8 / 0.8.0-exp.1; updated 2026-09-28 |
| MCP Editor bridge | com.coplaydev.unity-mcp | Git v10.0.0; installed 2026-09-28 |

- Base versions agreed on 2026-08-23. Noise: Unity.Mathematics.noise.snoise with custom octaves. Navigation: custom voxel A*.
- R3 is forbidden in gameplay ECS; use systems and [Event]. Async code uses UniTask. Task and async void restrictions: [code-style.md](code-style.md).
- FishNet handles network serialization; MemoryPack handles disk. Network prefabs come from Assets/DefaultPrefabObjects.asset; other assets use Addressables. Resources/ is only for assets needed synchronously at startup.
- PrimeTween comes from npmjs.org, scope com.kyrylokuzyk. Do not use UniText or third-party text assets.
- Pin Git packages in Packages/manifest.json to a tag or commit (`#v10.0.0`, `#<hash>`). Without it, every Resolve pulls the default branch. Update the tag with a build check.
- VisualScripting, ai.assistant, ai.inference, and collab-proxy were removed. ai.navigation is still installed; NavMesh is not used.

<a id="сборки-и-ресурсы"></a>

## Assemblies and assets

User code and assets live in Assets/_Project/. Namespaces follow the path from Assets/, such as _Project.Code.Shared.Gameplay.Features.Movement.Systems.

Split large shared folders by role and place each file in its role's folder. Feature code stays in `Features/<Name>`; do not create common folders for all systems or components.

| Folder | Roles |
|---|---|
| `Shared/Combat` | `Definitions`: definition assets; `Content`: catalog, hash, ids, limits; `Validation`; `Actions`: action phases and state; `InputRules`, `Triggers`; `Effects`, `LastingEffects`; `Targeting`: target selection and hit requests; `Aiming`: aim and rays; `Hitboxes`: body shapes and history |
| `Shared/Net` | See [net-layer.md](net-layer.md#граница-и-размещение) |
| `Client/Presentation/Combat` | `Actions`, `Weapons`, `Feedback` (numbers, sparks, predicted hit), `Projectiles` (including stuck arrows), `Zones`, `Death`, `Stagger`, `Combatants` (body, health bar, outline); shared visual catalog and meshes at the root |
| `Client/Presentation/Characters` | `Locomotion`: stepper and gait; `Climb`, `Glide`, `Actions`, `Humanoids`, `Rig`: assembly and bones; `Poses`: shared frame assembler; character view at the root |
| `Editor/Poses` | `Editing`: track inspector; `Preview`: window and playback; `Stands`: stand scenes; `Plays`: preview scenarios |

| Assembly | References |
|---|---|
| _Project.Shared | Cannot see Client or Server |
| _Project.Client | Shared |
| _Project.Server | Shared |
| _Project.EntryPoint | Shared, Client, Server |
| _Project.Editor | All project assemblies; Editor only |
| _Project.Tests | Shared, Client, Server, EntryPoint, Editor; edit-mode |

- Shared, Client, and Server enable allowUnsafeCode for the voxel layer.
- The host includes Client and Server. UNITY_SERVER excludes client DI setup, but Client.dll and visual dependencies of the shared Gameplay scene/GameplayAssets still ship in the server build.
- Source plugins under Assets/Plugins/ need an asmdef. Entitas uses DLLs; Zenject and FishNet already have asmdefs.
- AddressablesResources/: loadable content. Settings/: settings. Art/: models, materials, shaders. Prefabs/: prefabs. Scenes/: scenes.
- Bootstrap.unity is the first build scene and the Play entry point. Unity does not retain the Play startup scene between Editor launches. `Editor/Content/PlayModeStartScene` assigns Bootstrap on load and before entering Play if no scene is selected. Without it, Play from an open Gameplay scene is dead: SceneContext waits for ContentStartup and no session can start. Bootstrap is a plain startup scene without game assets and stays loaded for the app lifetime. `ContentStartup` prepares catalogs and dependencies, loads the NetworkManager prefab (Tugboat, default port 7770), and `SessionCoordinator` loads addressable Menu.unity or Gameplay.unity additively. The game scene contains SceneContext with GameplayInstaller, FollowCamera, and directional light; it is loaded for one session and unloaded on exit. Ground is the voxel world.
- `GameplayAssets` references game settings and materials. `ConfigLoader` loads and holds this root before GameplayInstaller is created. The installer has no direct config references. The app context is Resources/ProjectContext.prefab.
- Gameplay saves `SceneContext._autoRun = false`; the NetworkManager prefab saves FishNet `_startOnHeadless = false`. DI starts after scene load and activation; networking starts after Gameplay initialization. `UNITY_SERVER && !UNITY_EDITOR` auto-starts only the server; this build rejects `-host`/`-connect`. Desktop opens the menu unless `-host`/`-connect` are given.
- ScriptableObjects in Settings/ are addressable with the shared `configs` label; the regular profile is local. Remote delivery needs a CDN URL and remote catalog; see [debts.md](../docs/debts.md). Addressables settings: Assets/AddressableAssetsData/.
- Content setup: `VoxTerra > Content > Configure Addressables`. Separate bundle build: `Build Addressables`. Root: Settings/Content/GameplayAssets.asset (`configs/gameplay`); scenes: `scenes/gameplay`, `scenes/menu`; NetworkManager prefab: `prefabs/network-manager`. UI layouts and styles live in `Assets/_Project/UI/`; PanelSettings is a config in `Settings/UI/`. The generator removes direct SO references from the game scene and Player.prefab rig.
- Game version (`PlayerSettings.bundleVersion`, shown in the main menu): `0.M.S` plus `a` while the step is not accepted, for example `0.9.3a` for M9 step 3; for a rework step such as `9.7R30`, S is the number before `R` (`0.9.7`). `0` stays until MVP is closed. Set it when a step starts and drop `a` when the user accepts it. The join handshake compares `BuildVersionReader`, which adds the short git hash.
- `PlayerBuild`: `_Project > Build Windows Player` → `Builds/VoxTerra.exe`, subtarget Player; `_Project > Build Windows Release` → `ReleaseBuilds/VoxTerra/VoxTerra.exe` (git-ignored, separate from `Builds/`), a non-development Player for other testers, rebuilt from an emptied folder. Players launch in borderless fullscreen at the monitor resolution through `DisplayModeStarter`, ignoring the window mode Unity saved in the registry, unless `-screen-*` arguments are given; the [settings step](../docs/current-work.md#настройки) replaces it with a saved mode; `_Project > Build Windows Dedicated Server` → `Builds/Server/VoxTerraServer.exe`, subtarget Server. Player and server builds use development/Mono, include only enabled Build Settings scenes, and check BuildReport. Server needs the matching Editor version's Windows Dedicated Server module. FishNet defines `FISHNET;FISHNET_V4` for Server. Build roles sequentially with current Addressables; do not put a client catalog in the server build.
- `GraphicsRingBufferBuild` sets a 64 MiB graphics ring through output `boot.config` after a Windows x64 Player build; skips Server. Reason and check: [unity-editor.md](../pitfalls/unity-editor.md#graphics-ring-buffer-при-запуске-клиента).
- Since 2026-10-09, Windows x64 uses Vulkan as the main API and Direct3D11 as fallback; Direct3D12 remains for comparison. Auto Graphics API is off; the Editor has restarted on Vulkan. Decision and validation scope: [architecture.md](../decisions/architecture.md#графический-api-windows). Narrow DBufferClear preservation: [unity-editor.md](../pitfalls/unity-editor.md#dbufferclear-не-поддерживается-на-vulkan).

## Editor bridge

- MCP uses stdio; the local Editor bridge uses port 6400. MCP client config is outside the repository.
- Switch transport through the package's config tool; do not edit preferences or TOML by hand. Do not connect a second Unity MCP provider before debugging.
- Follow the installed `unity-cli` skill for Editor commands when available. Check actual output and the [Editor pitfalls](../pitfalls/unity-editor.md) before debugging.
- Command diagnostics and limits: [unity-editor.md](../pitfalls/unity-editor.md). Package installation: [packages.md](../pitfalls/packages.md).

<a id="локальные-изменения-библиотек"></a>

## Local library changes

Recheck after updates:

- Assets/Plugins/Zenject/Source/Factories/Pooling/Util/{ListPool,HashSetPool,DictionaryPool}.cs: removed [RuntimeInitializeOnLoadMethod] ResetStaticValues(). Unity 6 does not call it in generic classes and reports errors.
- Zenject OptionalExtras was not imported; take the needed part from 9.2.1 if required.
- FishNet Demos was removed.
- Jenny uses "rollForward": "LatestMajor" in Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json; restore after updates. Run order: [entitas-components.md](entitas-components.md).
