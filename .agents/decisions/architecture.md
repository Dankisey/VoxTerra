<a id="архитектура-сеть-и-инструменты"></a>

# Architecture, network, and tools

On 2026-10-24, the user chose VoxTerra as the project name: Vox highlights voxels; terra suggests a large world and a connection to Terraria. The user accepted the known VOXTERRA voxel-project name overlap. Rename the Unity product, tools, build outputs, local project folder, and GitHub repository together; preserve asset GUIDs, gameplay data, and existing work. Verify documentation links, generator checks, Unity compilation/tests, and Windows Player/Server builds.

<a id="сборки-и-ecs"></a>

## Assemblies and ECS

- `Client → Shared`, `Server → Shared`; no reverse references. asmdef files enforce boundaries at compile time. Client still enters headless builds because EntryPoint, GameplayAssets, and the shared scene reference it. Excluding it needs a separate content split.
- Client reads devices; Shared applies input commands. Server and replay run the same code. Input is intent for a tick, not a final world-space direction.
- Contracts do not access contexts; components do not inherit network types. Bridges and the sync layer connect data; the replicator is separate.
- R3 is only for UI, meta, and services. ECS systems and `[Event]` already handle reactions; a second mechanism would hide processing order.

User choice on 2026-10-15 after the pattern-matching audit: consolidate repeated support for open type families into handlers by role, keeping data passive. ECS systems with components/typed requests still execute mechanics. The goal is to avoid maintaining one type list in several consumers. Local `is`/`as`, enum switches over closed state, and math tables are allowed. Do not add a universal registry. If a capability contract already exists, consumers use it instead of another type list.

First accepted use: `KatanaHitPredictor` reads each instruction's volume through the existing `TryGetStrikeVolume`, as the server does. Hit judgment and tick are unchanged. Input was accepted as a separate stage: [input rule modules](combat.md#модули-правил-ввода). Projectile prediction extends existing modules: [contract](combat.md#контракт-предсказания-снарядов). Preview and unknown visual-type diagnostics were accepted. The full weapons/player-mode contract was deferred by the user to M10. For the common four-direction duplicate, the user accepted option 1 on 2026-10-15 (“continue”): expose the existing `EnemySideFinder.FixedDirectionOf(uint)` and call it from `RangedAttackActivityData.PointAtPreferredDistance` instead of a private copy. Keep the table and arithmetic order; consumers keep their different fallback thresholds. No new classes or registry. Navigation R16 is outside this change.

User choice on 2026-10-15 for Weapons/player modes: “1 now, leave 2 for M10.” Current option 1 is limited to `VisibleActionDefinitionFinder`: read the weapon definition by the supplied ID; a temporary `CombatActionState` holds only ActionId/ComboIndex; existing `PlayerPlayingAction.Of` gets melee/bow casts and current AbilitySlots. The goal is to remove the repeated definition-selection table. No new modules/registries. Shared resolver, ButtonOf, Starter/Advancer, Bridge weapons 1/2, input/combo/charge/dodge, DefinitionId/VisibleCombatAction, networking, and replay stay unchanged.

Separate Weapon IDs/mode, multiple weapon instances, Switch+Primary in one tick/replay, and the active action/DefinitionId source for presentation are M10 planning questions, not a selected design. Remaining work is in the existing [“Weapon in hand” debt](../docs/debts.md#бой-и-прогрессия); current criteria and acceptance are in R24.

User choice on 2026-10-24: use instance classes and methods by default, even for stateless calculators. Static use must provide a concrete benefit or satisfy a language/framework contract; having no state or causing no immediate harm is insufficient. Burst compatibility and multithreading are not blanket exemptions. After the first lasting-effect increment, the user approved the entire project-owned static audit in one pass, including simulation, Client, Editor, and Burst; third-party and generated output are outside direct edits. Ordinary helpers use constructor injection through Zenject; configuration assets remain passive data. Verification and user acceptance of the full pass are pending; the first increment's results are only a baseline. Execution rule: [code-style.md](../rules/code-style.md#структура-и-имена).

The scene owns stateless helper chains, immutable module registries, and infrastructure through the calculator installers. Prediction builders/runners and character pose scratch remain separate per owner. Scoped Editor/test `AuthoringComposition` is a composition root, not a runtime service locator. Retained static contracts are constants-only holders, FishNet extension/comparer adapters (the `SnapshotCodec` body is an instance), Unity menu/init callbacks, operators, and nine generic `CombatActionDefinitionExtensions` wrappers that preserve the derived fluent return type while instance setters perform the writes. This avoids nine duplicate derived overrides; it is not a general extension-method exemption. Test statics are limited to required NUnit providers and menu callbacks.

<a id="сервер-и-fishnet"></a>

## Server and FishNet

Simulation is authoritative at 30 Hz; clients predict only themselves. Development starts with a listen-server: server and local client in one process. Moving back from client authority would require rewriting simulation.

FishNet was chosen for rollback prediction, lag compensation, and open-world observers. Mirror's prediction support was judged insufficient at selection time. Photon Fusion would compete with Entitas for state ownership; Photon Quantum would replace Entitas with its ECS. These options were rejected.

**User choice on 2026-10-09:** a moderate split into shared, server, and client composition while keeping the standard FishNet host. Three C# installers run in one container; mode selection, network startup, and H/J are separate. Windows Dedicated Server was tested with two separate clients and accepted by the user. Independent local state copies, two NetworkManagers, and a server thread are deferred: their current cost is not justified by separate startup. Host shared-state behavior remains. Network acceptance must also use a dedicated server with separate clients. Discuss the result and risks before each stage.

`TimeManager.PhysicsMode = Unity`: TimeManager would run Physics.Simulate in the network tick for Rigidbody, which simulation does not use. Disabled would stop trigger events outside replay. Collider queries do not depend on this mode.

<a id="сессия-и-подключение"></a>

## Session and connection

User choices on 2026-10-24 for M9:

- **IP only.** Internet play uses a virtual LAN (Radmin VPN), which avoids NAT problems without new libraries. Relay/NAT traversal stays open in debts.
- **Scenes Bootstrap → Menu → Gameplay.** Gameplay lives for one session; unloading its SceneContext releases session state. A single scene with a child container would need manual reset of scene objects and leaks state more easily.
- **Strict handshake** in a FishNet `Authenticator` before spawn: build version, replication schema fingerprint, and combat content hash must match exactly. A mismatch otherwise breaks packet parsing mid-game.
- **Identity:** a client-side GUID created at first launch is the account and source of truth (later linked to Steam); the nickname is a changeable display name. A second connection with an online GUID is rejected. `-profile N` separates two windows on one machine. Login with password waits for M12 disk storage: in RAM it would reset with the host.
- **Closed until opened (2026-10-25).** A host session listens from the start, and `JoinGate` rejects other clients with `SessionNotOpen` until the host opens it. Starting the listener later would need a server restart, which drops the host's own client. Cost: the Windows firewall asks on the first Play, even solo. If the default port is busy, the host takes the next free one.
- **No pause.** Game time is FishNet `TimeManager.Tick`, which advances on unscaled time. Stopping ECS ticks would expire every tick-stamped timer at once; a real pause needs a separate game tick counter mapped into prediction and lag compensation. **Revisit** if playtests show a solo pause is needed.

<a id="общая-ось-времени"></a>

## Shared time axis

Accepted on 2026-08-29: `AdvanceSimulationTickSystem` gets `TimeManager.Tick` through `ISimulationClock`. “Now” within a step is `InputCommand.ClaimedTick`.

The claimed tick is the player's own smoothed axis: one `ClaimedTickKeeper` on the owner gives previous + 1 per command and snaps to `LocalTickToTick` only beyond a small distance. Reason: FishNet reassigns the client `Tick` on every timing update, so honest raw claims skipped or repeated ticks, and exact-tick triggers (`PhaseDelayTriggerModule`) lost or doubled strikes. One shared keeper fixes the cause for every consumer of the claimed tick.

The server steps each remote player exactly once per server tick (the Overwatch / Rocket League scheme); the simulation only asks for a step. `RemoteStepInputPicker` supplies the input: the next fresh real command, else a fill from the last real command without presses; stale or extra commands are absorbed and their presses carried. Each step claims the previous claim + 1, so the server axis never repeats or skips; `RemoteInputSanitizer` validates the client claim (window, snap). `DropExcessiveReplicates` is off so FishNet's second dequeue lets the queue catch up after a starved tick. Cost: a starved tick mispredicts for the owner and reconcile corrects it; claims are one tick off until the queue catches up.

InputCommand.Tick remains FishNet's local number for the queue and reconcile; never restamp it. The old three axes caused TooOld, lost arrows, and endless deadlines. Regression: CombatTimeAxisTests.

<a id="репликатор-компонентов"></a>

## Component replicator

User decision on 2026-10-01, implemented on 2026-10-02: `[Replicated]` marks observer data. EntityReplicator on the network prefab sends changes to observers once per tick and a full set to new observers. It writes the client mirror; the host reads the server entity.

Systems/views read components without knowing the replicator. The old SyncVars, write system, bridge method, and view repeated every field for every fighter type. A common SyncVar bridge would keep views coupled to networking.

Owner prediction still uses input/reconcile. Hits, parries, projectile spawns, and zones use one-time messages.

Only the server assigns NetworkId; the factory writes EntityReplicator._networkId before spawn. ObjectId, ClientId, and creationIndex are not substitutes.

Player presentation data, user choices on 2026-10-24 (R08): appearance and look moved from bridge SyncVars to `[Replicated]` components, so one delivery path also serves live appearance change and late observers. Player views read the entity through one reader, which holds the only owner/observer difference; the bridge keeps no presentation API. The view hides the character until shape and appearance arrive instead of showing a default model that could flash and rebuild.

Player spawn data, user choices on 2026-10-24 (R09): the bridge keeps no SyncVars; body, step-up, jump speed, and ability loadout are `[Replicated]` components, like mob data, so one delivery path serves spawn, late observers, and later changes. `EntityReplicator._networkId` stays the only SyncVar: the mirror needs it from the first frame to link components. Prediction runs in a plain `PlayerPredictionRunner`; the bridge keeps only FishNet callbacks. Server factory and client mirror completion share one `PlayerStartingStateWriter` with side extras instead of two lists.

Codecs: user choice on 2026-10-09 (R29). A Roslyn source generator writes direct read/write calls for each component on every Shared compilation: no manual step or stale files, compatible with IL2CPP. Netcode for Entities also generates serialization. Rejected options: reflection boxes/allocates per field every tick; FishNet IL weaving would break the component/FishNet boundary (invariant 5), and its generator does not accept our value types with readonly fields; a Jenny plugin reads an already compiled DLL, needs a manual run, and leaves stale files. Declare a struct with private fields or a fixed-size buffer partial, so the generator can add read/write code inside it.

<a id="идентификаторы-без-обёрток"></a>

## IDs without wrappers

User decision on 2026-09-28: IDs/ticks use uint and ushort. Names identify their space: targetNetworkId, claimedTick, projectileId. One function converts between spaces.

Wrappers would affect components, serializers, reconcile, and hashes. Accepted cost: names give no compiler protection; both previous mix-ups happened despite clear names. **Revisit after:** another ID/tick mix-up. Start with NetworkId and tick wrappers.

## Jenny

- Reflection providers read Library/ScriptAssemblies/_Project.Shared.dll. Order: compile components → Jenny-Gen.bat gen → compile consumers.
- Roslyn 4.3/.NET 6 conflicts with the .NET 10 SDK. **Revisit with:** a modern Jenny build or a separately installed .NET 6 SDK. Do not switch providers automatically.
- IgnoreNamespaces=true gives a short API; component class names must be unique project-wide. Switching back would require changing every call.
- Roslyn DLLs (~14 MB) are excluded from git but kept on disk. Jenny/ itself is in the repository.

Startup and compile cycle: [entitas-codegen.md](../pitfalls/entitas-codegen.md).

<a id="библиотеки"></a>

## Libraries

| Choice | Reason / alternative |
|---|---|
| Extenject 9.2.1 | User choice; Entitas learning material for Zenject matters more at startup than VContainer's advantage |
| SaintsField | No dependencies; Tri Inspector pulled in Localization incompatible with Addressables 4.x |
| FishNet serializer for network, MemoryPack for disk | Native transport format; speed/compactness for large disk data |
| Addressables | Async loading is needed from the start; network prefabs come from the FishNet collection |
| UniTask, TextMeshPro, PrimeTween, new Input System, URP | Agreed stack; no Task, async void, or old Input |
| Microsoft.CodeAnalysis.CSharp 4.3.0, only to build the codec generator | User approval on 2026-10-10. Exactly 4.3: Unity 6000.3 uses this Roslyn; a newer generator silently fails to run. The generator DLL is marked RoslynAnalyzer, all platforms are disabled, and it is excluded from builds |

Zenject OptionalExtras were not imported; FishNet Demos were removed. Local fixes after updates: [third-party.md](../pitfalls/third-party.md).

<a id="загрузка-контента"></a>

## Content loading

User decision on 2026-10-07: hide Addressables behind services. `IAssetsLoader` handles loading, label warmup, and reference tracking through leases. `AddressablesUpdateService` handles initialization, catalogs, dependency downloads, and cache. `ISceneLoader` loads scenes. ConfigLoader retains SO roots; factories and pools use the same loader. This gives handles and memory an explicit owner instead of independent package calls.

Bootstrap prepares content before Gameplay and synchronous DI composition. Waiting inside GameplayInstaller or starting networking before configs would make validation and prediction depend on loading speed. Bootstrap remains a plain scene without game assets. After additive loading, ContentStartup activates Gameplay and manually starts SceneContext and SceneKernel (`_autoRun = false`). Constructors then create objects in Gameplay; keeping Bootstrap lets Stop Play unload Gameplay without trying to unload Unity's last scene. Early FishNet headless startup is disabled. `SessionCoordinator` starts networking only after Gameplay initialized, once ECS and network subscriptions are ready. The first asset/scene access locks catalog updates and cache cleanup until process exit; the session uses a fixed config set. Local delivery is the default; CDN still needs setup. Network prefabs remain in FishNet's collection: their Addressables copy already broke spawn in builds.

<a id="графический-api-windows"></a>

## Windows graphics API

On 2026-10-09, after a trial and measurements, the user accepted Vulkan as the primary Windows API. Auto Graphics API is off; Windows x64 order is Vulkan, Direct3D11, Direct3D12. Vulkan runs first; Direct3D11 is a fallback if Vulkan cannot initialize. Direct3D12 remains for comparisons of the same build through `-force-d3d12`; Direct3D11 can be selected with `-force-d3d11`. Fallback does not detect visual errors or low FPS after Vulkan starts successfully. The Editor applies the choice after restart; Dedicated Server starts without a graphics device.

The decision keeps URP and project shaders. Builds, Editor-host on Vulkan, and Vulkan/Direct3D11 client connections were confirmed. The empty DBufferClear fix is in [unity-editor.md](../pitfalls/unity-editor.md#dbufferclear-не-поддерживается-на-vulkan). Image quality, perceived smoothness, and other target GPUs still need manual review.

Measurement on 2026-10-09: RTX 4070 SUPER, i5-13600KF, 3440×1440, PC/URP, Windows Development Mono. One test build with the same camera view; 3 runs per API in alternating order. Host with 1 player, world fully loaded, Editor closed, window focused, VSync off. FishNet's normal 500 FPS cap was removed only in the test process and remains in normal play. The table shows median mean FPS and median P99 game-frame interval over three runs, not display latency.

| API | FPS, still view | FPS, rotating view | View P99, ms |
|---|---:|---:|---:|
| Vulkan | 1027 | 1038 | 1.427 |
| Direct3D11 | 1011 | 1039 | 1.498 |
| Direct3D12 | 804 | 797 | 3.855 |

Vulkan gave +27.7% FPS in a still view and +30.3% while rotating versus Direct3D12. No meaningful mean-speed advantage over Direct3D11 was established: +1.6% and −0.06%. Vulkan rotating-view range: 970–1039 FPS; Direct3D11: 1037–1039 FPS. All 298996 measured frames had window focus and 0 generation/meshing jobs. This is a light scenario after world loading; large battles and movement while new chunks load are not measured yet. GPU timings had impossible outliers and were excluded. Rerun conditions: [unity-editor.md](../pitfalls/unity-editor.md#сравнение-графических-api). Test code was removed.

<a id="переводы-строк"></a>

## Line endings

`* text=auto` was deliberately not added. Specific Unity/LFS rules remain; core.autocrlf=true normalizes other types on Windows. At decision time, all 2844 checked text blobs were i/lf.

Cost: .md, .json, Jenny.properties, and .bat depend on machine settings. **Revisit for:** a second developer. Put text=auto first; specific rules below keep priority. Check git ls-files --eol.
