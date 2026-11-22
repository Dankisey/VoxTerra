<a id="план-реворка-кода-cubepg"></a>
<a id="план-реворка-кода-voxterra"></a>

# VoxTerra code rework plan

**Audit 2026-11-12:** a second full audit added proposed items R30–R67 in [Audit 2026-11-12: new findings](#аудит-2026-11-12). None is agreed; discuss each with the user before work. R01–R29 keep the statuses below.

**Status: R01, R02, and R04 implemented and accepted by the user on 2026-10-09; R05 implemented and accepted on 2026-10-09; R06 (option A) implemented and accepted on 2026-10-09; R23 implemented and accepted on 2026-10-09. R29 (replication codecs from a source generator) closed on 2026-10-10 at stage 2; stage 3 (schema fingerprint) deferred by the user to R03. R25 closed on 2026-10-10 (all four parts). R28 closed on 2026-10-10. R27 part 1 closed on 2026-10-11: naming contracts, comment cleanup (about 11 800 → 7 000 lines), numbers removed from comments, public renames; remaining work is under R27 below. R21 implemented and accepted on 2026-10-11. R13 implemented and accepted on 2026-10-11. R14 implemented and accepted on 2026-10-11. R15 implemented and accepted on 2026-10-11. R26 implemented and accepted on 2026-10-11. R12 accepted on 2026-10-15, R24 (agreed scope) accepted on 2026-10-16, R27 part 2 accepted on 2026-10-16 — R27 closed; R10 accepted on 2026-10-16. A separate Windows server was tested with two clients; host shared-state behavior and server content composition are deliberately retained. Discuss results and risks before editing the next item.** Audit on 2026-10-09, source commit eb23c70213bf9b4baab9db9243e1ac0a851830ec. Working tree was clean before the audit. The audit changed no code, assets, settings, or accepted decisions.

Static migration, approved on 2026-10-24: the user authorized the full project-owned audit in one pass, including simulation, Client, Editor, and Burst. Ordinary calculators, validators, factories, and helper chains use instance composition; Zenject supplies runtime collaborators, and scoped Editor/test roots compose their own instances. Remove all five module globals, the global replication catalog, static generator access, and shared mutable defaults. Preserve handler order, hash bytes, validation errors, assets, network behavior, and per-owner prediction/pose memory; no per-tick helper graphs. **Full stage accepted by the user on 2026-10-25, including the visual check; automatic checks passed on 2026-10-24.** Unity compiled every project assembly with no errors; EditMode 2724/2724 passed; production hash stayed `7053633448104944857`. Editor host: server and client started, one player and local player, content validated, tick advancing, no new errors through Stop Play. Windows client and dedicated server builds succeeded (BuildReport `Succeeded`, fresh managed DLLs; server EntryPoint excludes client composition). Dedicated server with a built client and an Editor client: the Editor saw two players, one local, content validated, tick advancing at about 30 Hz, no exceptions in either process log. Static declarations left: 97, each a constant holder, FishNet serializer/comparer, operator, Unity menu/load callback, NUnit source, or the generic fluent wrappers. Reports: `Logs/Codex/2026-10-24/static-*`.

Post-static audit follow-up, agreed on 2026-10-25 [auto]: `ActionInputRules` reads rule lists by index instead of `foreach` over `IReadOnlyList<>`; 256 calls of all five answers went from 1280 allocations to 0 (`Recorder("GC.Alloc")`). `FishNetPrefabAuthoring` requires `SetAssetPathHashes` and throws when FishNet does not add a prefab; `EntityReplicatorMenu` checks FishNet before writing. `CreatureRigValidator.TryValidateModel` requires each slot bone name exactly once in the model; all five species and `CharacterRig.fbx` pass. Tests share `PreviewObjectCreator` and `OpenScenesSnapshot` instead of eight reflection copies. `MobAttackers.ToArray()` stays: it runs only on hits or forgetting, and the component must not share the system buffer. Compilation passed; EditMode 2731/2731; combat hash `7053633448104944857`. Report: `Logs/Codex/2026-10-25/audit-follow-up-allocations.md`. `GC.GetAllocatedBytesForCurrentThread` is always 0 in the Editor, so the zero results of earlier eval measurements with it (`Logs/Codex/2026-10-15`: R12 benchmark, R24 action lookup and projectile modules) prove nothing; their scripts target removed APIs. `TriggerClock_AllocatesNoManagedMemoryOnItsWarmedHotPath` and `Area_RepeatedResolutionAllocatesNoManagedMemoryAfterWarmup` now use `AllocationCounter` and still pass with 0. Open items: [debts](debts.md#сделать-4).

First-stage baseline only (2026-10-24, lasting-effect validation/hash/handshake increment): compilation had no errors; EditMode 2724/2724 passed, including registry isolation and recorded hash tests. Production hash before/after: `7053633448104944857`. Editor-host had server/client started, one player and local player, content validated and tick advancing, with no new errors through Stop Play. Agent/HTML link checks and `git diff --check` passed. These first-stage results are kept as the baseline for the full-stage checks above.

<a id="главный-вывод"></a>

## Main finding

The highest change costs are in manual prediction schemas, multiple presentation data sources, large locomotion pipelines, and repeated player/mob behavior composition. Specific incompatibilities also exist: Editor commands access removed installer fields, and server DI registers client objects without their dependencies.

This audit gives no reason to rewrite the project or replace Entitas/FishNet. It calls for focused contract fixes and several staged splits. Moving folders or another style pass alone will not fix these issues.

<a id="охват-и-границы-доказательств"></a>

## Scope and evidence limits

The pass covers all user C#, its assemblies/tests, shaders, and shared generator-tool infrastructure. All C# files were inventoried and checked for namespace/path alignment and structural signals; suspicious areas and their consumers were read in detail. This is a broad static audit, not line-by-line expert review of all 1026 files.

| Area | C# excluding Generated | Physical lines |
|---|---:|---:|
| Shared | 534 | 46588 |
| Client | 238 | 28137 |
| Server | 27 | 2155 |
| EntryPoint | 7 | 753 |
| Editor | 32 | 3303 |
| Tests, including RuntimeSupport | 188 | 51197 |
| **Total** | **1026** | **132133** |

Also checked: 7 asmdefs, structure of 5 shaders + 1 hlsl, and repeated infrastructure in 7 Python generators under Tools/Vox and Tools/Blender. The 128 Generated files and third-party libraries are excluded from debt estimates; only third-party integration boundaries were reviewed.

ProjectVersion.txt confirms Unity 6000.3.22f1. Editor, Play Mode, compilation, tests, builds, and profiling were not run during this audit. Checks listed below are criteria for future tasks. File size is a reading signal, not proof of bad code. A static extra-allocation path does not prove the accepted M7 budget is exceeded.

Terms:

- **Fact:** directly visible duplication, incompatibility, or rule mismatch.
- **Risk:** a plausible consequence not reproduced in this audit.
- **Smell:** high maintenance cost, without claiming a functional bug.
- **P1:** fix/define the contract first; **P2:** significant maintenance work; **P3:** local improvement or conditional work.
- Scale **S/M/L:** small / medium / separate large stage. Relative size, not a time promise.

Paths in links below start at the project root; line numbers refer to the source commit.

<a id="очередь-обсуждения"></a>

## Discussion queue

| Stage | Work | Items | Scale |
|---|---|---|---|
| A | Fix stale Editor bindings and server composition | R01–R02 | S–M |
| B | Lock down defense scenarios and complete the agreed combat context | R04–R05 | M |
| C | Define session lifecycle, order, and health ownership | R03, R06 | L |
| D | One player-state schema, presentation reading, thin bridge, and network-view lifecycle | R07–R10 | L |
| E | Shared hit pose; clear AI, steering, and climbing calculations | R11–R15 | M–L |
| F | Split stepper/poses; shared humanoid runner | R17–R20 | L |
| G | View lifecycle, part membership, local replication/world/tool duplicates | R21–R23, R25–R26 | M |
| H | Content/search extensibility, folders, style, doc verification | R16, R24, R27–R28 | M–L |

These are dependencies, not a proposal to stop M8 until the whole table is done. A and a small B help immediately. Before specific M8 content, choose only E/F/H splits that are actually needed. R03 belongs in M9 “Session and menu”, when menu/reentry become normal scenarios. Codec generators, assembly restructuring, and pack optimization need a separate decision or measurement.

Choice on 2026-10-09: R02 remains a moderate composition/separate-startup task. Migration to a Minecraft-like setup is deferred. R03/R05/R07–R10 are not fully included in R02. M8 order stays unchanged.

Choice after R06 on 2026-10-09: option A — order by need, but take on all maintenance items. Queue: R23 (done) → R29 (done, stage 3 deferred to R03) → R25 (done) → R28 → R27 part 1 → R21 → R13, R14 (with CPU/GC measurements), R15, R26 → [pose system](milestones-done.md#система-поз-и-анимаций) (R17–R19 accepted), then R20, R22 → R11, R24 and R12/R16 decision before M8 → R27 part 2 (folders) last. Stage D (R07–R10) before M10 (loot); R03 in M9. Refinement on 2026-10-10 after splitting old “Meta and UI”: milestones renumbered; R27 split into naming contracts (right after R28) and folder moves (after semantic splits).

**Current rework step:** R12 implemented, automatically checked, and accepted on 2026-10-15 (“okay, commit”). Normal GoblinBowShot.WindupTicks **36** and content hash **7001264534949003181** restored; fresh normal Server/Player builds Succeeded, 0 errors (see R12). Goblin retreat/fleeing (user choice on 2026-10-16) accepted on 2026-10-16 (“accepted”): while drawing or caught within 2 m, back away facing the enemy at `BackOffSpeedShare` 0.5 and defend by shooting; at 2–6 m without drawing, flee facing away at `FleeSpeedShare` 1; sidestep uses `StepAsideSpeedShare` 0.6. GoblinBowShot.WindupTicks restored to **36** (hash **7001264534949003181**); full EditMode **2505/2505** (60.46 s); normal Server 181637338 bytes and Player 192542710 bytes builds Succeeded, 0 errors. R16 implemented and accepted on 2026-10-16 (“all okay, continue”); no test values. R27 part 2 (folders/movement components) implemented and accepted on 2026-10-16 (“checked — all okay, commit”); no test values (see R27). R10 implemented and accepted on 2026-10-16 (see R10). M8 closed on 2026-10-21; [results](milestones-done.md#m8-крупный-монстр). Next milestone: M9. Agreed R24 scope accepted on 2026-10-16 (“I accept R24”); full Weapons/player modes remains M10, search is separate R16.

Open topics: R03 with R29 stage 3 accepted on 2026-10-25 as [M9 step 2](plan-m9.md#шаг-2-результаты) (R07–R09 accepted on 2026-10-24). On 2026-10-24 the user scheduled R07–R09 as [M9 step 1](plan-m9.md#шаги) and R03 with R29 stage 3 as step 2. M1–M8 accepted; M9 in progress. R12, R16, R27, R10 implemented and accepted.

<a id="конкретные-задачи"></a>

## Specific tasks

<a id="r01-editor-команды-назначают-настройки-в-удалённые-поля"></a>

### R01. Editor commands assign settings to removed fields

**P1 · S · implemented; automatic checks passed on 2026-10-09.**

In the source commit, InstallerFieldAssigner.Assign searched GameplayInstaller for settings fields. Live Editor confirmed missing _cameraSettings/_combatCatalog on the installer and their presence in GameplayAssets. The same mismatch affected _mobSettings, _mobVisualCatalog, _pathSearchSettings.

**Implementation:** [GameplayAssetsAssigner.cs](../../Assets/_Project/Code/Editor/Content/GameplayAssetsAssigner.cs) checks all target fields/types before assigning root references. [CameraSettingsAssetMenu.cs](../../Assets/_Project/Code/Editor/Combat/CameraSettingsAssetMenu.cs), [CombatCatalogAssetMenu.cs](../../Assets/_Project/Code/Editor/Combat/CombatCatalogAssetMenu.cs), and [MobContentMenu.cs](../../Assets/_Project/Code/Editor/Mobs/MobContentMenu.cs) use the root instead of the scene. Separate config registration does not call Configure Addressables or save scenes.

**Behavior:** new commands are VoxTerra > Camera > Create or Link Settings and VoxTerra > Combat > Link Combat Catalog; old Install M5 commands removed. Linking a catalog does not reset balance/aim. Creating a missing catalog remains explicit Rebuild Combat Content. Mob generation checks external model, behavior, bow, and network-prefab dependencies first.

**Check:** Unity 6000.3.22f1 compiled without errors; [GameplayAssetsAssignmentTests.cs](../../Assets/_Project/Code/Tests/Infrastructure/GameplayAssetsAssignmentTests.cs) 3/3. Each command ran repeatedly, including with a temporary unsaved scene: it stayed dirty, Gameplay stayed clean, FishNet collection kept 2 unique prefabs. Removing GameplayAssets, CharacterAnimationSettings, and CombatCatalog in turn gave 3 expected rejections; source asset checksums matched after rejection. GUIDs/authored values preserved. Internal Mob.prefab reserialization, visual entry order, and newly written missing zero fields after successful runs were restored; final assets unchanged. Bootstrap loaded GameplayAssets and Gameplay; listen-server: server/client Started = true, 12 entities, 1 player, no Console errors. Generation retains old goblin mesh-name/FishNet deprecated-API warnings. No Player build for Editor commands.

<a id="r02-разделить-клиентскую-и-серверную-композицию"></a>

### R02. Separate client and server composition

**P1 · M · implemented, automatically checked, accepted on 2026-10-09.**

**User choice on 2026-10-09:** three clear composition blocks: shared, server, client. Keep one NetworkManager and standard FishNet host. Goal: build/start the server separately from the game, then test with normal clients.

**Original issue:** GameplayInstaller called BindInput/BindCamera under UNITY_SERVER but did not register CombatContentState/CombatantViews there. DesktopInputSource and FollowCamera required those missing dependencies. Client bindings moved into ClientGameplayInstaller, excluded under UNITY_SERVER; H/J input separated from network startup.

**Implementation:** [GameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/GameplayInstaller.cs) calls [SharedGameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/SharedGameplayInstaller.cs), [ServerGameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/ServerGameplayInstaller.cs), and [ClientGameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/ClientGameplayInstaller.cs). Plain Zenject C# installers; scene/serialized GameplayInstaller unchanged. `NetworkStartup.cs` selects automatic mode after all Initializables; `NetworkLauncher.cs` executes requests; `NetworkDebugKeys.cs` reads H/J through shared INetworkLauncher. Host client waits for server Started; Starting/Stopping block repeated startup.

**Three-block boundary:**

| Block | Responsibility |
|---|---|
| Shared | Components, shared server/replay calculations, settings, network contracts, base world generation; no Client/Server access |
| Server | Authoritative 30 Hz simulation, AI, spawn, combat history, results; no camera, desktop input, UI |
| Client | Input, server-data mirrors, local-player prediction, camera, presentation, UI |

EntryPoint composes the blocks and selects startup. Shared/Server/Client folders/assemblies already exist. First separate dependency composition, rather than moving all code. Keep one owner per game state. Settings remain ScriptableObjects; server/replay use the same shared step.

**Small-stage order:**

1. **Composition — accepted by the user.** Shared/server/client dependency modules extracted. Input/Camera/UI and client mesh sink are desktop-only; UNITY_SERVER gets NullChunkMeshSink. Preserve ECS composition, one world, and critical world/Jobs disposal order. Register GameplayBootstrap last.
2. **Startup — accepted by the user.** Separate mode selection, network startup, keyboard. Desktop keeps H/J and host/connect arguments. Dedicated Server starts only server after content/DI preparation and rejects client-mode arguments. Automatic checks below; actual UNITY_SERVER build is stage 3.
3. **Separate-server acceptance — accepted by the user.** Windows Dedicated Server runs without a game window; two normal Windows clients connect by address. Checked handshake, players/mob, movement, health/status delivery, despawn, exit. User confirmed manual review: “checked, everything works”.

Desktop may register both roles up front for host/client selection. Server simulation runs only with a started server. Separate modules do not create two ECS/ChunkStore copies inside host. Dedicated server and client naturally get separate mutable state in separate processes.

**Risks and limits:** config/prefab dependencies may secretly require Client. Creation/Dispose reordering changes event/Job order. Check actual build composition separately: disabling client bindings does not exclude Client assemblies/content. EntryPoint currently references Client; Client.asmdef has no UNITY_SERVER restriction. A clean server distribution needs asmdef, using/type references, scene, network-prefab, and Addressables checks. One successful start does not prove exclusion. Splitting Shared into new assemblies remains a separate architecture task.

A separate server application is in scope. Automatic background-server launch from the game, a new transport, independent server thread, removal of all host exceptions, and full reconnect lifecycle R03 are not.

**Acceptance [auto]:** compilation/relevant tests; actual Bootstrap host/client/dedicated startup; server tick 30 Hz; dedicated without active camera, desktop input, UI; two normal clients get server results. Normal/development builds retain their tools. Record assembly/content composition, process logs, observed entity state. **[visual]:** user checks controls, characters, effects on both clients.

**Stage 1 check, 2026-10-09 [auto]:** Unity 6000.3.22f1 compiled new classes without errors; two old FishNet deprecated-API warnings remained. An isolated Editor container installed shared + server composition with NullChunkMeshSink. GameplayBootstrap.Initialize built the full ECS graph, one WorldService/ChunkStore, one residency source; no camera/desktop-input/mirror bindings; native memory released. This checks the dependency graph, not a dedicated build. EntityReplicationTests 8/8, CombatTimeAxisTests 5/5. Live Bootstrap → Gameplay → standard launcher/host: server/client Started = true, 30 Hz, 12 entities, 1 player; one world, ChunkViewPool, two residency sources. Startup/Stop Play: 0 runtime errors/warnings (Console cursor 13→20). Editor left outside Play, scene clean. User accepted: “works, continue”; separate processes not checked yet.

**Stage 2 check, 2026-10-09 [auto]:** compilation without errors; NetworkLaunchArgumentsTests 11/11 (argument priority, default address, Dedicated Server client-mode rejection). Live container: NetworkStartup last at int.MaxValue. Desktop without arguments left networking off. First host request accepted; immediate repeated host/server/join requests rejected with server Starting, client Stopped. Then server/client Started = true, 30 Hz, 12 entities, 1 player; further requests also rejected. Separate Play server-only start: server Started = true, client Started = false, 30 Hz, 0 players. This is desktop composition in Editor, not a headless build. Both starts/Stop Play: 0 new runtime errors/warnings (Console cursor 37→54). Repeated host after final compilation had the same results, 0 errors/warnings (63→70). CLI had two timeouts between runs; after Editor became ready, tests 11/11 and server DI graph check passed. User accepted: “everything works”.

**Stage 3, 2026-10-09 [auto]:** installed Unity 6000.3.22f1 Windows Dedicated Server module. `PlayerBuild` got a Server menu with explicit subtarget/BuildReport checks; normal menu explicitly builds Player. Actual server exposed extra injection into scene FollowCamera: Zenject visits MonoBehaviours even without client bindings. Under UNITY_SERVER, disable its Inject; Awake disables camera, AudioListener, component. WindowsServer with `-batchmode -nographics`: server=true, client=false, 30 Hz, 0 active cameras/meshes; no camera/input/mirror bindings. Two WindowsPlayer/D3D12 clients received seed 12345 and combat-content confirmation; NetworkId 1/10 players visible to both. W input moved the player; server/owner matched; second client received position through network Transform. Normal DamageRequest/StatusApplyRequest produced HP 100→83 and Invisibility (ID 6, 1 stack, potency 1, expires tick 6065) in all three processes. Owner HP arrived through reconcile, observer HP through replication; both got status through replication. Client F2 spawned mob ID 11 on both. First exit removed ID 1 from server/observer; second exit left 0 connections/players. All three test processes ended.

**Stage 3 final check [auto]:** Server/Player menus returned Succeeded, 0 errors, 156/148 warnings (third-party packages/disabled Pipeline diagnostics; no `_Project` warnings). Removed temporary diagnostic settings/assets. Final server without diagnostics accepted two clients again. NetworkLaunchArgumentsTests 11/11, EntityReplicationTests 8/8, CombatTimeAxisTests 5/5. Fresh Editor-host/final Windows client: 30 Hz, 2 players, one host world. Startup/Stop Play: 0 new managed errors/warnings (cursor 2798→2819). Editor restored to Player, outside Play, Bootstrap clean; Gameplay matches source. An internal URP component auto-added during builds was removed through Editor after the user confirmed no scene edits.

**Stage 3 limits:** Development Mono tested, not IL2CPP/Release. Diagnostic run had Pipeline file-permission and stripped-IMGUI warnings, absent in final output. Final server native log retains two `Built-in Resource Error` messages before Gameplay; final client once reported `Ran out of Graphics Ring Buffer space`. This run did not establish native-message causes or zero memory leaks; no managed gameplay errors were logged. Client.dll and visual SO/resources remain in server content; running without presentation does not prove exclusion. Final paths/commands: [server documentation](../../Documentation/server.html#boot). Balance/asset durations unchanged.

**Manual acceptance, 2026-10-09:** user confirmed separate server/client connections. Starting host at the same time gave the expected rejection: `Builds/host.log` at 14:23:33 has Bind SocketException “only one usage of a socket address” and Server failed to start on port 7770. Host starts its own server. On one address/port use either dedicated + clients or host + clients. No code change needed.

<a id="r03-явный-жизненный-цикл-сессии"></a>

### R03. Explicit session lifecycle

**P1, M9 foundation · L · lifetime facts, reconnect risk.**

After first assignment, WorldSeed keeps the old seed/terrain. A different seed is only logged; changed terrain with the same seed is ignored. Receiver does not shut down the world on disconnect. CombatContentState resets on Dispose/error; mirror resets on disconnect. Launcher allows reconnect from idle.

**Evidence:** [WorldSeed.cs](../../Assets/_Project/Code/Shared/World/WorldSeed.cs):40–52; [WorldSeedReceiver.cs](../../Assets/_Project/Code/Client/Net/WorldSeedReceiver.cs):28–47; `CombatContentReceiver.cs`:30–47; [ClientEntityMirror.cs](../../Assets/_Project/Code/Client/Net/ClientEntityMirror.cs):98.

**Work:** connection/handshake/game/exit phase coordinator and gameplay-scope owner. Entry validation includes replication schema fingerprint (deferred R29 stage 3). Exit waits for jobs, releases world/mirrors/caches, and only then allows a new session. WorldSeed.Reset alone is insufficient.

**Acceptance:** reconnect to the same server, different seed, same seed with different terrain, disconnect during handshake, host start/stop/start; no leftover native allocations or prior-session state.

**From R10 discussion (2026-10-16):** an object FishNet removes itself (server stop, leaving Play) unregisters from `NetworkObjectRegistry` and destroys its entity: user choice, option B. Likely cause of host `MissingReferenceException` debt: registry retains a destroyed `Transform`.

<a id="r04-завершить-контекст-боевого-контента-владельца"></a>

### R04. Complete the owner's combat-content context

**P1 · S–M · implemented and accepted on 2026-10-09.**

The original PlayerSimulationStep API had five Execute overloads, gradually adding dodge/katana/bow/abilities; the main call took 11 parameters. The same bundle passed through PlayerCombatActions and PlayerActionStarter.

**Evidence:** [PlayerSimulationStep.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerSimulationStep.cs):16–78; [PlayerCombatActions.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerCombatActions.cs):65–113; [agreed pass log](code-style-rewrite.md).

**Implementation:** [PlayerCombatContent.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerCombatContent.cs) is a readonly struct with dodge/weapon/slot references, target filter, and input-buffer duration. State/input/body/world/movement settings stay separate. Context holds no gameplay state and does not locate services. Execute/AcceptInput/TryStartBufferedAction/Advance each have one explicit entry instead of partial overloads. BridgeCombatContent builds current slots before each step. ScriptableObject sources, combat order, and network snapshot preserved.

**[auto], 2026-10-09:** compilation without errors; 171/171 tests in 15 affected classes. Replay/input/combo/charge/aimed-target and movement scenarios preserved. Added a custom input window by ClaimedTick, continuous bow combat replay, and a new ability start after slot swap/cooldown. Implementation debt closed.

**Builds/startup [auto], 2026-10-09:** Windows x64 Development Player/Dedicated Server Succeeded, 0 errors; old build warnings 148/156 respectively. Editor-host with new normal client: two players, 30 Hz; observed katana phases, dash, Bow Draw → Release, ability start spending a charge. No new Console errors/warnings after start/stop. The old native Graphics Ring Buffer warning recurred; separate fix/Vulkan limits: [unity-editor.md](../pitfalls/unity-editor.md#graphics-ring-buffer-при-запуске-клиента).

**[visual], 2026-10-09:** user checked gameplay and confirmed “everything works”; R04 accepted.

<a id="r05-тестовые-сборки-различают-unit-и-integration"></a>

### R05. Test composition distinguishes unit and integration

**P1 as rework support · M · implemented and accepted on 2026-10-09.**

In the source commit, MovementTestWorld manually duplicated MovementFeature. MobTestScene/RangedMovementTests built their own system orders without climbing, swimming, line of fire, health, or arrow flight. MobBehaviourDeterminismTests did not vary creation order.

**Implementation:** shared [SimulationFeatureOrder.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/SimulationFeatureOrder.cs) defines tick order; GameplayBootstrap appends NetworkSyncFeature last. [SimulationTestHost.cs](../../Assets/_Project/Code/Tests/Infrastructure/SimulationTestHost.cs) builds a full tick, all except named features, or only named features in a test container, always in production order. It removes Editor DebugSystems GameObjects. MovementTestWorld lazily takes only capabilities/movement. MobTestScene/RangedMovementTests use the full tick without MobSpawnFeature and real CombatHistory. Other manual lists are one-feature unit tests; migrate only when editing.

**Changed expectations, agreed on 2026-10-09:** real damage kills a player after 9 wolf bites or ~350 ticks beside a bat, so queue/memory tests use SpawnDurablePlayer. HitOnce sends normal DamageRequest. A response bite provokes its attacker by duel rules. MobAimPoint appears on the second drawing tick because attack start follows CombatActionFeature. Goblin draw appearance is unchanged.

**[auto], 2026-10-09:** compilation without errors; full EditMode 1941/1941, including new BackwardsCreationOrder_MatchesBitForBit. Reversing creation order of 6 wolves with the same NetworkIds gives a bit-identical 100-tick snapshot of positions, decisions, actions, packs, player HP. After runs, active scene clean, no extra GameObjects.

<a id="r06-владелец-здоровья-и-порядок-однотиковых-запросов"></a>

### R06. Health owner and same-tick request order

**P1 · S–M · narrow option A implemented and accepted on 2026-10-09.**

In the source commit, ApplyDamageSystem iterated requests in entity creation order and capped damage at remaining HP. With two lethal hits in one tick, the first-created request got the kill/lifesteal. Normal emitters maintained order, but the processor depended on it.

**User choice on 2026-10-09:** option A — tests for current semantics, stable ordering key, documented stage ownership. Do not create one ResolveHealthSystem (option B). Reason: [combat decisions](../decisions/combat.md#владелец-здоровья).

**Implementation:** [ApplyDamageSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Health/Systems/ApplyDamageSystem.cs) sorts by EffectBatchId → TargetNetworkId → EffectId → DamageTypeId. One sequential counter assigns EffectBatchId to all sources, including drowning, preserving emission order. Lifesteal is order-independent: gains are positive and capped by one maximum. entitas-systems.md records “HealthFeature owns health as ordered stages”; combat.md records damage order.

**[auto], 2026-10-09:** [HealthResolutionTests.cs](../../Assets/_Project/Code/Tests/Combat/HealthResolutionTests.cs) runs real HealthFeature through SimulationTestHost. Before the fix, two lethal hits created in reverse order gave all remaining HP to the later batch (vampire 50 instead of 55): red test. After fix: 7/7. Covered: earlier batch gets the kill regardless of creation order; lifesteal only from actual HP removed; healing after a lethal hit does not revive; healing/normal damage combine; a source killed that tick gets no lifesteal; indirect sourceless damage kills. Full EditMode 1948/1948.

<a id="r07-одна-проверяемая-схема-predictionreconcile"></a>

### R07. One verifiable prediction/reconcile schema

**P2 · M–L · manual duplication is a fact; missing a new field is a risk.**

PlayerEntityStateCopier, PlayerReconcileSnapshot, and its serializer repeat state: fields, mapping, comparison, write/read. The serializer repeats CombatActionState/ClimbState/GlideState in separate lists. A round-trip test exists; broken serialization is not claimed.

**Evidence:** [PlayerEntityStateCopier.cs](../../Assets/_Project/Code/Shared/Net/Prediction/PlayerEntityStateCopier.cs):16, 62; [PlayerReconcileSnapshot.cs](../../Assets/_Project/Code/Shared/Net/Prediction/PlayerReconcileSnapshot.cs); [PlayerReconcileSnapshotSerializer.cs](../../Assets/_Project/Code/Shared/Net/Prediction/PlayerReconcileSnapshotSerializer.cs):11, 56, 101, 155–283.

**Work:** group state by role; keep snapshot an explicit FishNet adapter; verify mapping/compare/serialization coverage through one description or schema test. Generation is a separate option.

**Acceptance:** entity → state → snapshot → bytes → state → entity; distinctive values for every field, comparison checks for every field change; replay behavior preserved. User choice on 2026-10-24: wire order may follow the new groups (both sides run one build).

**Result, 2026-10-24, accepted by the user on 2026-10-24.** Option C chosen by the user: `PlayerSimulationState` grouped by feature (`MovementStats`, `PlayerCombatState`, `StaminaState`, `HealthState`, `AbilityCooldownState`; `PendingImpulse` moved into `MovementState`). The snapshot is `Tick` + state; its duplicate fields, constructor mapping, and `ToState` were removed. `PredictedStatusCount` was removed with user approval: `Write` never applied it, and only the debug overlay read it, now from `CombatDebugContext.StatusCount`. `PlayerPredictionSchemaTests` (two seeds, so every bool takes both values) checks the full path, local/received snapshot equality, and the comparer per field; dropping `IsDead` from the serializer turned all three red. Moving the impulse exposed the [movement copy pitfall](../pitfalls/fishnet.md#копия-movement-затирает-запись) in `PlayerSimulationStep`, fixed. Full EditMode 2708/2708 (2026-10-24). Manual host/client check is handed over with step 1.

<a id="r08-единый-источник-данных-отображения"></a>

### R08. One presentation data source

**P2 · M · confirmed rule/implementation mismatch.**

CharacterView reads shape/appearance through PlayerNetworkBridge, whose Body/Appearance return SyncVars. MobView reads ECS. Several places choose owner prediction versus observer data. The “views read components” rule and completed appearance-migration record do not match this path.

**Evidence:** [CharacterView.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterView.cs):103–214, 532–545; [PlayerNetworkBridge.cs](../../Assets/_Project/Code/Shared/Net/Bridges/PlayerNetworkBridge.cs):131, 149–155; [MobView.cs](../../Assets/_Project/Code/Client/Presentation/Mobs/MobView.cs):109–128, 263.

**Work:** narrow reader for consistent one-frame state; components are the main source. One adapter handles owner prediction/remote mirror and explicit data readiness. Early spawn before mirror readiness needs a wait/fallback policy. Do not blindly remove SyncVars: first find all consumers and verify bootstrap.

**Acceptance:** different shape/appearance/loadout arrival orders, host/client/remote, reconcile during a pose, appearance/ability changes; correct remote-action time axis.

**Result, 2026-10-24, accepted by the user on 2026-10-24.** User choices: full scope (B), appearance and look as `[Replicated]` components (A, A), hide until shape and appearance arrive (A); `_body` stays for R09. `PlayerPresentationReader` (entity source `NetworkPlayerEntity` by `EntityReplicator.NetworkId` or `LocalPlayerEntity` by the `LocalPlayer` flag, now also set on the host's own entity) replaced every presentation read of the bridge in `CharacterView`, `CharacterActionPresentation`, camera binder, crosshair, vitals, debug overlay, chunk borders. Redundant owner-state branches in death/stagger rules and `KatanaHitPredictor` were removed: the owner's predicted state is the same entity's components. The bridge lost 160 lines of presentation API, `_look`, `_appearance`, `WriteAppearance`. `ReplicationRecordedBytes` gained `Appearance` and `Look` rows. Tests: `PlayerPresentationReaderTests` (arrival orders, partial appearance, owner/observer start tick, look source, appearance/look change through replication) and `CharacterPresentationLifetimeTests.View_BuildsNoBodyPartsUntilShapeAndAppearanceArrive`. Full EditMode 2714/2714 (2026-10-24). For R09: on clients `CapsuleShape` has two writers with one value (replicator and `_body` SyncVar).

<a id="r09-playernetworkbridge-оставляет-транспорт-и-callbacks"></a>

### R09. PlayerNetworkBridge keeps transport and callbacks

**P2 · L · multiple-role smell.**

615 lines combine presentation API (75–325), linking/SyncVar (334–443), prediction/reconcile (450–549), predicted projectiles/mirror (553–612).

**Evidence:** [PlayerNetworkBridge.cs](../../Assets/_Project/Code/Shared/Net/Bridges/PlayerNetworkBridge.cs).

**Work after R04/R07/R08:** extract prediction execution adapter and linking state. Bridge keeps FishNet callbacks and required transport state. Do not scatter callbacks across independent MonoBehaviours. Also compare common player initialization in PlayerFactory/PredictedEntityCompleter: extract matching initial data, preserve distinct authoritative/predicted duties.

**Acceptance:** owner/server/replay/remote/host, movement/aim/reconcile, owner projectile exactly once, early linking. After network-component changes, check reserialized prefab/build.

**Result, 2026-10-24, accepted by the user on 2026-10-24.** User choices: remove all bridge SyncVars (A), one plain runner (A), one shared starting-state writer (A); `EntityReplicator._networkId` stays the only SyncVar. `StepUp`, `JumpSpeed`, `AbilityLoadout` became `[Replicated]`; the player entity now has `StepUp` like mobs; `MovementBodyReader` builds the body from components for the owner step and `ApplyGravitySystem`. `PlayerPredictionRunner` holds link data and runs step/restore/look/projectile prediction; the bridge (297 → 175 lines) keeps FishNet callbacks and wrappers. `PlayerStartingStateWriter` replaced `PredictedEntityCompleter` and the matching part of `PlayerFactory`; own-mirror completion waits for body, stats, and loadout and is retried every tick, which closed the “owner charges at linking” debt. Removed: `MovementBodySerializer`, body/loadout parts of `SyncedFieldWriter`, `CombatDebugAuthority` bridge write, unlinked `BridgeCombatContent`. Tests: `PlayerStartingStateTests` (every arrival order, kept mirror data, body mapping); `ReplicationRecordedBytes` gained three rows, existing bytes unchanged. Full EditMode 2722/2722 (2026-10-24). Player prefab reserialized without changes. Development builds Succeeded: Server 182405412 bytes, Player 193319936 bytes. Manual host/client check is handed over with step 1.

<a id="r10-общий-lifecycle-сетевого-представления"></a>

### R10. Shared network-view lifecycle

**P2 · M · confirmed duplication; partial-spawn risk.**

PlayerFactory/MobFactory repeat Instantiate → bridge/replicator lookup → registry → Spawn and reverse Despawn/Unregister/Destroy. No common rollback on exceptions between steps.

**Evidence:** [PlayerFactory.cs](../../Assets/_Project/Code/Server/Features/Players/PlayerFactory.cs):75–109; [MobFactory.cs](../../Assets/_Project/Code/Server/Features/Mobs/MobFactory.cs):57–87.

**Work:** small network-view service owning registration/release; domain factories still create different ECS data. No common CombatantFactory with flags for every type.

**Acceptance:** spawn/despawn/disconnect and scene stop for both types; prefab errors leave no entity/Transform in registry. Rare MissingReferenceException is already in debts; it is not a newly reproduced bug here.

**Agreed on 2026-10-16 (option 2: R10 before M8).** `NetworkObjectSpawner` in `Server/Net`: one `Spawn(entity, prefab, owner, prepareBridge)` call and `Despawn(entity)`. Only it writes `NetworkObjectRegistry`; others read. Factories build ECS data and supply bridge preparation (player: `LinkEntity`, loadout, body, appearance; mob: nothing). Mid-spawn failure removes instance/registration/entity and rethrows (a broken shared prefab is a setup error, not content error). Objects FishNet removes itself (server stop, Play exit) belong to R03. `_Project.Tests` gains an `_Project.Server` reference for direct rollback tests. Check [auto]: compile, full EditMode, rollback test (preparation throws before `ServerManager.Spawn` → no instance/registry entry/entity), only the service calls `Register`/`Unregister`, both builds. [visual]: host + client entry/exit, F1/F2/corpse removal, host stop.

**Implemented and accepted on 2026-10-16 (“commit”).** `Server/Net/NetworkObjectSpawner.cs`: instance → required bridge/`EntityReplicator` (otherwise `InvalidOperationException` naming prefab) → bridge preparation → `TrackServerEntity` → `Register` → `ServerManager.Spawn`. On exception: `Unregister`, `Despawn` if spawned or destroy instance, `entity.Destroy()`, rethrow. `PlayerFactory` supplies `PrepareBridge` (link/loadout/body/appearance); `MobFactory` supplies empty preparation; binding in `ServerGameplayInstaller`. [auto]: compile without errors; `NetworkObjectSpawnerTests` 2/2 (preparation throws; prefab lacks bridge), both failed without rollback in mutation checks. Full EditMode **2498/2498**; only spawner calls `Register`/`Unregister`; Server 181797387 bytes and Player 192703199 bytes Succeeded, 0 errors (`Logs/Codex/2026-10-16/r10-*`). Registry-write rollback is not covered: without a running server, FishNet spawn fails before `Register`.

<a id="r11-общая-сборка-позы-попадания-и-строгое-правило-времени"></a>

### R11. Shared hit-pose assembly and strict time rule

**P2 · M · implemented, automatically checked, accepted on 2026-10-13 (“okay, continue”).**

**Choice:** shared reader/geometry conversion. The user separately chose one strict time rule over different fallbacks. Current server tick reads current body; another tick requires history, valid window, target record. Missing record/history, future/old tick → target unconfirmed, with no present-time substitution. Zones explicitly use the present. Extra rejections under latency are an agreed cost.

**Implementation:** `CombatPoseReader`, `CombatPoseTime`, `CombatPoseGeometry` in Shared/Combat. Strikes, projectiles, volume/aimed abilities, history recording, and katana cosmetics use the shared path. Each consumer owns its zone buffer. Catch-up receives current server tick; null-history no longer enables current bodies. Katana keeps view position and mirror shape/heading; arrow anchor normalizes zero rotation separately from geometry. Side, visibility, action acceptance, projectile emission, effect rules remain with mechanics. Including the source does not require other targets' history.

**[auto], 2026-10-13:** compilation without errors; full EditMode **2189/2189, 42.02 s**, including 17 `CombatPosePolicyTests` and 21 `KatanaHitPredictionTests`. Also 4/4 `CatchUp_UsesOnlyRecordedBodiesInsideTheRewindWindow`, 0.50 s: missing history/record never substitutes current targets; actual flight checks 15/16 boundary. First run: two new lying-player cases lacked mirror heading in test setup; network Transform delivers it separately from shape, so setup was fixed. Production behavior was not changed for tests.

Windows Dedicated Server Succeeded, 181592441 bytes; Player Succeeded, 192496817 bytes. Both Shared.dll files contain `CombatPoseReader`, `CombatPoseTime`, `CombatPoseGeometry`; old FishNet/CombatantGizmos/Pipeline warnings remain. Live Editor-host + fresh no-graphics client: 2 players, 7 mobs; 9/9 current shapes match components, 9/9 records from two ticks ago read, 9/9 queries 16 ticks old rejected. After client disconnect: 1 player, 7 mobs. After Stop Play: scene clean, Player subtarget, no new Console errors/warnings seq 1490–1501.

**User acceptance, 2026-10-13:** “okay, continue”. Specific manual-scenario results were not listed. Strict time checked automatically; balance/settings unchanged.

<a id="r12-разрез-рулёжки-моба"></a>

### R12. Split mob steering

**P2 before movement expansion · L · implemented, automatically checked, accepted on 2026-10-15 (“okay, commit”).**

`GroundMobPathFollower`/`FlyingMobPathFollower` split ground/air following. Shared `MobPathRequests` owns request/stuck policy, `MobPathProgress` point index/corners/jump, `MobFlightGeometry` vertical/goal height, `MobSteeringSpeed` speed; `MobPathMath` holds old tolerances/Flat. `MobSteeringCalculator` combines readonly `MobSteeringInput` snapshots and `MobSteeringResult` values into one result. Decision: [navigation](../decisions/mobs-and-ai.md#навигация).

Only `SteerMobsAlongPathsSystem` writes Direction/MobArrived/MobSteering/Flight.TargetHeight and path/jump requests. Three-argument constructor/system order unchanged; route state stays in components. Combined routes/mode switching not implemented. At the first such feature, separate movement capabilities from active mode. Search/R16 are separate. Implementation balance preserved; temporary acceptance tuning already restored.

**R12 [auto], 2026-10-15:** clean compilation. BEFORE full EditMode **2486/2486, 78.91 s**. **8 scenarios, 2760 post-tick rows** with raw float bits match byte-for-byte across BEFORE/BEFORE2/AFTER, SHA-256 **f596bcd42f5867d1be67bd9a19aaf152bdb5b6cae711245519035a5e57f29240**; `Logs/Codex/2026-10-15/r12-capture-*.json`. Boundary **12/12, 0.46 s**, `r12-tests-boundary.json`; final full EditMode on normal balance **2498/2498, 79.53 s**, failed/skipped/inconclusive **0/0/0**, `r12-tests-full.json`. Corners, ledges, jump/takeoff, vertical movement, partial flight, unreachable path end, replan/stuck, backward retreat preserved. Independent review had no findings.

**Microbenchmark [auto]:** only `Steer.Execute`, one wolf with a fixed path and no movement; **7 × 4096** calls after **256** warmup, **0 GC before/after**. Median per 4096 calls **39.5395 → 43.5725 ms** (about **9.65 → 10.64 μs/call**); AFTER range **39.36–53.31 ms**. `Logs/Codex/2026-10-15/r12-benchmark-BEFORE.json`/`r12-benchmark-AFTER.json`. This microbenchmark claims neither a speedup nor whole-tick cost.

**Manual-test balance/restoration:** only GoblinBowShot.WindupTicks temporarily rose **36 → 120 ticks (1.2 → 4 s)**, test hash **13482388427890894089**. Normal BowShot **6/30/6** unchanged. Original saved in `Logs/Codex/2026-10-15/r12-manual-balance-original.json`; restore prepared in `r12-restore-manual.cs`. After acceptance, windup restored **120 → 36**. File SHA-256 exactly matched original: **CAE7895C109E07B0F0A569C2AFD8EF5FF2752A403ADB5F6563873DCE2663D03F**; normal content hash **7001264534949003181**. **Normal builds [auto]:** Server Succeeded, **181628533 bytes, 111.43 s, 0 errors, 159 warnings**; Player Succeeded, **192533905 bytes, 80.74 s, 0 errors, 151 warnings**. `Logs/Codex/2026-10-15/r12-build-server.json`/`r12-build-player.json`. All **268** Settings matched pretest manifest, `r12-restored-settings-check.json`. Builds exe files now use normal balance.

**Builds with test windup 120 [auto]:** Server Succeeded, **181628534 bytes, 100.5554937 s, 0 errors, 159 warnings**; Player Succeeded, **192533906 bytes, 87.9899547 s, 0 errors, 151 warnings**. `Logs/Codex/2026-10-15/r12-build-server.json`/`r12-build-player.json`. Changed R12 files have no warnings; _Project has only three old CombatantGizmos CS0414 warnings, others packages/Pipeline. Fresh exe/dll SHA values saved in `r12-build-hashes.csv`; Diagnostic_DoNotShip moved to Logs, absent from Builds.

**Network check [auto]:** Editor-host/fresh headless client connected: **2 players, 10 → 18 mobs of species 1/2/3** as camps loaded naturally, tick **815 → 1133**. Nine shared IDs moved. Content hash **13482388427890894089**, GoblinWindup=**120**. `Logs/Codex/2026-10-15/r12-runtime-summary.json`. Console **6 info / 0 errors / 0 warnings**; after Stop **7 info / 0 errors / 0 warnings**. Headless does not confirm visuals. After Stop: Editor Play/Compiling/CompilationFailed=false, Bootstrap clean, Player subtarget, same test hash; `r12-editor-final.json`.

**User acceptance, 2026-10-15:** user replied “okay, commit”; R12 accepted. No specific visual scenarios were listed, so no extra results are attributed. Next task was not yet agreed; R24 does not close automatically.

<a id="r13-выбор-памяти-цели-отдельно-от-применения-решения"></a>

### R13. Separate target-memory choice from decision application

**P2 · M · mixed-role smell.**

DecideMobBehaviourSystem (423 lines) chooses vision/attacker/pack/smell, filters attackers, handles provocation, builds MobSituation, and applies goals/state. MobTargetMemory/MobChaseRange/MobProvocation already solve some shared concerns.

**Evidence:** [DecideMobBehaviourSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/MobBehaviour/Systems/DecideMobBehaviourSystem.cs):88–408.

**Work:** MobTargetSelector with explicit memory source and a MobSituation reader. System keeps target/state/goals ownership. Personal provocation until full healing and normal pack-memory expiry remain distinct rules.

**Acceptance:** same-tick priority/ties, attacker priority, stale alert after healing, give-up/ignore, chase distance, hostility, pack memory.

**Result, 2026-10-11, accepted by the user.** User chose selector/snapshot reader. `MobTargetSelector` only reads and returns `MobTargetChoice` (keep / forget / remember, whether to clear ignore); `Choose` shows priority. `MobSituationReader` builds `MobSituation`. `DecideMobBehaviourSystem` (148 lines instead of 408) remains sole writer of `MobTarget`, `MobIgnoredTarget`, state, intents. Removed gameplay-unreachable fallback `TryRememberLastAttacker` (only tests wrote `MobAttackedBy` without `MobAttackers`). Three tests now put hits in `MobAttackers`, as `NoticeMobAttackersSystem` does. Comparison order preserved. [auto] EditMode 1971/1971. `MobDecisionCostProbe` (`[Explicit]`, 40 wolves, 12 in combat, 300 ticks, Editor): `DecideMobBehaviour` 0.0141–0.0152 ms before, 0.0145–0.0157 ms after, within noise. Heap growth 0–8 KB/run, no GC. Most expensive AI system: `AssignMobPacks`, 0.37–0.39 ms (R14 input).

<a id="r14-стая-производный-снимок-участников"></a>

### R14. Pack: derived member snapshot

**P2 for complexity, P3 for optimization · M–L · repeated scans are a fact; no proven budget breach.**

AssignMobPacksSystem does pairs/cross-group pairs, IndexOf/keeper searches. RegisterPackTargetsSystem repeatedly filters the full list. AssignPackAttackPermissionsSystem recounts turns/members.

**Evidence:** [AssignMobPacksSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/AssignMobPacksSystem.cs):58, 114–204; [RegisterPackTargetsSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/RegisterPackTargetsSystem.cs):57–124; [AssignPackAttackPermissionsSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/AssignPackAttackPermissionsSystem.cs):164–308.

**Work:** local derived PackMembershipSnapshot from current ECS, members by PackId/NetworkId, calculated limits/occupied slots. Preserve membership/alert/queue owners. Spatial partitioning only after measurement; snapshot must not become service-held gameplay memory.

**Acceptance:** same-tick split/merge, neutral intermediary, inherited cursor/memory, short unfinished attack; compare M7 CPU/GC in the same scenario.

**Result, 2026-10-11, accepted by the user.** Option A, two steps. Step 1, `AssignMobPacksSystem`: per-group member lists; merge checks iterate pairs only from the two groups. Member index/old-ID keeper need no `IndexOf` or rescans. Check distance before `PackCompatibility` (species comparison over graph states dominated distant-pair cost). Step 2: `Pack/PackMembers` lists pack members by `NetworkId`, built by each system from its own group. `RegisterPackTargetsSystem`/`AssignPackAttackPermissionsSystem` no longer filter the global list. `Assign` counts occupied slots once, then increments on grant. Component owners unchanged; no cross-tick storage. `MobDecisionCostProbe` (same 40/12/300): `AssignMobPacks` 0.36–0.39 → 0.18 (group lists) → 0.079–0.090 ms (distance first); `RegisterPackTargets` 0.013 → 0.011–0.012 ms; `AssignPackAttackPermissions` 0.023 → 0.017 ms; mean probe tick 0.93–0.98 → 0.64–0.65 ms; heap growth 0–8 KB, no GC. Final-combat digest (positions, packs, states, targets, permissions) `3311BDCE` matched before R13, after R13, after R14. [auto] EditMode 1971/1971.

<a id="r15-лазание-без-мутаций-внутри-boolean-цепочки"></a>

### R15. Climbing without mutations inside boolean chains

**P2 · M · confirmed readability cost.**

PlayerClimbing.TryClimb mixes input, stamina, corner geometry, climb mutation. Four Try calls with ref climb choose a transition through short-circuit order. Mob mantle is similar but has a different grab policy.

**Evidence:** [PlayerClimbing.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerClimbing.cs):191–363, especially 336–342; [ApplyMobClimbSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/Systems/ApplyMobClimbSystem.cs):123–193.

**Work:** explicit ordered selector → ClimbTransitionChoice → apply transition. Share geometry/movement where semantics match; keep player stamina/input separate. Preserve exact attempt order first.

**Acceptance:** ClimbCorners/PlayerClimbing/MobClimb/PlayerSwimming and [locomotion log](locomotion-debug-log.md) regressions.

**Result, 2026-10-11, accepted by the user.** Option A and contract-based renames. Every `ClimbCorners.Try*`/`LedgeMantle.TryStart` changes `ClimbState` only on success, so `&&`/`||` chains became explicit `TryStartWallTransition` (convex corner → overhang up → slip → overhang down), preserving behavior. `TryClimb` split into `ClimbWall` (push-off, stamina, top, ground, step), `StepAlongWall` → `WallStep`, `HeldOnWall`, `StartedTransition`. `PlayerClimbing.TryMove`/`PlayerGliding.TryMove` also changed state on `false`; now `Advance(…, out bool hasMovedBody)` always returns state. Mob unchanged: it already uses shared `WallFinder`/`LedgeMantle`/`ClimbTransition`; route-based grabbing/vertical-only movement is a different policy. Comparison: temporary old-code copy and 23 random runs of 600 ticks across seven layouts (both corner types, one-block overhang, deep overhang, ledge 2 and wall 3 blocks, stepped wall) matched the new code every tick over full `PlayerSimulationState`. Covered climbing, Shifting, PassingOverhang, Slipping, Mantling from jump/near top. Copy/comparison removed. [auto] EditMode 1971/1971.

<a id="r16-три-режима-навигации-и-общее-a-ядро"></a>

### R16. Three navigation modes and a shared A* core

**P2 for extension · L · smell, not a demand to rewrite search.**

PathSearchJob (675 lines) handles ground/legacy-flight/surface-flight, local/surface fallback, and different budgets in one struct. unusedGround exists for a common signature.

**Evidence:** [PathSearchJob.cs](../../Assets/_Project/Code/Shared/Navigation/PathSearchJob.cs):62–383, 420–503; especially 165–167.

**Work when a new mode is needed:** thin Burst entry point, separate unmanaged Ground/SurfaceFlight/LocalFlight preparation/result writers, shared open/nodes/relaxation core. No managed Strategy/virtual dispatch in Burst.

**Acceptance:** same path/failure/visited results, search limits, Burst/safety checks, repeated M7 measurements. Keep heuristic, offer order, arithmetic.

**Agreed on 2026-10-16: before M8, after “goblin slows while drawing”.**
- Split (option A): one mode-agnostic A* core (queue, nodes, cheaper rewrites) and generic unmanaged mode-rule structs: start/goal, direct path without A*, neighbors, remaining-cost estimate, budget, early stop (leader trail), result writing. Thin job selects mode once; no virtual calls/managed strategies in Burst. Modes: ground, surface flight, local flight.
- Remove fixed-height flight (`WithFlight`, `FlightPath`, `FlightPathTests`). Flyer without species is invalid content: `Debug.LogError`, no search.
- Bat flight (option A): sloped straight segments instead of “up → horizontal → down”, height changes in motion. After A*, discard extra points while the body box can move straight. Far flight stays straight above “support + HoverHeight”, bending where terrain rises. Steering does not stop horizontal motion to change height.
- Bat vertical values: `_verticalSpeed` 3 → 4.5 m/s (slightly below horizontal 5), `_verticalAcceleration` 12 → 18 m/s². User choice on 2026-10-16: acceleration “slightly below horizontal” (8) would slow short climbs.
- Acceptance “roughly similar”: cells, visited-node counts, ties, budget scheme may change. Required: wolf jumps/ledges, goblin climbing, swimming without diving, pack leader trail, graph corridor/nearest NoRoute point, partial path with `NodeLimit` on exhaustion, bat wall avoidance/local enemy volume. Strictly preserve 2026-10-07 feedback cases: bat does not descend before a ledge or creep upward while waiting. Speed no more than 20 % worse than M7 measurements; 0 GC/search. [visual]: wolves/goblins/bats on test course.

**Implemented and accepted on 2026-10-16 (“all okay, continue”).** `PathSearchJob` selects mode and calls `GroundPathSearch`/`SurfaceFlightSearch`/`LocalFlightSearch`, `IPathSearchRules` structs over shared `PathSearchCore`. `FlightPath`, `WithFlight`, `FlightPathTests`, old ground-flight-point test removed; flyer without species logs an error and clears request. `FlightPathWriter` writes sloped straights (far point, then bisection; separate budget; no lower than skipped column points; only the first step from start may lack clearance), otherwise a polyline. Beyond the agreed scope to preserve old behavior: surface path to a live enemy ends at enemy height if above support (otherwise bat dove under an airborne enemy); steering samples segment height 1 m ahead and immediately limits horizontal motion on steep segments. Movement with displacement up to 0.35 m counts as vertical (otherwise descending bats circled). Bat.asset: 4.5 m/s and 18 m/s².

[auto]: navigation 78/78, AI 512/512, movement 219/219; full EditMode **2496/2496** (59.65 s), `Logs/Codex/2026-10-16/r16-tests-full.json`. Changed tests: `KnownEnemyChangesDirection_HighBatResumesFlight` uses a durable player (faster-arriving bat bit it to death); `SeveralBatsAboveOneEnemy_DescendWithoutSpinning` counts back-and-forth turns and final turn ≤90°, not all turning toward its point; horizontal step in `BatFlightNavigationTests.RunSafe` excludes vertical. New tests: open-air direct flight, hover height over hill-column midpoints, direct local flight, descent in motion, flyer without species. `PathSearchCostProbe` medians, ms before → after: ground 36 m 0.446 → 0.298, no path 1000 — 1.518 → 0.914, 8 parallel — 2.298 → 1.602, pack 8 — 0.809 → 0.815; flight 36 m 0.046 → 0.094, high start 0.048 → 0.097, hill/wall 0.221 → 0.160, local detour 0.060 → 0.051. Heap 0 bytes. Builds: Server 181767814 bytes, Player 192673186 bytes Succeeded, 0 errors.

<a id="r17-footplacement-роли-вместо-параллельных-массивов"></a>

### R17. FootPlacement: roles instead of parallel arrays

**Implemented and accepted on 2026-10-13 (Э9а–Э9б); [pose-system result](milestones-done.md#система-поз-и-анимаций).**

Multi-pair memory moved into [FootPlacementMemory](../../Assets/_Project/Code/Client/Presentation/Characters/Locomotion/FootPlacementMemory.cs). [FootPlacement](../../Assets/_Project/Code/Client/Presentation/Characters/Locomotion/FootPlacement.cs) prepares the frame/selects a scenario through a shared animation interface. GaitStepScheduler, FootStepPlanner, LedgeFootPlacement, FootPlacementConstraints handle queue, prediction, ledges, limits without algorithm copies. Independent foot/girdle states and pass order preserved; gait/settings unchanged.

<a id="r18-общая-инфраструктура-снимка-костей-и-разрез-climbpose"></a>

### R18. Shared bone-snapshot infrastructure and ClimbPose split

**Implemented and accepted on 2026-10-13 (Э2, Э8); [pose-system result](milestones-done.md#система-поз-и-анимаций).**

Shared PoseComposer builds frames from rest through IPoseLayer. OverlayPoseLayer supplies a common lower-layer draft. Separate additive removal/owner capture-restore deleted. CharacterClimbPose split into clocks/order, ClimbHoldMemory, ClimbLimbPlacement, MantlePosePlacer, OverhangPosePlacer. Transitions play shared tracks; support search/limits remain code. Current contracts: [character-presentation.md](../rules/character-presentation.md).

<a id="r19-общий-кадровый-исполнитель-гуманоида"></a>

### R19. Shared humanoid frame runner

**Implemented and accepted on 2026-10-12 (Э3а–Э3в); [pose-system result](milestones-done.md#система-поз-и-анимаций).** Player/goblin use one `HumanoidPoseDriver` and frame composer. Only frame input (`CharacterView.ReadPoseInput`, `MobHumanoidPose`) and armature scale differ. `MobBowPose` and old layer `Apply`/`RestorePose` removed.

<a id="r20-узкий-characterview-и-владельцы-его-ресурсов"></a>

### R20. Narrow CharacterView and resource owners

**Implemented, automatically checked, accepted on 2026-10-13.** User chose appearance/equipment/action-presentation separation with preserved behavior.

CharacterAppearanceBinding owns scale/body parts; CharacterActionPresentation reads action/aim and paints flashes; CharacterEquipment holds weapons/glider for shared player/goblin HumanoidPose. CharacterView keeps identity/ICombatantView and movement input; HumanoidPose keeps layer memory. Grips/string are read through Equipment; no second equipment path.

Appearance change affects only parts: pose, same-ID weapons, open wing survive. Final Destroy permanently closes the view and releases equipment, then parts; repeated calls/already destroyed Unity roots are allowed. Shared mesh/material are not destroyed. Registry Removed stays before external-effect/view cleanup. SyncVar-to-ECS reading migration is separate R08.

**[auto], 2026-10-13:** compile without errors; CharacterPresentationLifetimeTests 4/4, humanoid baselines 16/16, full EditMode **2155/2155, 41.27 s**. Live CharacterView.Update probe changed appearance during a reaction: same pose/weapons/open wing, new-part flash=1. After repeated Destroy with live Rig, all 34 stored removable-object references became Unity-null, including hidden Nock root; shared mesh/material/model alive. Host: 1 player, 7 mobs, active StaggerStars. After Stop Play: no stars/probe, scene clean, no new Console errors/warnings over startup/shutdown seq 317–318. Probe temporary; permanent tests protect repeated input/cleanup after scene destruction. Windows Player (Development/Mono) built with current Addressables: BuildReport succeeded, 192483785 bytes; Client.dll/globalgamemanagers updated. Existing CombatantGizmos/FishNet/missing RuntimePipelineConfig warnings remained; new R20 code gave none.

**[visual], 2026-10-13:** user confirmed “all okay”; R20 accepted. Covered player/goblin katana/bow, glider, death/respawn, exit with effects. Without an in-game appearance editor, an automatic probe checks appearance changes. Balance settings unchanged.

<a id="r21-общее-наблюдение-spawn-и-удаление-косметики"></a>

### R21. Shared spawn tracking and cosmetic removal

**P2 · M · proven duplicate; late initialization is a risk.**

CharacterViewRegistry/MobViewRegistry/ClientEntityMirror repeat OnSpawnedAdd/Remove/Clear subscriptions. View registries do not visit already spawned objects in Initialize; SpawnedBridgeTracker already does. Health bars/Stagger stars repeat collection of present views/removal of missing ones.

**Evidence:** [CharacterViewRegistry.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterViewRegistry.cs):73–155; [MobViewRegistry.cs](../../Assets/_Project/Code/Client/Presentation/Mobs/MobViewRegistry.cs):69–127; SpawnedBridgeTracker.cs:35–43 (removed, replaced by [SpawnedObjectTracker.cs](../../Assets/_Project/Code/Client/Net/SpawnedObjectTracker.cs)).

**Work:** reuse a composed tracker; CombatantViews supplies Added/Removed/NetworkId lookup; small effect-lifetime tracking. Keep different assemblers separate. ObjectId is valid for spawn infrastructure; simulation requires NetworkId.

**Acceptance:** Initialize after spawn, repeated Dispose, clear/despawn/reconnect, active stars/health/outline; release instances before shared mesh/material.

**Result, 2026-10-11, accepted by the user.** Choice: shared tracker/`Removed` event. `Client/Net/SpawnedObjectTracker<T>` subscribes to spawn, visits already spawned objects on `Start`, stores ObjectId → object, destroys on despawn/disconnect, reports `Cleared`. Used by `CharacterViewRegistry`, `MobViewRegistry`, `ClientEntityMirror`, `ProjectilePresentationService`; `SpawnedBridgeTracker`/`ClientEntityRegistry` removed. Registries emit `Removed` before view destruction; `CombatantViews` forwards it for fighters. Bars, stars, death memory, `ActionVisualPresentationService` tracks use it; per-frame `_present/_gone` comparison removed. NetworkId lookup stays linear: ID arrives after spawn, object count is units/tens. Tests supply views through `internal Add` (`Client/AssemblyAccess.cs`) instead of reflection. `SpawnedObjectTrackerTests` cover despawn/disconnect. [auto] compilation, EditMode 1971/1971. Late `Start` scan not tested: needs live `ClientManager.Objects`. User checked build host + client: bodies, bars, stars, outline, death cubes on despawn/disconnect/reconnect; neither process log had errors/exceptions.

<a id="r22-явный-состав-частей-вместо-повторного-обхода-иерархии"></a>

### R22. Explicit part membership instead of repeated hierarchy scans

**User chose full implementation on 2026-10-13 to address future effects to body parts, and explicitly required event-based membership updates. Implemented, automatically checked, accepted on 2026-10-13 (“great, continue”).**

One CombatantRenderParts per player/mob view; each Renderer has RenderPartKind/CreatureBone. Body/Attachment expose BodyRenderers for head, zones, flashes. Weapon includes string/hidden arrow; Glider includes all prefab Renderers; Model includes built-in armature geometry; Outline includes shells. Assemblers report add/remove/attachment changes through Changed. Visibility phases do not change membership; position still follows bones. No new visual types.

Painter updates cache on events and writes properties only when membership/appearance changes. Hider immediately handles new dead-body parts. State service uses CombatantViews/Removed. Death uses registered surfaces, keeping visibility/material filters. Per-frame hierarchy scans removed. Model/glider prefab read once at creation; owners unregister before Destroy; creature assembly rolls back entries on exceptions.

**Baseline [auto], 2026-10-13:** isolated Editor probe, 40 wolf bodies (400 parts), 12 outlined (120 extra shells), 60 warmup iterations, five runs of 300 repetitions. Paint 0.1253–0.1300 ms; separate GetComponentsInChildren 0.0405–0.0454 ms for 520 renderers. Occupied Mono-heap growth/GC 0, which does not prove no small allocations. Static pose; simulation, rendering/GPU, actual combat frame unmeasured. Preview Scene did not dirty the open scene.

**[auto], 2026-10-13:** compile without errors; full EditMode **2167/2167, 65.37 s** (10 RenderPartsLifecycleTests, real bow/inactive glider-child registration, existing zones/pose baselines). A test interrupts registration and verifies unfinished creature assembly removes entries. Live CharacterView.Update probe: appearance swap under ghost+outline/hidden body; katana → bow (3 parts + 2 string segments); glider replacement with an inactive extra renderer. New parts got state; repeated unchanged input kept revision; Show restored visibility. After cleanup, Parts empty, all 51 stored removable-object references Unity-null, shared material/model preserved. 7 real mobs have no unregistered Renderers; death/respawn hides/restores all members. Exit with 11 active shells and StaggerStars: no probe/stars, scene clean, no new Console errors/warnings over seq 406–414.

**Repeated microprobe:** same 40/12 composition, 400 parts + 120 shells, five runs of 300 repeats after warmup. Paint with unchanged appearance/membership **0.0008–0.0014 ms**, Mono-heap growth/GC 0. Separate old-hierarchy-search control cost 0.0757–0.1053 ms (baseline 0.0405–0.0454), so no exact speedup ratio is claimed. This is Editor handler cost for static state, not FPS/combat/GPU measurement. Changed state still needs effects applied. Main chosen benefit: one membership source for future visuals.

**Windows build, 2026-10-13:** BuildReport Succeeded, 192492293 bytes, `Builds/VoxTerra.exe`; new `_Project.Client.dll` written at 18:50:08. No errors; old CombatantGizmos/FishNet/missing RuntimePipelineConfig warnings remain.

**[visual] requires user review:** player/mob outline/invisibility, katana/bow/string, glider, death/respawn, exit with active effects. Balance unchanged.

<a id="r23-репликатор-skip-без-построения-компонента"></a>

### R23. Replicator: skip without constructing a component

**P2 · S · implemented and accepted on 2026-10-09.**

In the source commit, ReplicatedChangeApplier created a pooled component for skipped local-player data, parsed fields through reflection, then discarded it. The skip check used foreach through an interface.

**Implementation:** catalog allows only fixed-size types, so encoded component length is constant. ReplicatedValueCodec stores value length; ReplicatedComponentCodec stores EncodedLength/Skip. ReplicationReader.Skip detects truncation with the same error. Skip advances bytes without creating a component; skip list is IReadOnlyList indexed by number. Packet format unchanged.

**[auto], 2026-10-09:** GC.Alloc counter: a packet with two skipped local-player components caused 21 allocations (full mirror application of the same packet: 17); after fix, at most one (reader itself). New EntityReplicationTests cover skipping before an applied component/status buffer, truncation within a skipped value, EncodedLength matching written bytes for every replicated component: 12/12. Full EditMode 1952/1952. Full application still uses reflection/boxing; separate candidate “Replication through runtime reflection” below.

<a id="r24-расширяемость-контента-и-источник-баланса"></a>

### R24. Content extensibility and balance source

**P2 · M–L · extension structure; user choice 2026-10-14: atomic effect modules. Agreed scope implemented and accepted on 2026-10-16 (“R24 accepted”); this accepts every stage below marked for acceptance. Full Weapons/player modes goes to M10 (Held weapon debt); navigation is R16.**

Atomic effect support is grouped in a module: catalog data/reference validation, stable content-check bytes, ECS request emission. Explicit registry, no runtime assembly scanning. Mechanic systems still apply/validate requests. A test checks coverage of concrete `CombatEffectData`. Existing data types/fields keep their names.

**Agreed stage:** replace immediate-effect switches in CombatContentHash/CombatEffectsValidator/CombatEffectEmitter with one registry, preserving hash bytes, request fields, effect → targets order, filters, and special ChargedShot. Add a separate max-HP percentage heal effect and a branch in existing ApplyHealSystem; do not change current balance. Check mixed healing, Potency, Max changes before application, dead targets, NaN/Infinity, and request cleanup. Catalog and real SerializeReference assets remain readable.

**Visible-action lookup, option 1: implemented, automatically checked, accepted 2026-10-16; agreed 2026-10-15 (“1 now, leave 2 for M10”).** `VisibleActionDefinitionFinder` gets `WeaponDefinition` from weaponId, prepares `CombatActionState` with only ActionId/ComboIndex, and calls existing `PlayerPlayingAction.Of` with melee/bow casts and current `AbilitySlots`. Removes repeated lookup without new modules/registries. Decision: [assemblies and ECS](../decisions/architecture.md#сборки-и-ecs).

Shared resolver, `ButtonOf`, Starter/Advancer, fixed Bridge weapons 1/2, input/combo/charge/dodge, DefinitionId/VisibleCombatAction, and network/replay stay unchanged. Assets/balance unchanged. User deferred the full mode/equipment contract to M10. Questions remain in the existing [Held weapon debt](debts.md#бой-и-прогрессия), not decided by this implementation.

**Lookup [auto], 2026-10-15:** only production file `VisibleActionDefinitionFinder.cs` changed; Shared resolver retained. Before/after byte-identical for **3528** results: 3 catalogs (working, synthetic with nonstarter weapon IDs/holes/null shot, null), 4 loadouts, 7 kinds, 6 indices, 7 weapon IDs. SHA-256 **988DB408A2EE1E7EB5AE666B14AA2D0991E8FE6A0DFCCAF68FCAED77EBD255D9**; `Logs/Codex/2026-10-15/r24-action-lookup-before.json`, `r24-action-lookup-after.json`, `r24-action-lookup-comparison.json`, `r24-action-lookup-capture-before-report.json`, `r24-action-lookup-capture-after-report.json`. New 16 tests before/after: **16/16, 0.52 s each**, `r24-action-lookup-tests-before*.json`/`r24-action-lookup-tests-after*.json`: exact SO refs, selected 41/73 instead of decoy 1/2, null/wrong family/indices/loadout swap.

Warm lookup: **1536** calls after **64** warmup cycles, **0 GC bytes**, checksum **129920**, `Logs/Codex/2026-10-15/r24-action-lookup-allocations.json`. Measures allocations, not speed; extra `WeaponById` also runs for Ability/unknown. Audit: **14** protected source files and **268** Settings unchanged, `r24-action-lookup-hash-audit.json`; independent review found no issues. Full EditMode: **2486/2486, 78.96 s**, failed/skipped/inconclusive **0/0/0**, `Logs/Codex/2026-10-15/r24-action-lookup-tests-full.json` and detail. Editor: clean Bootstrap, Play/Compiling/CompilationFailed = false, combat hash **7001264534949003181**, `r24-action-lookup-editor-final.json`. Before clearing, Console had 14 expected negative-test errors with Tests-only stacks, warnings=0. Final Console: **0 errors / 0 warnings**, `r24-action-lookup-console-before-clear.json`, `r24-action-lookup-console-final.json`. Pure lookup needs no separate manual visual check: 3528 exact comparisons, 16 reference tests, and full suite with pose goldens passed. No build/session run or promise. Step and full agreed R24 scope accepted 2026-10-16. No other agreed implementation remains in current scope. Full Weapons/player modes deferred to M10 by user; Navigation is separate R16.

**Four directions, option 1: implemented, automatically checked, accepted 2026-10-15 (“move on”).** Existing `FixedDirectionOf(uint networkId)` in `Shared/AI/EnemySideFinder.cs` made public. `RangedAttackActivityData.PointAtPreferredDistance` in `Shared/AI/Activities/RangedAttackActivityData.cs` calls it; private `FallbackDirection` removed. Table `NetworkId % 4 → +X/+Z/−X/−Z` and arithmetic order unchanged. Thresholds `distanceSquared > 0` and `> 0.0001` remain with their consumers; no new classes/registries. Decision: [assemblies and ECS](../decisions/architecture.md#сборки-и-ecs).

**Four directions [auto], 2026-10-15:** actual `EnemySideFinder.DirectionOf`/`RangedAttack.Act` before/after byte-identical for **2688 inputs**: 12 IDs (0–7, uint.MaxValue−3..Max), 14 distances (including 0, float.Epsilon, 0.005, 0.009999, 0.01, 0.010001, normal values), two heights, four horizontal axes, visible=false/true. SHA-256 **6CFC84CEC8BEADC3E7C9B69C08A1C4C685AA4CBBB52CFE35D7EC7D6EC126063F**; `Logs/Codex/2026-10-15/r24-directions-before.json`, `r24-directions-after.json`, `r24-directions-comparison.json`, `r24-directions-capture-after-report.json`. Different thresholds retained: ID 5, x=0.005 yields DirectionOf=+X, but RangedGoal=(0,0,10) through +Z fallback. Settings **268/268** unchanged, `r24-directions-settings-audit.json`; compilation finished with CompilationFailed=false.

Full EditMode: **2470/2470, 77.85 s**, failed/skipped/inconclusive **0/0/0**, `Logs/Codex/2026-10-15/r24-directions-tests-full.json` and detail. Editor: Play/Compiling/CompilationFailed = false, clean Bootstrap, combat hash **7001264534949003181**, `r24-directions-editor-final.json`; Settings **268/268** unchanged. Before clearing, Console had 14 expected negative-test errors (all Tests stacks) and 2 existing FishNet CS0618; afterward **0 errors / 0 warnings**, `r24-directions-console-before-clear.json`, `r24-directions-console-final.json`. No new permanent table tests. User accepted 2026-10-15 with “move on”; **2470/2470, 77.85 s** is the earlier run, not a new check. No separate visual/manual test needed; no builds/session run or promise. Last small duplicate in current R24 list. Next agreed scope is narrow visible-action lookup; full Weapons/player modes deferred to M10 planning. Navigation remains R16; full R24 remains open.

**Unknown action visual, option 1: implemented, automatically checked, accepted 2026-10-15 (“okay, next”).** `ActionVisualPlayer.Show` keeps existing Prefab/VoxelBurst switch: null returns silently; default logs `Debug.LogError` with unknown type name and skips it. No registry/handlers/new effects; data, network, simulation, assets, balance unchanged. Decision: [combat cosmetics](../decisions/presentation.md#косметика-боя).

**Action visual [auto], 2026-10-15:** compilation finished with CompilationFailed=false. RED on old Show: **3 passed / 1 expected failed, 0.44 s**, `Logs/Codex/2026-10-15/r24-visual-tests-red*.json`; GREEN **4/4, 0.33 s**, `r24-visual-tests-targeted*.json`. `ActionVisualPlayerTests` checks silent null, exact `Unsupported action visual: {typeName}` message, and Show calls after unknown. Two coverage cases call real Show for concrete `ActionVisualData` from runtime Client assembly only; payload created through FormatterServices with empty references. This checks dispatch support, not rendering/content or all-field validation. Both known branches and all other Show-consumer methods are byte-identical.

Full EditMode: **2470/2470, 79.92 s**, failed/skipped/inconclusive **0/0/0**, `Logs/Codex/2026-10-15/r24-visual-tests-full.json` and detail. Audit: **268 Settings files** and **5** protected related files unchanged; only ActionVisualPlayer changed in production, `r24-visual-hash-audit.json`. Editor: clean Bootstrap, Play/Compiling/CompilationFailed = false, combat hash **7001264534949003181**, `r24-visual-editor-final.json`. Final Console: **0 errors / 0 warnings**, `r24-visual-console-final.json`. Saved `r24-visual-console-before-clear.json` contains the already fixed initial CS0246 test using and expected negative-test logs, not a current compile failure. User accepted 2026-10-15 with “okay, next”; **2470/2470** is the earlier run, not a rerun for status update. No new effects or separate visual/manual scenario. No build/session run or promise for this step; R24 remains open.

**Editor preview, option 1: implemented, automatically checked, accepted 2026-10-15 (“okay, next”).** Scope: `Editor/Poses` and tests, no runtime/network/assets/balance. Shared `IPosePreviewStand : IDisposable` provides Root, Pose, PreviewFrame, Tick, `RunFrame(startTick)`; `PlayerPosePreviewStand`/`GoblinPosePreviewStand` adapt unchanged `HumanoidPoseStand`/`GoblinPoseStand`. Decision: [pose track](../decisions/presentation.md#дорожка-позы).

1. Before edits, capture transforms/metadata of every available play and focused bow/climb/pose test results. Preserve Prepare, rebuilding, settle ticks/startTick, body assembly, cleanup, root ownership.
2. Add abstract `PoseTrackPlay.CreatePreviewStand(IWorld)`; Player/Goblin bases create their adapters. Metadata: `PreviewFocusHeight` 1/0.7; `IsBow` defaults false, true only in `PlayerBowPlay`/`GoblinShotPlay`. Attack `PlayerMotionPlay` stays false.
3. Replace `_player`/`_goblin` in `PoseTrackPreviewRunner` with one `_stand`/shared frame call; camera/IsBow read metadata without a separate type list. Keep narrow `PlayerTrackPlay` check in `Window.DrawWeaponToolbar`, motion enum branches, and `PoseClimbCourse` pattern check.
4. Compare all plays against baseline transforms/metadata; run new runner tests, bow/climb/pose, full EditMode. Confirm lifecycle/root ownership and no runtime/asset changes. Editor-only needs no build; results below.

**Preview [auto], 2026-10-15:** old baseline/after snapshot byte-identical: **17 tracks, 54 plays, 270 sampled frames**, SHA-256 **C2CB738563C1C3DC17645D45C59983A874DA4848FB1E12CAA4264303FD576DD0**. Compared transform positions/rotations/scales/active, focus/IsBow/ShownFrames, climb clocks, forward/back/restart sequence. `Logs/Codex/2026-10-15/r24-preview-capture-before-report.json`, `r24-preview-capture-after-report.json`, `r24-preview-contract-before.json`, `r24-preview-contract-after.json`, `r24-preview-contract-comparison.json`. New runner tests **6/6, 0.49 s**, `r24-preview-tests-targeted*.json`; independent review found no issues. Runner uses one stand without Player/Goblin/Bow type checks; original `HumanoidPoseStand`/`GoblinPoseStand` unchanged. Full EditMode **2466/2466, 78.69 s**, failed/skipped/inconclusive **0/0/0**, `Logs/Codex/2026-10-15/r24-preview-tests-full.json` and detail. Settings audit **268/268** unchanged; original `HumanoidPoseStand`/`GoblinPoseStand` SHA unchanged. Only 6 existing Editor/Poses files, 3 new interface/adapters, 1 test file changed, `r24-preview-hash-audit.json`. Real window opened on BowDraw: BodyCreated=true, **36 transforms**, AdvancedFrames=**21**, IsBow=true, focus=(0,1,0); Editor Play/Compiling/CompilationFailed/SceneDirty = false, `r24-preview-editor-final.json`. Saved/cleared Console: **0 errors / 0 warnings**, `r24-preview-console-final.json`. These are observed window data; user acceptance below. No balance change/build needed.

**Preview acceptance [visual], 2026-10-15:** after receiving the scenario, user replied “okay, next”; stage accepted. No additional separate scenarios claimed by that general confirmation. Full R24 remains open; next approach not yet agreed.

**Projectile prediction, option 1: implemented, automatically checked, accepted 2026-10-15 (“all good, next”).** Implementation agreed 2026-10-15 (“yes”). SpawnProjectile/ChargedShot support lives in existing `CombatEffectModules`, without a second registry. Decision: [projectile prediction contract](../decisions/combat.md#контракт-предсказания-снарядов).

1. Capture focused-test baseline, launch results, working hash, SHA-256 of 160 combat asset/meta. Preserve effect/message order, ordinal, prediction keys, repeated builder calls.
2. Add two separate optional module responses: `TryGetProjectile` returns `ProjectileDefinition`; `TryPredictLaunch` receives readonly `ProjectilePredictionContext` and returns `ProjectileLaunch`. Context in `Shared/Gameplay/Features/Projectile/`; no ECS changes/module state. `PredictedProjectileBuilder` receives registry by constructor; `PlayerNetworkBridge` passes Default, tests an isolated registry.
3. `ActionProjectiles.IsProjectileLaunch` uses the same `TryGetProjectile`. Valid projectile consumes ordinal even when AimedTarget prevents a predicted message; null projectile consumes none. Builder keeps iteration, ordinals, keys, messages, deduplication. `ChargedShots` formulas/helper/server systems unchanged; SerializeReference data, assets, balance, network contract unchanged.
4. Check compilation, baseline/after focused tests, another registered type's contract, no message with ordinal preserved, null/unknown, keys/order/deduplication, full EditMode. Measure warm hot path separately; confirm hash **7001264534949003181** and 160 SHA-256. After normal-balance tests, save SO values, apply temporary manual-test values, build fresh Windows Server/Player with matching test assets, then return Editor to Player.

**Projectile prediction [auto], 2026-10-15:** baseline **11/11, 0.39 s**. Contract RED on old builder: **17 cases, 16 passed, 1 expected failed** (another registered type returned 0 messages instead of 1), `Logs/Codex/2026-10-15/r24-projectile-builder-red.json`. GREEN **17/17, 0.55 s**, `Logs/Codex/2026-10-15/r24-projectile-builder-after.json`; full EditMode **2444/2444, 51.19 s**, failed/skipped/inconclusive **0/0/0**, `Logs/Codex/2026-10-15/r24-projectile-tests-full.json`. Normal catalog valid, hash **7001264534949003181**. Before test values, all **160** combat asset/meta and **14** protected source SHA-256 unchanged. Independent authoring_review found no issues.

**Projectile module allocations [auto]:** registry lookup and four ordinary/charged `TryGetProjectile`/`TryPredictLaunch` responses in empty world after **64** warmup calls/**256** cycles: **0 managed allocation bytes**, checksum **1280**, `Logs/Codex/2026-10-15/r24-projectile-module-allocations.json`. Measures modules/lookup, not whole-builder allocations.

**Projectile prediction acceptance preparation [auto]:** after normal-balance full tests, test `BowShot`, normal → test: Min **6 → 60 ticks** (0.2 → 2 s), Max **30 → 120** (1 → 4 s), Cancel.Min **6 → 60**; MovementMultiplier **0.5** unchanged. Test catalog valid, hash **5077020324632373791**. Originals: `Logs/Codex/2026-10-15/r24-projectile-BowShot-original.asset`, `Logs/Codex/2026-10-15/r24-projectile-test-balance-original.json`; application `Logs/Codex/2026-10-15/r24-projectile-test-balance-applied.json`. Prepared `Logs/Codex/2026-10-15/r24-projectile-restore-balance.cs`, not yet run. Editor/both fresh builds use matching test assets; restoring **6/30/6** waits for manual acceptance.

**Projectile prediction builds [auto], 2026-10-15:** Server Succeeded, **181621541 bytes, 100.7761069 s, 0 errors, 159 warnings**; Player Succeeded, **192526397 bytes, 95.2513797 s, 0 errors, 151 warnings**. `Logs/Codex/2026-10-15/r24-projectile-build-server.json`, `Logs/Codex/2026-10-15/r24-projectile-build-player.json`; new warning contents versus corresponding input builds **0/0**. Both Shared.dll fresh, **799744 bytes** each. **14** protected SHA-256 unchanged; only planned BowShot differs among 160 combat asset/meta. Cleanup returns Editor to Player, Play/Compiling/CompilationFailed/SceneDirty = false; test hash **5077020324632373791**. Build Console saved in `Logs/Codex/2026-10-15/r24-projectile-console-builds.json`; after clearing, observed **0 errors / 0 warnings / 0 logs**, Compiling/CompilationFailed = false, `Logs/Codex/2026-10-15/r24-projectile-final-console.json`. Addressables/ProjectSettings unchanged. Agent ran no joint session/runtime smoke; manual checking below remains open.

**Reason for extra fix, 2026-10-15:** initial exe-client manual check found an embedded arrow and flying cosmetic near a wall. Repeat log confirmed predicted/spawn/rest matched one key, disproving action-counter/reconcile hypothesis for that repeat; no two visuals of one key confirmed. Evidence: `Logs/Codex/2026-10-15/wall-ghost-client-reproduction.log`, `wall-ghost-host-reproduction.json`. Controlled probe confirmed cosmetic crossed a voxel before server Rest: server impact z=1, render z=2.50000024 after two ticks; `wall-ghost-controlled-probe.json`, `wall-ghost-controlled-probe.cs`. This justifies agreed wall stop below; final acceptance followed fix.

**Wall cosmetic stop, option 1: implemented, automatically checked, accepted 2026-10-15 (“all good, next”); agreed 2026-10-15 (“yes”).** All flying client projectiles use existing `TryMoveFreely`: in each substep, first clip segment against a known voxel wall, then search bodies only before it. A body before wall may stop earlier; a body behind wall is not selected. On stop, reset hand-launch offset with movement. Create no local damage/embedded state. Wait at wall without another timer; existing lifetime remains. Server Spawn clears waiting and may resume flight; Rest applies as before; Cancel removes. Decision: [combat cosmetics](../decisions/presentation.md#косметика-боя).

**Order/criteria [auto]:** remove temporary ArrowDiag from three files only after guarded baseline/manifest restore and before final tests/build. First RED `ProjectileWallStopTests`, then focused checks and required full EditMode on normal BowShot **6/30/6**, hash **7001264534949003181**: wall/body before/behind, offset, Spawn/Rest/Cancel, lifetime, existing body wait. Confirm server/prediction keys/content hash/assets unchanged except temporary BowShot; test hash **5077020324632373791**. After normal suite passes, reapply **60/120/60** and build fresh trace-free client. Server Shared returns to accepted original; server exe unchanged by client fix. Results below.

**Wall stop [auto], 2026-10-15:** ArrowDiag removed through guarded baseline (**3/3** original SHA, **0** diagnostic markers). RED **5 passed / 7 expected failed of 12, 0.36 s**, `Logs/Codex/2026-10-15/wall-stop-tests-red*.json`. Final focused suite including unknown chunks/world bounds **16/16, 0.38 s**, `wall-stop-tests-final-16*.json`. First full run at temporary values had three `HumanoidPoseReferenceTests` failures from BowShot duration; goldens unchanged. Normal **6/30/6** rerun **2460/2460, 78.06 s**, `wall-stop-tests-full-normal*.json`; hash **7001264534949003181**. **14** protected files/**160** normal combat asset/meta matched original, `wall-stop-normal-hash-audit.json`. Independent review found no blockers.

**Cancel probe [auto]:** synthetic Play with real handler confirmed registry removed=true and GameObject destroyed=true within **1 Editor update**, `Logs/Codex/2026-10-15/wall-stop-cancel-probe-result.json`. Not a multiplayer smoke.

**Wall stop preparation/build [auto]:** after normal full suite, reapplied temporary **60/120/60**, hash **5077020324632373791**, `Logs/Codex/2026-10-15/wall-stop-test-balance-applied.json`. New ArrowDiag-free client `Builds/VoxTerra.exe`: Succeeded, **192528098 bytes, 53.3522906 s, 0 errors, 8 existing warnings**; **0** new warning contents, `wall-stop-build-player.json`, `wall-stop-warning-comparison.json`. **14** protected/**160** test asset/meta SHA-256 matched, `wall-stop-final-hash-audit.json`. Burst debug moved to `Logs/Codex/2026-10-15/wall-stop-BurstDebugInformation`. Editor: clean Bootstrap, Play/Compiling/CompilationFailed = false, subtarget Player, Console **0 errors / 0 warnings**, same test hash, `wall-stop-editor-final.json`.

Client `ProjectileVoxelWorld` defines known walls. Within world height, `IsSolid` requires resident chunk/solid voxel. Below y=0 and from WORLD_HEIGHT upward, preserve underlying Stone-floor/Air-top without residency requirement. Unknown chunks do not become walls from Stone fallback. Service creates wrapper once; Shared unchanged. Visual uses `PlaceTip` for mesh nose; `Apply`/Rest clear waiting. Damage/server Rest remain authoritative.

**Projectile prediction/wall stop acceptance [visual], 2026-10-15:** after the scenario, user replied “all good, next”; both stages accepted. No additional separate scenarios claimed by this general confirmation.

**Post-acceptance restore [auto]:** BowShot **6/30/6**, hash **7001264534949003181** restored, `Logs/Codex/2026-10-15/wall-stop-accepted-restored-balance.json`. All **160/160** normal combat asset/meta SHA-256 matched originals, `wall-stop-accepted-assets-audit.json`. Exes still contain old test **60/120/60**; normal builds were not rebuilt after acceptance. A fresh build is mandatory before next gameplay check. Full R24 remains open; other candidates not yet agreed.

**Check archive:** 117 report/diagnostic files moved from Builds to `Logs/Codex/2026-10-15/` without deletion, manifest `moved-from-builds.json`. Old AddressablesValidation/Benchmark/Previews/R02 in `Logs/Codex/Archive/`, manifest `Logs/Codex/2026-10-15/archived-build-directories.json`. Extra old logs/Burst debug moved to Logs per `Logs/Codex/2026-10-15/archived-extra-build-files.json`. Builds stays for game deliveries.

**Input rules, option 1: implemented, automatically checked, accepted 2026-10-15 (“okay, next”).** Five validation/hash/input-response modules; existing `ActionCharge` formulas, state changes through `CombatActionStateMachine`. Full EditMode passed; module lookup/responses measured. Manual Editor-host check used temporary bow values. Decision: [input rule modules](../decisions/combat.md#модули-правил-ввода).

1. Before integration, save old `ActionInputRules`, `ActionInputRulesValidator`, input hash results for StartActionPress, ChargeHold, ContinueComboHold, GoToPhaseRelease, CancelBelowChargeRelease. Cover first charge/first phase, cancellation before transition regardless of release-rule order, null/unknown, error order; capture baseline/hash and 160 combat asset/meta SHA-256.
2. In `Shared/Combat/InputRules/`, add metadata base `ActionInputRuleModule`, separate typed `ActionPressRuleModule<T>`, `ActionHoldRuleModule<T>`, `ActionReleaseRuleModule<T>`, and five stateless modules. Three existing Data bases/SerializeReference types/fields unchanged. `ActionInputRuleModules` has three explicit sets; five types share stable hash tags 1–5, no runtime scanning.
3. Move `ActionInputRules`, validator, hash to registry. Modules answer input questions without changing ECS or adding Execute to data. `ChargeOf` returns existing `ChargeHoldRuleData`; consumer API, `ActionCharge` math, `CombatActionStateMachine` transitions unchanged.
4. Preserve Cancel priority over GoToPhase regardless of order, first Charge/GoToPhase, old null/unknown/errors. State/network/ECS order/data/working assets/balance unchanged; no other candidates included.

**Input criteria [auto]:** compilation, focused before/after and full EditMode at normal balance; all five types/three sets covered, stable tags/payload, working hash **7001264534949003181**, all 160 combat asset/meta unchanged before test values. Measure module lookup/responses separately from `ActionInputRules` traversal. After normal suite, build Server/Player with matching temporary SO values for manual review, return Editor to Player. Results below.

**Input [auto] at normal balance, 2026-10-15:** old `ActionInputRulesTests` before integration **15/15, 0.33 s**; new focused suite **34/34, 0.64 s**. Full EditMode **2427/2427, 76.75 s**, failed/skipped/inconclusive **0/0/0**, `Logs/Codex/2026-10-15/r24-input-tests-full.json`. Fresh Shared.dll with new types compiles without errors; actual catalog passes authoring validation, hash **7001264534949003181**. Before temporary test values, all **160** combat asset/meta/**6** protected source SHA-256 unchanged; independent review found no issues.

**Input allocations [auto]:** lookup/responses of five modules after **64** warmup calls/**256** cycles: **0 managed allocation bytes**, checksum **1600**, `Logs/Codex/2026-10-15/r24-input-module-allocations.json`. Measures lookup/module answers, not old `ActionInputRules` traversal; no zero-allocation claim for whole facade.

**Input builds [auto], 2026-10-15:** Server Succeeded, **181620201 bytes, 114.8525048 s, 0 errors, 159 warnings**; Player Succeeded, **192525057 bytes, 111.5427211 s, 0 errors, 151 warnings**. `Logs/Codex/2026-10-15/r24-input-build-server.json`, `Logs/Codex/2026-10-15/r24-input-build-player.json`; new warning contents against corresponding trigger builds **0/0**. During builds, Editor/both deliveries used test `BowShot` **60/120/60**, hash **5077020324632373791**. Editor returned to Player, Play/Compiling/CompilationFailed/SceneDirty = false. Only planned BowShot differed among 160 combat asset/meta; six protected source SHA-256 unchanged. Current exes retain test values; no normal builds after balance restoration.

**Input acceptance [visual], 2026-10-15:** user confirmed agreed Editor-host scenario: held katana combo ends after release; bow cancels early release, fires at sufficient/full charge without auto-release, moves at half speed during draw then restores speed. Separate client not tested by this scenario. Temporary `BowShot`, normal → test: Min **6 → 60 ticks**, Max **30 → 120**, Cancel.Min **6 → 60**, MovementMultiplier **0.5**. Originals/application in `Logs/Codex/2026-10-15/r24-input-BowShot-original.asset`, `Logs/Codex/2026-10-15/r24-input-test-balance-original.json`, `Logs/Codex/2026-10-15/r24-input-test-balance-applied.json`.

**Input post-acceptance restore [auto]:** ran `Logs/Codex/2026-10-15/r24-input-restore-balance.cs`; confirmed Min **6**, Max **30**, Cancel.Min **6**, hash **7001264534949003181**, `Logs/Codex/2026-10-15/r24-input-restored-balance.json`. All **160/160** combat asset/meta SHA-256 matched originals. Editor outside Play/compilation, CompilationFailed = false, subtarget Player. Exes still test **60/120/60**; normal builds not rebuilt after restore. Fresh build needed before next manual test. Full R24 remains open.

**Previous pattern-matching audit stage: rule and one focused fix, option 1. Implemented, automatically checked, accepted 2026-10-15.** Group repeated support for an open family in handlers. Keep data passive; mechanics execute in ECS systems/components/typed requests. Local type checks/enum switches are allowed; existing capability contract takes priority over a new species list. Reasons/boundaries: [decision](../decisions/architecture.md#сборки-и-ecs).

**Agreed/implemented scope:** `KatanaHitPredictor.TryGetCutAt` gets each current instruction's volume through `CombatTargetingModules`/`TryGetStrikeVolume`, replacing direct `as StrikeVolumeCombatTargetingData`. Preserve instruction order, tick choice/`ActionTriggerClock`, client cosmetic geometry/filters/deduplication, server `StrikeVolumeJudge`. Network/data/assets/balance unchanged. Do not replace per-instruction checks with first-volume lookup for the whole action.

Registry is constructor-injected into `KatanaHitPredictor`. `CombatFeedbackPresentationService` passes Default; tests use their own instance without changing global Default.

**Focused fix [auto], 2026-10-15:** before change `KatanaHitPredictionTests` **21/21, 0.41 s**. Three contract cases on old cast gave one expected failure: another registered type with valid volume returned false instead of true. After change **33/33, 0.61 s**, including 12 new cases; full EditMode **2393/2393, 76.52 s**, failed/skipped/inconclusive **0/0/0**, `Logs/Codex/2026-10-15/pattern-matching-tests-full.json`. Fresh Client.dll compiled after change, compilationFailed = false; independent review found no issues; all **160** combat asset/meta SHA-256 unchanged. Deduplication unchanged; existing `CombatFeedbackTests` passed in full suite; no new runtime deduplication scenario claimed. Agent ran no builds/live session. Other candidates are plans only; full R24 remains open.

**Acceptance [visual], 2026-10-15:** user confirmed Editor-host scenario: katana hit/miss, several strikes without excess repeated cosmetics, restart Play, no Console errors. Another targeting type through a module is covered by an automated test; separate client not checked in this manual scenario.

**Audit candidates, plans only; each implementation needs separate agreement:**

| Area | Finding and boundary |
|---|---|
| Navigation | Interwoven `PathSearchJob` modes remain separate R16 with unmanaged/Burst constraints and path/budget checks; do not mix into this task. |

**Trigger modules, full option 1: implemented, automatically checked, accepted 2026-10-15.** Scope: basic validation, hash, and firing calculations for three concrete `ActionTriggerData`. Full EditMode and Server/Player builds passed. Decision: [trigger modules](../decisions/combat.md#модули-триггеров).

1. Before replacement, capture old validator/hash/clock results for PhaseDelay, WholePhase, Event: tick/phase bounds, phase after charge release, firing count/first offset, repetition, event. Preserve payload/tag and 160 combat asset/meta SHA-256.
2. In `Shared/Combat/Triggers/`, add stateless `ActionTriggerModule`, generic base, explicit `ActionTriggerModules`, `PhaseDelayTriggerModule`, `WholePhaseTriggerModule`, `EventTriggerModule`. Each groups its type's basic validation, old hash tag/payload, `TryGetPhaseOf`, `FiringCountOf`, `FirstFiringOffsetOf`, `FiresInPhaseStartedAt`, `IsRepeating`, `TryGetEventOf`. Keep tags 1/2/3 and null/unknown handling; no data Execute/runtime scanning.
3. `ActionTriggerClock` remains a facade. Both overloads keep phase start through `CombatActionTimeline` for server/owner/visual; module calculates firing from prepared phaseStart. `ValidateTriggerAfterRelease` and event/projectile constraints remain shared, reading module metadata/Clock. Do not move event/hit rules.
4. Do not change `ActionEventRecorder`, `ActionEventRules`, hit records, future rejection, lag compensation, network, ECS order. SerializeReference types/fields, existing data/assets, balance/hash unchanged. Input is excluded.

**Trigger criteria [auto]:** before/after baseline; all three concrete types and invalid/null/unknown inputs covered; old errors/cross-constraints. Direct tag/payload comparison for all three; baseline/working hash **7001264534949003181**, all 160 combat asset/meta byte-identical. Focused tick-boundary, charge, katana, event, visual-firing tests; warm Clock without managed allocation; full EditMode/Server/Player builds. No new network session in this stage; user accepted 2026-10-15.

**Trigger [auto], 2026-10-15:** before integration **35/35, 0.73 s**, after **38/38, 0.71 s**, including three registry coverage and direct module golden/metadata checks. Old/new hash payloads match for all three; fixed goldens are in tests. Before/after hot Clock, after 64 warmups, runs 256 cycles with **0 managed allocation bytes**. Modules compile without errors; actual catalog valid, hash **7001264534949003181**. All **160** combat asset/meta and **9** Timeline/data/EventRecorder/Rules/hit records/history/input/visual timeline source SHA-256 unchanged. Search found no remaining runtime `case`/`is` on concrete trigger types. `ActionTriggerClock.IsInsideItsPhase` delegates to the single pure `PhaseDelayTriggerModule` formula. Independent review found no blockers. **Full EditMode 2381/2381, 77.56 s**, failed/skipped/inconclusive **0/0/0**, including existing ActionVisualTrackTests (owner/viewer/skipped phase), ActionEventTests, BowActionStateTests, MeleeFeatureTests, and 38 ActionTriggerModuleTests. `Logs/Codex/2026-10-15/r24-trigger-tests-full.json`.
**Trigger builds [auto], 2026-10-15:** Windows Development Mono with current Addressables (BuildWithPlayer): Server **181610488 bytes, 96.7016976 s**, Player **192515856 bytes, 104.7787127 s**; both Succeeded, **0 errors**, warnings **159/151**. All messages match corresponding previous lasting BuildReports verbatim; none new. Both `_Project.Shared.dll` contain three modules; no Tests/Editor delivery. Actual catalog valid after builds, hash **7001264534949003181**, repeated **160 + 9** SHA-256 unchanged. No new gameplay session/visual run; these were outside scope, behavior covered by focused tests above.

Final trigger cleanup: Settings/Scenes/Prefabs/ProjectSettings/Addressables unchanged, no TestTemp/game processes. Editor outside Play/compilation, scriptCompilationFailed = false, subtarget Player, clean Bootstrap. Console saved in `Logs/Codex/2026-10-15/r24-trigger-console-builds.json`, cleared to **0 errors / 0 warnings**. Stage accepted 2026-10-15; input discussed separately; full R24 remains open.

**Lasting effect modules: implemented, automatically checked, accepted 2026-10-15 (“next”).** Only validation/hash for five concrete `LastingEffectData`; no mechanic execution moved. Full EditMode/Server/Player builds passed. Decision: [lasting effect modules](../decisions/combat.md#модули-длящихся-эффектов).

1. Capture old validation/hash baselines for ModifyStat, Invulnerability, Invisibility, ParryWindow, Lifesteal: old errors/references, empty/unknown item, at most one parry window, numeric bounds, NaN/Infinity. Keep tags/payload, actual catalog hash, combat-asset SHA-256.
2. In `Shared/Combat/LastingEffects/`, add `LastingEffectModule`/generic base, explicit `LastingEffectModules`, separate `ModifyStatLastingEffectModule`, `InvulnerabilityLastingEffectModule`, `InvisibilityLastingEffectModule`, `ParryWindowLastingEffectModule`, `LifestealLastingEffectModule`. Stateless modules only keep old own-type validation/hash-field writing, no Execute/runtime assembly search.
3. Connect one registry to `LastingEffectsValidator`/`CombatContentHash`. Shared traversal keeps null/unknown rejection, error order, at most one ParryWindow. Keep tags 1–5, field order/bytes, hash tag 0 for null/unknown. Move validation exactly; add no NaN/Infinity checks.
4. Do not change typed runtime data consumers, capacity calculation, Stats/Health/Status, SerializeReference types/fields, assets, balance, network contract. Trigger/input excluded.

**Lasting criteria [auto]:** register all 5 concrete types explicitly, no duplicate types/tags; validator still rejects unknown/null. Compare old errors, exact Stat/Reply refs, empty Reply validity, single-window limit, old numeric behavior including NaN/Infinity. All five types' and null/unknown tags/payload match baseline; baseline/working catalog hash **7001264534949003181** and all 160 combat asset/meta byte-identical. Compilation, module/validator/hash focused tests, full EditMode, promised Server/Player builds required. Gameplay session/visual check excluded from agreed migration acceptance; network contract/execution unchanged. User accepted 2026-10-15 (“next”).

**Lasting [auto], 2026-10-15:** before integration **28/28, 0.46 s**, after **31/31, 0.57 s**, including three new registry checks. Modules compile without errors; full EditMode **2343/2343, 78.51 s**, failed/skipped/inconclusive **0/0/0**. Direct old private `AddLastingEffect` versus module tag/write matched **5/5** types; five golden payload hashes in tests. Actual catalog valid, hash **7001264534949003181**. All **160** combat asset/meta and **101** mechanic/data/capacity consumer source SHA-256 unchanged. Independent review found no issues.

**Lasting builds [auto], 2026-10-15:** Windows Development Mono/current Addressables (BuildWithPlayer): Server **181604168 bytes, 142.3503777 s**, Player **192509536 bytes, 135.9346119 s**; both Succeeded, **0 errors**, warnings **159/151**. Every warning message appears verbatim in corresponding previous targeting BuildReports; none new. Both `_Project.Shared.dll` contain all five concrete modules; Tests/Editor not delivered. After builds actual catalog valid, hash **7001264534949003181**; repeated SHA-256 of **160** combat asset/meta/**101** mechanic/data/capacity files unchanged. Editor outside Play/compilation, scriptCompilationFailed = false, subtarget Player, clean Bootstrap. Saved build messages, cleared Console to **0 errors / 0 warnings**. No game processes/new session/visual test; stage accepted 2026-10-15. Trigger/input remain separate; full R24 open.

Final lasting cleanup: Settings/Scenes/Prefabs/ProjectSettings/AddressableAssetsData unchanged, no temporary TestTemp/game processes; `git diff --check` exit 0.

**Targeting modules: implemented, automatically checked, accepted 2026-10-15 (“okay, next”).** All 9 concrete `CombatTargetingData` supported by stateless modules in explicit `CombatTargetingModules`: Self, AimPoint, Direction, PointFromAim, RadialAroundSelf, TargetsInVolume, StrikeVolume, AimedTarget, TrackedProjectile. Decision/boundaries: [targeting modules](../decisions/combat.md#модули-выбора-целей).

1. Before replacement, capture selection baselines: targets in old order, Point/Direction, empty results, sides/self/capacity, visibility, strict history, aimed target, existing `MobAimPoint`. Separately preserve each old hash tag/payload, baseline golden hash, actual assets.
2. In `Shared/Gameplay/Features/CombatAction/Targeting/`, each module groups settings/reference/instruction-context validation, old hash bytes, and own-type selection. `CombatTargetingContext` passes game/world/catalog/history/prepared finders without per-call allocation. Move three aim ranges from `AbilityAimPointFinder.TryGetAimReach` and AimedTarget aim-prediction restriction into module `TryGetAimReach`/`CanPredictAim`, preserving results. No data Execute; reject unknown types; no assembly scanning.
3. `StrikeVolumeTargetingModule` handles validation/hash and routes Fire to old `StrikeVolumeJudge`. Do not replace historical strike judging with simplified general targeting. Keep hit records, separate effect batches, processing order.
4. Remove old targeting switches in validation/hash/selection. Keep strict `CombatPoseReader`, target order/NetworkId tie-breaking, allies/self/capacity filters, mob tracked aim. Do not rewrite specialized `AimedTargetRules`, `ClearShotFinder`, or client `KatanaHitPredictor`. SerializeReference types/fields, GUIDs, asset content unchanged. Lasting/trigger/input excluded.

**Targeting criteria:** before/after baseline scenarios give identical targets/order/Point/Direction. Cover all 9 types, unknown type, incompatible instruction context/references. Preserve old hash tags/payload, golden **7001264534949003181**, actual assets byte-for-byte. Require no selection-call allocations, compilation, full EditMode, Player/Server with current Addressables, joint session.

**Targeting [auto], 2026-10-15:** old resolver characterization **27/27, 0.74 s**; after modules **51/51, 1.00 s**. Full EditMode **2312/2312, 76.83 s**. All 9 types' old private hash-method payload/module payload matched. Actual catalog valid, hash **7001264534949003181**. All **160** original combat asset/meta SHA-256 unchanged. Two warm allocation tests each run 256 calls with **0 managed allocation bytes**; covers measured scenarios, not whole game frame. Independent runtime review found no blockers. `StrikeVolumeFinder` reads shape through `module.TryGetStrikeVolume`; specialized `AimedTargetRules`, `ClearShotFinder`, client `KatanaHitPredictor` unchanged.

**Targeting builds [auto], 2026-10-15:** Windows Mono Development: Server **181599993 bytes, 136.63817 s**, Player **192505357 bytes, 124.99158 s**; both BuildReports Succeeded, **0 errors**. Server/Player warnings **159/151**, none new from targeting: FishNet **153/145**, Zenject **2/2**, existing CombatantGizmos **3/3**, disabled PipelineRuntimeConfig **1/1**. Both deliveries contain `CombatTargetingModules` in `_Project.Shared.dll`; Tests/Editor not delivered.

**Targeting network [auto], 2026-10-15:** dedicated process + fresh Player + Editor client. Editor clientStarted = true, serverStarted = false, contentValidated = true, hash **7001264534949003181**; two players NetworkId **1/2**, two PlayerNetworkBridge, **10 entities**. Editor Console **0 errors, 0 warnings**. Headless startup keeps two existing native Built-in Resource Error, already recorded in SO stage/R02; no new managed exceptions. Checks composition/connection/session data; user accepted stage 2026-10-15. Full R24 remains open; lasting/trigger/input separate tasks.

Session stopped: processes closed, Editor outside Play/compilation, subtarget Player, clean Bootstrap, Console 0/0. Repeated 160 SHA-256 matched; no final settings/scene/prefab/Addressables changes; `git diff --check` exit 0.

**Previous R24 stage: ScriptableObject as combat balance source. Implemented/automatically checked 2026-10-15; awaiting user acceptance.** Goal: create/tune definitions in Inspector, retaining manual changes without moving numbers back to C#. Choices/reasons: [decision](../decisions/combat.md#источник-боевого-баланса-и-постоянные-id).

1. Record real assets, GUIDs, stable IDs, links, catalog composition/hash; inspect recipe consumers and Editor commands that overwrite definitions.
2. Make existing SOs the sole working-balance source. Preserve values, GUIDs, IDs, references; `CombatContentIds` keeps named predefined IDs. Create definitions through regular `VoxTerra/Combat` Create Asset menu; add CombatCatalog refs manually. Drafts outside catalog are not included automatically.
3. Remove `Rebuild Combat Content`, `Apply Baseline`, and working-content writer. Recipes/factory remain only in `Assets/_Project/Code/Tests/Combat/Defaults/` for isolated tests; runtime/Editor do not reference them. Keep `Link Combat Catalog` without overwriting balance.
4. Add `VoxTerra > Combat > Assign Free ID`: checks every definition under `Assets/_Project`, including drafts, and assigns ID in its family space. Abilities/normal actions share Actions. Editor-only `Assets/_Project/Editor/CombatIdRegistry.asset` keeps issued IDs permanently, including deleted ones. Registry outside Settings/Addressables, not loaded by game.
5. Add `VoxTerra > Combat > Validate Combat Catalog` and same pre-build check: runtime validity, exact asset-instance refs, registry consistency. Check does not fix numbers/rebuild content.
6. Test migration/authoring: number edits/new definitions survive tools/Editor reruns. Manually included content enters catalog/Addressables and is available in-game. Reject wrong refs/duplicate IDs; preserve deleted-asset reservations. Host/client read same data; mismatched hash still blocks incompatible combat.

**Migration acceptance:** without balance edits, preserve graph/values/GUIDs/IDs/hash. Manual number edits change hash and survive tools/reload. Tests cover manually added ability, duplicate IDs, different asset ref with same ID, draft, permanent deleted-definition reservation. Invalid catalog/registry blocks build; service registry excluded from runtime. Require compilation, catalog/reference/authoring tests, client/server with current Addressables, joint session. Remove temporary definitions/numbers before final delivery. Main risks: lost migration refs/hidden asset overwrites. Code presets test isolated mechanics; working SOs define real content.

**Migration implemented/automatically checked 2026-10-15; awaiting user acceptance.** SO is working source, catalog manual; ID assignment/permanent reservations/pre-build validation connected. Recipes only in Tests; both Shared.dll deliveries contain none of seven recipe/factory types; no Editor/Tests.dll. Main registry has 43 initial reservations, absent from Addressables. Shared validator rejects another instance at the same ID, including Editor-host. After Undo, command restores its GUID reservation independently of other undone assignments.

**[auto]:** EditMode **2261/2261, 44.66 s**, including 26 authoring tests and 2 melee/bow cases with a foreign action instance. Duplicate-after-Undo regression initially **1/1** failed; after fix **26/26** authoring/full suite above. All 160 original combat asset/meta SHA-256 matched before work. Preserved 43 definitions, GUIDs, IDs, graph, hash **7001264534949003181**. New test ability manually added to separate catalog; cooldown edit to 47 ticks changed hash and survived reimport, real Addressables bundle build/read, full Unity restart (PID 31368 → 36708), retaining GUID/ID/ref/reservation. Removed probes/restored values; no final scene/package/ProjectSettings/Addressables setting changes.

**Builds/network [auto]:** Windows Mono Development/current Addressables: Server **181587829 bytes**, Player **192493197 bytes**; BuildReport 0 errors, 7/151 warnings from unchanged libraries/Pipeline/CombatantGizmos. Dedicated Server + Editor client + fresh Player client: two players (NetworkId 2/11), contentValidated = true, original hash. Console 1052 → 1055, no new warn/error. Temporary client Health 100 → 101 split hashes 7001264534949003181/10460035734504986023: disconnected, contentValidated = false; restored value. Two existing native headless Built-in Resource Error also appear in accepted R02 log from 2026-10-09; no managed exceptions in network run. Test processes closed, Editor outside Play, subtarget Player, clean scene. **[visual] needs user checking:** Inspector flow Create Asset → Assign Free ID → manual inclusion → Validate. Stage does not close targeting/lasting/trigger/input organization.
**After trigger, separate discussion:** input support organization. Data already forms new combinations; a new mechanic needs a runtime class. Execute in data classes is forbidden.

**Recipe split, 2026-10-14: done, automatically checked, awaiting acceptance.** User chose CombatCatalogDefaults split first, then separate review of other support areas; also agreed one ID file with named groups. Order: capture composition/values/refs → move recipes by role → compare graph/hash → compilation/full EditMode. For ID grouping, compare every number, repeat snapshot/catalog tests. `CombatStatDefaults`, `CombatStatusDefaults`, `CombatWeaponDefaults`, `CombatAbilityDefaults`, `CreatureCombatDefaults` set values/create definitions. `CombatCatalogDefaults` passes created dependency instances and assembles old lists. All starter stable IDs live in `CombatContentIds`: Stats/DamageTypes/Statuses/Weapons/Projectiles/Zones/EffectSets and Actions/{Abilities,Katana,Bow,Creatures}. `CombatDefinitionFactory` provides naming/sector-shape operations. Smoke duration reads created protection status; balance unchanged.

**[auto]:** fresh Shared.dll contains all six helper types, compiles without errors; EditMode **2239/2239, 42.59 s**. Normalized baseline/real CombatCatalog.asset before/after snapshots matched: 43 definitions each, list/nested-effect order, types, IDs, names, values, 154 references total; each ref points to its own catalog instance. Excluded Unity object service addresses from comparison; actual asset GUIDs retained. Both hashes **7001264534949003181**. No asset/scene rebuilding/edits; no client/server builds in this stage.

**ID grouping [auto]:** all 43 numeric constants matched old values; fresh Shared.dll contains `CombatContentIds`, compilation clean. Catalog tests **32/32, 0.46 s**. Repeated both-catalog snapshots matched original, hash retained.

**Authoring history before migration:** combat assets were code-derived. R25 protected manual definitions from deletion through `VoxTerraGenerated`. Current stage removes overwriting writer/rebuild entirely; no preview needed for removed path.

**Acceptance:** existing combat hash, unknown-type rejection, catalog/reference tests; preserve GUIDs/manual visual assets. Renaming a SerializeReference type needs migration, such as MovedFrom, and checks on real assets.

**Atomic effects stage done, awaiting acceptance, 2026-10-14 [auto]:** all 11 concrete CombatEffectData registered; three switches replaced with modules, no fallback. Added PercentHealCombatEffectData/Kind to existing HealRequest; Jenny regenerated API, component index/replication unchanged. Full EditMode 2239/2239 (43.70 s), including 24 PercentHealingTests/22 CombatEffectModuleTests. CreateBaseline/real CombatCatalog.asset before/after hash 7001264534949003181. Temporary asset with share 0.125/healing 35 saved/reloaded: unsaved 0.5 reset to 0.125. Type available to TypeCache/ReferencePicker; probe removed. Existing combat assets/scenes unchanged. BuildReport Dedicated Server 181602569 bytes, Player 192506945 bytes; both Shared.dll contain new effect/module/Kind. Live Editor-host + fresh headless client: two players, target NetworkId 10, server 20% healing at 100 HP gave 50 → 70; HealRequest cleared. Console 2489 → 2498: no new warn/error. This checks server state, not client HP rendering/visuals. Client closed, Play stopped, subtarget Player. R24 remainder above is not closed by this stage.

<a id="r25-editor-инфраструктура-и-генераторы"></a>

### R25. Editor infrastructure and generators

**P3, destructive-command protection is P2 · S–M · proven duplicates + local risks. User choice on 2026-10-10: all four parts in order — deletion protection, Editor duplicates, VOX parsing, Python generators.**

MobContentMenu/EntityReplicatorMenu repeat FishNet reserialization reflection — an existing debt. LoadRequired/LoadOrCreate/EnsureFolder repeat in MobContentMenu/WolfContentMenu/GoblinContentBuilder. Shared SettingsAssetCreator lives in Combat despite wider use. Four Vox generators repeat chunk/palette/VOX writing. Blender species already use shared build_character_rig; keep this.

**Evidence:** [MobContentMenu.cs](../../Assets/_Project/Code/Editor/Mobs/MobContentMenu.cs):138, 302–359; [EntityReplicatorMenu.cs](../../Assets/_Project/Code/Editor/Net/EntityReplicatorMenu.cs):64–89; [WolfContentMenu.cs](../../Assets/_Project/Code/Editor/Creatures/WolfContentMenu.cs):302–340; `SettingsAssetCreator.cs` (removed in part 2); `build_character_parts.py` (removed with the old lizard path); [build_winged_parts.py](../../Tools/Vox/build_winged_parts.py):59–77.

**Work:** narrow ContentAssetStore/FishNetPrefabAuthoring and a shared Vox writer; keep species geometry recipes separate. Check dependencies before writing. Add a preview/delete policy for generators with RemoveOrphans. Shared tools must import without running main.

**Local hardening:** VoxParser/VoxChunk compute bounds with int addition/multiplication without overflow protection and do not check the full children range in IsInside. Add a bounded cursor/safe arithmetic and malformed cases. No crash from a specific file was reproduced.

**Acceptance:** repeat commands with unchanged GUIDs and VOX bytes/geometry; reject malformed input correctly; do not save another modified scene. The new shared writer must not change palettes, axes, or pivots.

**Part 1 — deletion protection, 2026-10-10 [auto]:** chosen option: “delete only our own”. `CombatContentWriter` (folder and catalog path are parameters) labels every written asset `VoxTerraGenerated` (`Editor/Content/GeneratedAssetLabel`). Labeled orphans are deleted; unlabeled ones remain with a warning. A manual asset of another type at a new definition's path stops the write before changes. An owned asset whose type changed is recreated with a warning and a list of referencing files (`GuidReferenceFinder`). Dry run before changes: 43 assets, all in defaults. `CombatContentWriterTests`: 6/6 in a temporary folder. Real rebuild: GUIDs unchanged, labels on 43/43. Only SerializeReference `rid` numbers changed in `.asset` files — existing rebuild noise, reverted; only `.meta` files go into the commit.

**Part 2 — Editor duplicates, 2026-10-10 [auto]:** `Editor/Content/ContentAssetStore` (`LoadRequired` with a hint, `LoadOrCreate`, recursive `EnsureFolder`) replaced five loading copies, four `EnsureFolder` copies, two `LoadOrCreate` copies, and `SettingsAssetCreator` (removed from `Editor/Combat`). `Editor/Net/FishNetPrefabAuthoring` is the only FishNet reflection path: reserialization, prefab collection registration, and call validation before writing. The debts entry is closed. Repeated Create Mob Content, Build Wolf Content, Add Entity Replicator, Create or Link Camera Settings runs had no errors. Changes were existing noise (entry order, zero fields, `_initializedTimestamp`), reverted. Found: since `3276cb05`, `EntityReplicator` in `Player.prefab` was absent from `NetworkBehaviours` (`_componentIndexCache: 255`). The standard command registered it in a separate commit.

**Part 3 — VOX parsing, 2026-10-10 [auto]:** tests first: chunk content length `int.MaxValue` and children length `int.MaxValue` caused `IndexOutOfRangeException`; voxel count `0x40000001` (×4 overflowed to 4) caused `OutOfMemoryException`. Fix: `VoxChunk.IsInside` computes the end in long and includes children; XYZI count checks use long; `MAIN` length and child-end checks use long. `VoxParserTests` + meshes: 20/20. All 33 project `.vox` files parse.

**Part 4 — Python Vox generators, 2026-10-10 [auto]:** shared `Tools/Vox/vox_writer.py` (`chunk`, `palette_with`, `size_of`, `write_vox`) replaced four `.vox` writing copies. Palettes and recipes stay in species scripts. All four have `if __name__ == "__main__"`: imports no longer run generation. `.meta` scripts (`write_meta`) were not merged: their pivot formatting differs, and a shared version would change `.meta` bytes. Check: run from the project root before and after the edit. Git sees only `.py` changes; all `.vox`, `.meta`, and `WolfParts.json` files are byte-identical; script output matches. R25 is closed.

<a id="r26-малые-общие-расчёты-мира-и-столкновений"></a>

### R26. Small shared world and collision calculations

**P3 · S–M · proven duplicate; the shared world pipeline is already split well.**

AreNeighboursResident matches in meshing/path graph. Generation/meshing/graph queues share the same budget/keptCount/RemoveRange structure. Capsule overlaps/personal space repeat some vertical/XZ/fallback/voxel correction geometry but solve different problems.

**Evidence:** [ChunkMeshingPipeline.cs](../../Assets/_Project/Code/Shared/World/Streaming/ChunkMeshingPipeline.cs):143–176, 262; [ChunkPathGraphPipeline.cs](../../Assets/_Project/Code/Shared/World/Streaming/ChunkPathGraphPipeline.cs):99–126, 202; [ResolveCapsuleOverlapsSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/Systems/ResolveCapsuleOverlapsSystem.cs):72–118; [SeparatePersonalSpacesSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/Systems/SeparatePersonalSpacesSystem.cs):75–105.

**Work:** one neighborhood-readiness query and small BodySeparation/VoxelCorrection calculations. Share a queue processor only if queue semantics match. Do not add a universal task graph or merge physical separation with soft personal spacing.

**Acceptance:** 26 neighbors/world bounds, abandoned jobs, center changes during jobs, Store ownership/Dispose; unchanged separation outcomes and NetworkId order. Block-edit invalidation remains M13 debt.

**Result, 2026-10-11, accepted by the user.** User choice: option A. `ChunkStore.AreNeighboursResident` asks the residency owner one question for meshing and path graphs. `Movement/BodySeparation` holds two pure formulas (`AreOverlappingVertically`, `DirectionApart`) for `ResolveCapsuleOverlapsSystem` and `SeparatePersonalSpacesSystem`. Shift-to-correction-velocity conversion was not merged: the systems use different arithmetic order; a shared method would change the last bits. Generation/meshing/graph queues were not generalized because their steps have different meanings. [auto] EditMode 1971/1971; the `MobDecisionCostProbe` combat checksum is unchanged (`3311BDCE`).

<a id="r27-папки-имена-и-локальный-стиль"></a>

### R27. Folders, names, and local style

**P3 · M · no namespace violations found. Part 1 (names and comments) follows R28 immediately; part 2 (folders and movement components) follows the responsibility splits.**

**Part 1. Names are contracts (user rule on 2026-10-10, [code-style.md](../rules/code-style.md#имена-как-контракт)).** Rename `Try*` methods without `bool` to match actual behavior, or return `bool` (about 20 found: `MobView.TryAssemble`, `PlayerActionStarter.TryStart*`, `PlayerCombatActions.TrySwitchWeapon`, `SpawnWorldMobsSystem.TrySpawnGroup`, `FootPlacement.TryStart*Step`, `PlayerNetworkBridge.TryBecomePredicted`, etc.). Read action methods that silently return without a result; make names or behavior follow the contract. Then go folder by folder and remove comments that repeat names and long explanations that belong in decisions. Unnamed `&&` conditions and static-field `_camelCase` issues below belong to the same part.

Input found during R28 (pattern search, incomplete list). `Try*` without `bool`: SeparatePersonalSpacesSystem.TryMove, SpawnWorldMobsSystem.TrySpawnGroup, EmitZoneEnterEffectsSystem.TryGreetArrivals, EmitZoneStayEffectsSystem.TryFire, PlayerActionStarter.TryStart/TryStartDodge/Katana/Ability/Bow, PlayerCombatActions.TrySwitchWeapon/TryStartBufferedAction, AssetsLoader.TryReleaseOperation, PathStepRules.TryAddRise/Fall/Jump/TryAdd, ChunkMeshJob.TryEmitFace, PlayerNetworkBridge.TryBecomePredicted, PredictedProjectileBuilder.TryAddActionProjectile, ReplicatedEntityTracker.TryRemember, UpdraftStreakEmitter.TryEmitAround, MobView.TryAssemble, LocalPlayerCameraBinder.TryBindCamera, FootPlacement.TryStartTrailingLedgeStep/ScheduledSteps/StretchedStep. Actions that silently return: EmitGliderHitRepliesSystem.Emit, EmitParryRepliesSystem.Emit, FireActionInstructionsSystem.Fire, StaggerRules.Apply, ApplyDamageSystem.Apply, ParryGuard.EndGuard, SpawnRequestedProjectilesSystem.Spawn, StatusRemover.RemoveAt, RequestMobStatusesAndHealsSystem.RequestFullHeal, SyncedFieldWriter.WriteNetworkId/WriteAbilityLoadout, CombatStatusBuffer.RemoveAt, PlayerNetworkBridge.WriteLookForViewers, PathGraph.Remove (possibly intended idempotence). `BowMotionTests.Asset_BowHandMovesLeftWithoutMovingTheStringHand` names a past edit rather than a rule. Read each case first: rename normal skips; fix behavior for hidden errors.

**Part 1 result, 2026-10-10.** The user chose the scheme recorded in [code-style.md](../rules/code-style.md#имена-как-контракт). About 30 methods were renamed by condition (`MoveIfFree`, `EmitFaceIfVisible`, `BecomePredictedIfOwnMirror`, `StaggerIfAlive`…). `bool TryX`: `PlayerActionStarter.TryStart*` and `PlayerCombatActions.TryStartBufferedAction` (`ref` state; the step uses bool instead of comparing `ActionInstanceId`), `SpawnWorldMobsSystem.TrySpawnGroup` (`out` size). Visible errors: unknown projectile, zone, action, parry/glider reply, mob species, or empty effect list use `LogError`; status `RemoveAt` and stat/zone-guest overflow throw. Fixed: an unknown projectile ID no longer advances the prediction number; no parry reply request is created without a reply; the validator rejects stagger duration 0 (`[Min(1)]`). The bow test was split into three rule-based tests. Comment cleanup and a second rename batch were done on 2026-10-11 (`ICombatantView.ExistsInScene`, `FootState.SwingProgress`, `TryContinueRelease`, `TryAddAttachment`, `IndexOfOpenWindowAt`, `CombatParryMessage.ParrierNetworkId`, `SendLastingCombatVisualsToNewPlayersSystem`, etc.; visual `Advance` split into `void Advance` and `IsFinished`; dead `CombatParty` removed; missing cosmetics report errors through `MissingVisualLog`). Agent findings still open: `CharacterHitReaction.TryGetFlash` changes state; `CreatureDebugDriver.SpawnNextSpecies` removes the creature after the last species; `CombatDebugAuthority.SwapAbility` silently drops requests in combat; `CharacterAssembler` silently skips unknown parts; `PathSearchSettings.ApplyForAuthoring` intentionally remains on other assets; names `FootPlacement.LeftFoot/RightFoot` (ankles), `CharacterProportions.LegReach/FootClearance` (hip-height shares), `BowMotion.WithAimPitch` (launch tilt), `PlayerNetworkBridge.TryGetFreshInput`, `NetworkLaunchArguments` (reads and selects a mode).

All checked namespaces match paths. AssemblyAccess without a namespace is a valid assembly-attribute file. Shared has no reverse references to Client/Server. Navigation issues are large flat folders and plain calculation classes in Systems, not widespread wrong paths.

**Proposal:** split Combat into Definitions/Validation/Targeting/Geometry/Content; Net into Contracts/Serialization/Prediction/Bridges/Replication; Presentation into Rigs/Locomotion/Humanoids and Combat/{Actions,Weapons,Feedback,Projectiles,Death}; shared Editor infrastructure into Content/Net. Feature-owned runtime code stays in Features/<Name>. Do not create a shared folder for all systems/components.

**Exact local examples:** AbilityAimPointFinder/AimedTargetFinder are plain calculations in Ability/Systems; CombatHitQuery contains data and a large geometry facade. Private static readonly TickMarker, VertexLayout, BipedPhases, TintId, ChoicesByBase, and others violate _camelCase. Unnamed && conditions occur in MobBowPose:151, PlayerSimulationStep:145, MobBehaviourDefaults:65.

**Movement components in Common:** Velocity, Direction, JumpSpeed, Grounded, and JumpSelfRequest live in CommonComponents; other movement data lives in MovementFeatureComponents. Move them to Movement and keep class names, then run Jenny, compile, and fix using directives. Source: the ECS component layout post, accepted on 2026-10-09. File order: [component rule](../rules/entitas-components.md#данные).

**Style scan boundary:** 194 single-line if statements with && were found across handwritten C#, including tests. These are candidates, not 194 defects. Exclude conditions with out/pattern variables or side effects from mechanical conversion. Searches for var/Task/async void found only comments and UniTaskCompletionSource.Task, with no confirmed violations of these bans.

**Acceptance:** moves preserve .meta/GUID, namespace, asmdef, Jenny, SerializeReference migration, assets/prefabs, and links in both doc sets. Apply local formatting along the way, without another mass rewrite.

**Part 2 agreed by the user on 2026-10-16.** Scope: option A — `Shared/Combat`, `Shared/Net`, `Client/Presentation/Combat`, `Client/Presentation/Characters`, `Editor/Poses`, and movement components from `CommonComponents` to Movement. One stage per folder, each compiling and passing tests; Codex does not work in the project during the move. Namespaces follow new paths. Rewrite `ns:` entries for 27 `[SerializeReference]` classes in combat assets with a script (option A, without `[MovedFrom]`). Organize by role as proposed above. `Net` is a separate layer with its own logic; its split must be clear and easy to read. Check compilation, Jenny, full EditMode, unchanged content hash **7001264534949003181**, no missing types in Console, both builds, and doc checks. [visual]: a short combat/mob run in a build.

**Part 2 implemented and accepted by the user on 2026-10-16.** Six stages, each checked separately: components `Velocity`, `Direction`, `JumpSpeed`, `Grounded`, `JumpSelfRequest` moved to `MovementFeatureComponents` (file order: state → flags → requests); `Shared/Combat` (76 files), `Shared/Net` (45), `Client/Presentation/Combat` (90), `Client/Presentation/Characters` (80), `Editor/Poses` (38) split by roles from [project-setup.md](../rules/project-setup.md#сборки-и-ресурсы) and [net-layer.md](../rules/net-layer.md#граница-и-размещение). Moves used `git mv` with .meta; namespaces follow new paths; using directives and full names were fixed by script. `ns:` in 44 combat assets and `m_EditorClassIdentifier` in assets/prefabs were rewritten. Generated: full names of 13 types replaced by script, then `gen` (allowed method: [entitas-codegen.md](../pitfalls/entitas-codegen.md#перенос-типа-который-generated-называет-полным-именем)). Moving components changed `GameComponentsLookup` indexes; a repeated `gen` at each stage gave an empty diff. [auto]: compilation without errors after each stage and at the end, full EditMode **2496/2496**, 120 ScriptableObjects and 5 prefabs without missing types/scripts, hash **7001264534949003181** (`Logs/Codex/2026-10-16/r27-*-tests.json`, `r27-assets-check.cs`).

<a id="r28-сверить-документированные-решения-с-действующим-кодом"></a>

### R28. Check documented decisions against current code

**P2 for contracts, P3 for comments · S–M · confirmed text drift.**

The ECS-only appearance entry conflicts with CharacterView → bridge.Appearance. decisions/presentation promises model-position ghost noise, while CharacterGhost.hlsl/CharacterVertexColor use screen coordinates. Some world/comments still say “one world per process”, though the decision is “one store per world”. World decisions also contain the old “no swimming yet”. Current runtime/menu code contains historical M5/M6/M7 wording.

**Evidence:** [presentation decisions](../decisions/presentation.md):69; [CharacterGhost.hlsl](../../Assets/_Project/Art/Shaders/CharacterGhost.hlsl):12–30; [CharacterVertexColor.shader](../../Assets/_Project/Art/Shaders/CharacterVertexColor.shader):113, 206, 267; [world decisions](../decisions/world.md).

**Work:** establish the intended behavior for disputed contracts, then fix code or text in the right task. Sync mirrors and relevant HTML. Do not automatically choose the old documented behavior. Move long cross-feature explanations from code to decisions; keep local reasons in code.

**Acceptance:** semantic review and agent/HTML checks. Do not update test dates without a run. This plan does not replace current rules or approve new decisions.

**Result on 2026-10-10.** The ghost decision now matches code (screen noise); the “view reads shape and appearance from the bridge” exception is recorded until R08; “one store per process” changed to “per world” in code and voxel-world; stale “no swimming” and “AI does not choose targets yet” statements were removed. Under the “no history in code” rule, comments in 191 files lost dates, milestones, and history. `CreateM5Baseline`/`ApplyM5BaselineForAuthoring` became `CreateBaseline`/`ApplyBaselineForAuthoring`; dead `InputCommand.IsJumpRequested` was removed. Compilation clean; EditMode 1966/1966 (2026-10-10). Found `Try*` contract violations and silent actions feed R27 part 1.

<a id="r29-кодеки-репликации-из-генератора-исходников"></a>

### R29. Replication codecs from a source generator

**P2 · M–L · user choice on 2026-10-09: remove replicator reflection with a Roslyn source generator. Stages 1 and 2 accepted on 2026-10-10; the user deferred stage 3 on 2026-10-10 until R03. Brief discussion before each stage.**

Currently, `ReplicatedCodecBuilder` reflects over fields of 25 `[Replicated]` components at startup. Each server tick writes changed components through `FieldInfo.GetValue`. Every field is boxed, recursively for structs; fixed buffers use `Marshal.AllocHGlobal`. The client reads remote mirror components the same way. R23 measured 17 allocations for a two-component packet.

**Why a source generator.** Unity uses this for Netcode for Entities serialization. Code appears automatically on each compile, with no manual step or stale file. Output is normal C#, compatible with IL2CPP. FishNet IL weaving and a Jenny plugin were considered and rejected; see the `decisions/architecture.md` decision recorded in stage 1.

**Design:**
- Generator source: `Tools/ReplicationGenerator/` (.NET Standard 2.0 project, `Microsoft.CodeAnalysis.CSharp` 4.3.0 — **exactly 4.3**; Unity 6 silently refuses other versions).
- Build: `Tools/ReplicationGenerator/build.ps1` (`dotnet build -c Release`) copies the DLL to `Assets/_Project/Code/Shared/Net/Replication/Generator/`.
- In Unity, the DLL has the `RoslynAnalyzer` label and all platforms disabled, including Editor and Standalone. Store it in Git LFS (`*.dll lfs` is already configured).
- The generator runs only when compiling `_Project.Shared`; it emits nothing in other assemblies.
- Each `[Replicated]` class gets a codec with direct `ReplicationWriter`/`ReplicationReader` calls in declaration order, matching current `MetadataToken` order.
- Component ID is the constant `GameComponentsLookup.<Name>`. Generate the “ID → codec” registry as one file.
- A struct with private fields or a fixed buffer (currently `CombatStatBuffer` and `CombatStatusBuffer`) must be `partial`: the generator puts write/read methods inside it. Copy the buffer as one block through an unsafe pointer, using the same size as now (`Marshal.SizeOf`). Shared allows unsafe code.
- An unsupported field type, missing `partial`, or `[Unique]` with `[Replicated]` causes a **compile error** with a field path (`CPGR001…` diagnostics), not a runtime exception.

**Stages:**
1. **Generator alongside old code.** Project, build script, DLL in Unity, generation for all 25 components. Runtime still uses reflection.
   - Test: with distinct field values for each component, new and old codec bytes match, and reading them back restores the same values.
   - Record byte-level packet fixtures as test data; they are needed after removing old code.
   - Record the decision and dependency approval in `decisions/architecture.md` (Libraries section).
2. **Switch.** `ReplicatedComponentCatalog` takes codecs from the generated registry. Remove `ReplicatedCodecBuilder`, `ReplicatedValueCodec`, and `ReplicatedFieldCodec`.
   - Guard test (reflection only in this test): every `[Replicated]` type in `GameComponentsLookup.componentTypes` exists in the registry, and vice versa.
   - Stage 1 packet fixtures match.
3. **Schema fingerprint.** The generator emits a hash of components, fields, and types. The server sends it with the combat content hash. A client with a different fingerprint refuses to join with a clear reason instead of failing to parse a packet mid-game. **Deferred by the user on 2026-10-10:** put this check into R03 connection phases, where an authenticator can reject before spawn, rather than combat hash broadcast, which may arrive after the first replication packets. Entry: [debts.md](debts.md#сеть-и-репликация).

**Stage 1, 2026-10-10 [auto]:** generator: `Tools/ReplicationGenerator/Generator`; diagnostic checks: console `Tools/ReplicationGenerator/Checks` (user choice over xUnit); build/copy: `build.ps1`. Checks: valid input compiles, lengths match the calculation, each CPGR001–CPGR009 fires separately, nothing is emitted outside Shared. Unity 6000.3.22f1 compiles without errors or CS8785. The 25 codecs and `GeneratedReplicationCodecs` exist only in `_Project.Shared`. `ReplicatedComponentCodec` became an abstract base; the old codec is `ReflectedComponentCodec`. The catalog still uses reflection. `GeneratedReplicationCodecTests`: 5/5 — registry matches the catalog, all 25 component bytes match reflection, reading into a “dirty” component overwrites every field, and writing/reading all components allocates at most once per round (the reader itself). Fixtures for 25 components: `ReplicationRecordedBytes`. Full EditMode: 1957/1957. The generator rejects char fixed buffers that reflection accepted; none exist. Player and Dedicated Server builds are not checked yet — stage 2 acceptance covers them.

**Stage 2, 2026-10-10 [auto]:** the catalog gets codecs from `GeneratedReplicationCodecs`. `ReplicatedCodecBuilder`, `ReplicatedValueCodec`/`ReplicatedFieldCodec`, and `ReflectedComponentCodec` are removed. The runtime unsupported-type check and `UnsupportedFieldType_FailsWhenTheCatalogIsBuilt` test are removed; CPGR001 handles it. `ReplicatedEntityTracker` iterates IDs without an interface enumerator. New generator diagnostic CPGR010 skips a component absent from `GameComponentsLookup` with a warning; otherwise a new `[Replicated]` component would create a Jenny cycle (Jenny reads a compiled DLL). Tests: reflected `[Replicated]` set equals the registry; 25 component fixtures; round-trip reads into dirty components. Applying a packet to a mirror and skipping allocate at most once per packet (the reader); server change writes allocate 0 times. Full EditMode: 1956/1956. Player and Dedicated Server (Development, Mono) builds succeeded. Both `_Project.Shared.dll` files contain the registry; `VoxTerra.ReplicationGenerator.dll` is absent from builds. Smoke: build host + Editor client through `TryJoin`, 12 mirrors. Players and mobs received HP, species, faction, capsule, hitbox, stats, team, weapon, action, and goblin aim. HP and phases changed between snapshots; no errors. Statuses appeared as an empty buffer: the smoke had no way to apply one. `EntityReplicationTests` cover status-buffer transfer. A pitfall was found: Dedicated Server builds leave the Editor on the Server subtarget — [unity-editor.md](../pitfalls/unity-editor.md#после-сборки-сервера-редактор-остался-на-подцели-server). User manual check (host + client, movement, wolf, goblin, status): “checked, everything works”.

**Forbidden:** change packet format or field order; use `System.Linq.Expressions` or `Reflection.Emit`; copy entire structs as blocks (padding breaks byte-level “same value — send nothing” checks); generate in assemblies other than Shared; edit generated code by hand.

**Expected issues:**

| Symptom | Cause | Action |
|---|---|---|
| Generator does not run; registry empty | `Microsoft.CodeAnalysis` is not 4.3, `RoslynAnalyzer` label missing, or platforms not disabled | Check DLL .meta and package version; the stage 2 guard test fails immediately |
| CS8785 warning in Console | Generator threw and emitted nothing | Fix the generator; do not bypass the check |
| New generator build not loaded | Unity keeps the old analyzer | First confirm Shared was actually rebuilt: [unity-editor.md](../pitfalls/unity-editor.md#время-сборки-shared-не-доказывает-работу-нового-генератора); then reimport the DLL or restart the Editor |
| Byte comparison differs on a buffer | Block size differs from `Marshal.SizeOf` | Use the buffer struct's `sizeof`, as now |
| IDE cannot see generated types | Analyzer missing from VSCode csproj | Regenerate projects (Unity → Preferences → External Tools) |
| `build.ps1` fails with ParserError on Russian text | Windows PowerShell 5.1 reads UTF-8 without BOM as ANSI | Keep the script in ASCII, like other `Tools/*.ps1` files |

**Acceptance [auto]:**
- compilation without generator warnings;
- byte-level fixtures;
- guard test;
- `EntityReplicationTests` and full EditMode;
- GC.Alloc counter: server writes of changed components and mirror packet application allocate nothing per field (only the packet reader is allowed);
- Player and Dedicated Server builds succeed;
- host and separate client see each other, mobs, damage, and statuses.

**[visual]** Nothing to check: game behavior is unchanged.

<a id="аудит-2026-11-12"></a>

## Audit 2026-11-12: new findings

Second full audit, 2026-11-11 to 2026-11-12, source commit b01d0265a39ca31e1062c77ff9ce02a94d685e85 with a clean tracked tree. Seven area passes: ECS core and composition, networking, combat, world and movement, mob AI and navigation, client presentation and UI, documentation. The audit changed no code, assets, settings, or accepted decisions.

**Every item below is proposed and not agreed.** Before starting an item, discuss it with the user through the root workflow. Items marked **Decide** need a user choice first; do not pick an option yourself.

Evidence limits: findings come from reading code. Unity, tests, builds, and the profiler were not run. Line numbers refer to the source commit.

- **Checked:** the cited code was read again in the summary pass.
- **Read:** an area pass read the code; not reread.
- **Risk:** a consequence derived from the code, not reproduced.

P1/P2/P3 and S/M/L mean the same as in [Scope and evidence limits](#охват-и-границы-доказательств).

<a id="очередь-аудита-2026-11-12"></a>

### Queue

| Stage | Work | Items | When |
|---|---|---|---|
| I | Server trust in client input, tick safety, session and profile safety | R30–R35 | First; before any public test |
| J | Order, state ownership, one path per combat question | R36–R40 | Before M10 content |
| K | Dependency composition | R41 | Before any folder move |
| L | World storage and pipeline | R42–R46 | Before M13; R42 before more players |
| M | Mob behavior | R47–R51 | With the next mob work |
| N | Content, presentation, input, UI | R52–R59 | R53 before the lizardfolk upgrade; R56 before M9 step 9; R52 with M10 |
| O | Module boundaries, large classes, folders | R60–R62 | Last, after semantic splits |
| P | Documentation | R63–R66 | R63 first: it unblocks reading the M9 plan |
| — | Small local fixes | R67 | With the nearest related task |

Order inside a stage is by priority. Stage K goes before stage O: moving folders first would mean editing the same long constructors twice.

<a id="r30-серверная-очистка-команды-ввода"></a>

### R30. Server sanitizes the input command

**P1 · S · Checked.**

`PlayerNetworkBridge.Move` passes the client command straight into the step ([PlayerNetworkBridge.cs](../../Assets/_Project/Code/Shared/Net/Bridges/PlayerNetworkBridge.cs):169–188). No code compares `InputCommand.ClaimedTick` with the server tick before the step. The step uses it as “now” for ability recharge, stamina regeneration block, phase ends, stagger exit, dodge end, and combat mode (`PlayerSimulationStep.cs`:83, 112, 116; `AbilityRules.cs`:175–198; `PlayerActionAdvancer`). Only hits and “from the future” instruction firing are bounded.

**Risk:** a modified client sends one command with a far-future tick: all charges return, stagger and recovery end, the stamina block clears. The next command may use a normal tick.

Second fact (Read): floats are read without a finite check (`InputCommandSerializer.cs`:54–90). NaN passes `MovementStep.ClampToUnitLength` and `CombatAimOrigin`, so a server position can become NaN and replicate. Pitch is clamped only by the client input source.

**Work:** one server-side sanitizer in `Shared/Net/Input`, called from the bridge only for remote commands, before `Step` and before `LastKnownInput.Remember`. Clamp `ClaimedTick` to `[serverTick − MAX_REWIND_TICKS, serverTick]`, require it to grow, replace non-finite floats with the last known look and a neutral move, clamp pitch, wrap yaw.

**Acceptance:** `CombatTimeAxisTests` cases for a future tick and a tick going back; a step with NaN in each float field leaves the state finite; honest client replay unchanged (prediction tests green).

**Related risk to check in the same task:** one-shot instructions fire on exact equality `phaseStart + DelayTicks == tick` (`PhaseDelayTriggerModule.cs`:65–70). If an honest client's claimed tick skips or repeats a server tick, the strike is lost or fires twice. Whether FishNet can produce this was not checked.

<a id="r31-сроки-сервера-на-оси-игрока"></a>

### R31. Server-set deadlines on the player's time axis

**P2 · M · Read; size of the effect not measured. Decide.**

The server writes player deadlines from the server tick (`ApplyStaggerRequestsSystem.cs`:31–44, `ApplyDamageSystem.cs`:128–141). The owner step compares them with `ClaimedTick`, which lags by latency. A 30-tick stagger lasts longer for a player with higher ping.

**Decide:** convert the deadline to the player's axis when it is set, or store a duration and compute the end in the owner step. Do after R30, which defines the trusted claimed tick.

<a id="r32-тик-переживает-исключение"></a>

### R32. A tick survives an exception

**P1 · S · Checked.**

`ECSRunner.Tick` calls `_root.Execute()` then `_root.Cleanup()` with no `try/finally` ([ECSRunner.cs](../../Assets/_Project/Code/Shared/EntitasCore/ECSRunner.cs):31–45). An exception in any system skips every cleanup system; damage, status, heal, effect, projectile, and zone requests stay for the next tick.

**Risk:** double damage, double statuses, repeated projectiles. What FishNet does with an exception in `OnPostTick` was not checked.

**Work:** `try { Execute } finally { Cleanup }`. **Decide** the failure policy: stop the session with a reason, or destroy all request entities and continue.

**Acceptance:** a test where one system throws and the next tick applies no request twice.

<a id="r33-приём-запросов-клиента-и-рукопожатие"></a>

### R33. Client request intake and handshake

**P1–P2 · M · Read.**

- The server has no handshake deadline: a connection that never sends `JoinRequestMessage` keeps its transport slot (`JoinGate.cs`:64, 74–88). Timeouts exist only on the client.
- No rate limit on client messages; `AppearanceRequestMessage` spam logs and answers each one (`AppearanceAuthority.cs`:90–99). String length is not bounded on read; `JoinGate.cs`:105 logs `BuildVersion` before any length check.
- The generator version is checked after the handshake, on the client, with a silent disconnect (`WorldSeedReceiver.cs`:33–49). The player sees `ConnectionLost` with no reason. This is a second compatibility path.
- `JoinRequester.cs`:94 sends `ProcessKey` to any server.
- The combat content hash skips creature-only action fields on purpose ([content-configs.md](../rules/content-configs.md)). `MovementSettings` and `MobSettings` are in no handshake hash; prediction depends on movement settings. Whether a test catches a new definition field missing from the hash was not checked.

**Work:** handshake deadline and an “already rejected” mark per connection; bounded strings in `JoinRequestMessageSerializer`; one thin server entry for client requests with flags “needs a player”, “limit per window”, “dev build only” (also closes the two debug-authority debts by a flag); generator version and a movement-settings hash inside `JoinRequestMessage` with a handshake version number as the first field; send `ProcessKey` only to the local address.

**Acceptance:** 36 silent connections do not block a real join; a generator mismatch shows its own reason in the menu; a test fails when a serialized definition field is neither hashed nor in an explicit skip list.

<a id="r34-явный-автомат-сессии"></a>

### R34. Explicit session state machine

**P2 · M · Read; the stuck state is a Risk.**

`SessionCoordinator` (376 lines) keeps session state in `_phase` plus four flags, with transitions as scattered `if (_phase != X) return`. `EndAsync` sets `Leaving` and awaits four steps without `try/finally` (lines 257–271); handlers call it through `.Forget()`. An exception during scene unload leaves `IsBusy` true until restart. `HostAsync` leaves `Starting` on cancellation. A dedicated server that fails before `Playing` only logs.

**Work:** one transition table; `finally` that always returns to Menu; one fatal-start path (error screen on the client, `Application.Quit(1)` on the server); a bounded wait in `TellClientsTheSessionClosedAsync`; move port search and the closing broadcast into `NetworkConnectionStarter`.

**Acceptance:** transition tests; a forced unload failure returns to the menu with a reason.

<a id="r35-атомарная-запись-профиля"></a>

### R35. Atomic profile write

**P1 · S · Checked.**

`PlayerProfileStore.Save` is `File.WriteAllText` over the file ([PlayerProfileStore.cs](../../Assets/_Project/Code/Client/Meta/Profile/PlayerProfileStore.cs):122–125). A read error returns null, a new profile gets a new `ProfileId`, and the file is overwritten (lines 66–113). The profile has no version field.

**Risk:** a crash during a write gives a new identity. After M12 the server treats the player as new.

**Work:** write to a temporary file and replace with a backup; on a read error try the backup and rename the broken file instead of overwriting; add a format version.

**Acceptance:** tests with a truncated file and with an empty file keep the old `ProfileId`.

<a id="r36-порядок-запросов-и-серверные-номера"></a>

### R36. Request order and server-issued ids

**P2 · M · Read.**

- `ApplyStatusRequestsSystem` (lines 14–33) iterates requests in group order. Stacks, reapply policy, and overflow drops depend on order, so which of two same-tick statuses survives is not stable. The same holds, with weaker effect, for heal, lifesteal, knockback, and stagger request systems.
- `UpdateBreathSystem.cs`:108 issues `NextBatchId` in group order, and `ApplyDamageSystem` sorts by that id.
- Projectiles use `creationIndex` for spawn order and inside the unpredicted prediction key sent over the network (`SpawnRequestedProjectilesSystem.cs`:37, 138, 171; `ProjectileParry.cs`:105). The rules allow this only for zone visuals.
- The `_byNetworkId` comparer is copied into more than 20 systems.

**Work:** one sorted request iteration base with the key (batch id, target `NetworkId`, effect id); one shared `NetworkId` comparer; `[Unique]` next-id counters for projectiles and zones, like `NextNetworkId`. The zone id also closes the “Zone order tie-break” item in [debts.md](debts.md).

**Acceptance:** tests with two same-tick statuses at the limit and two same-tick zones at one point give one fixed result across runs; recorded replication bytes unchanged.

<a id="r37-события-смерти-и-возрождения"></a>

### R37. Death and respawn as events; writer map for the action state

**P2 · M · Read. Decide.**

`RespawnDeadSystem` (lines 33–84) writes thirteen components of other features directly; `MarkDeadSystem` writes four. Each new per-life state must be remembered there; respawn does not touch `Breath`, `PendingImpulse`, or ability cooldowns, and the code does not say whether that is intended. `CombatActionState` has seven writers (`StaggerRules`, `ParryGuard`, `MarkDeadSystem`, `RespawnDeadSystem`, `MobAttackStarter`, `AdvanceMobActionsSystem`, `PlayerEntityStateCopier`); `CombatModeUntilTick` has two.

**Decide:** (a) `DiedEvent`/`RespawnedEvent` with each feature resetting its own state, and requests for interrupt and attack start with one owner system; or (b) keep direct writes and record the exception and the fixed order in decisions, as was done for health.

Also record, under either option, a table “predicted component → server writer → owner-step writer” and a test that no system writes an owner-predicted component outside that table.

<a id="r38-порядок-тика-проверяется"></a>

### R38. Tick order that is checked, not remembered

**P2 · S–M · Checked (triple add); Entitas behavior on repeat add is from memory.**

One `CharacterCapabilitiesFeature` instance is added to the root three times ([SimulationFeatureOrder.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/SimulationFeatureOrder.cs):29–55). This is intended and documented. The first cleanup, initialize, or reactive system added to that feature would run three times per tick with no error. No `*Feature.cs` has the `<remarks>` on order that [entitas-features.md](../rules/entitas-features.md) asks for. The server `NetworkSyncFeature` is outside the table, and so is the player step, which runs in the FishNet replicate callback before the ECS tick.

**Work:** a guard that a repeated feature holds only execute systems; table rows as (type, phase, reason); invariant tests such as “every `DamageRequest` source runs before `HealthFeature`” and “a feature with a cleanup system appears once”; state in the rule that the player step runs before the table.

**Acceptance:** the new tests fail when a request source is moved below its handler.

<a id="r39-один-путь-ближнего-удара"></a>

### R39. One path for a melee volume hit

**P2 · M · Read.**

Two paths judge a melee hit with different rules. `StrikeVolumeJudge` (katana): history-based life and invulnerability, weak-spot multiplier, one effect batch per target, action acceptance. `CombatTargetPicker` with `TargetsInVolumeTargetingModule` (all mobs, volume abilities): present-tick filter, no weak spot, one batch for all targets, side filter and target cap. A volume ability hitting a troll head gets no 1.5 multiplier.

Trap (Read, assets checked by the area pass): `CombatHistory.TryAcceptAction` rejects an action whose `RequestId` is not newer (lines 86–106). Only `PlayerActionStarter` writes `RequestId`; mobs always have 0. A creature strike built on `StrikeVolume` would hit once per mob lifetime. No such content exists today.

**Work:** one volume-hit function with parameters (sides, cap, batch per target, weak spot); both targeting types become its settings. Apply the replay check only to sources with input. **Decide** whether `RequestId` is still needed: the server already owns `ActionInstanceId`.

**Acceptance:** `KatanaHitPredictionTests` and combat tests green; a new test where a mob uses `StrikeVolume` twice and hits twice.

<a id="r40-одно-расписание-действия"></a>

### R40. One action schedule

**P2 · M · Read.**

`CombatActionStateMachine` records the next phase one tick early (lines 96–113), so every server reader must also compare `PhaseStartedAtTick`. `CombatActionTimeline` computes the same starts by a closed formula and “must match the state machine”. Some readers compare the start, some do not (`AdvanceMobActionsSystem.HasLandedHitBeforeFollowUp`). Zero is a special value in `PhaseEndsAtTick` and `ReadyAtTick`.

**Work:** one pure “phase of this action at tick T” from (definition, start tick, release tick, interruption); readers use it; `PhaseIndex` stays only for states outside the schedule.

**Acceptance:** existing phase tests green; a test that all readers agree on the phase on the transition tick.

<a id="r41-композиция-зависимостей"></a>

### R41. Dependency composition

**P1 by cost · L · Read; four area passes reported it independently.**

- Systems build collaborators by hand. `ProjectileFlight` is created with `new` in three systems that each take 19–24 parameters only for that. `FireActionInstructionsSystem` takes 22 parameters and builds `ActionTargetResolver` (11 dependencies), `StrikeVolumeJudge`, `ActionHitRecords`. `DecideMobBehaviourSystem` takes 13 and builds `MobTargetSelector` and `MobSituationReader`. The same objects are built twice in different systems (`ClearShotFinder`, `MobStrikeReachJudge`, `ThrowableBodyFinder`, `ZoneTargetFinder`, `CombatTargetPicker`).
- Presentation: about 50 stateless calculators pass through registry → view → pose → layers. `MobViewRegistry` takes 62 parameters, `HumanoidPose` 45; about 330 of the 731 lines of `MobView.cs` only receive and forward dependencies. `PlayerNetworkBridge` takes 15 to forward them.
- `SharedCalculatorsInstaller` has about 180 alphabetical bindings, including authoring-only creators and validators. Stateless structs are bound as `FromInstance(default(T))`, while code also calls `default(VoxelBox).IsSupported(...)` directly: two paths.
- `CreatureAssembler` receives the `DiContainer`.

**Work:** bind the composite objects themselves; a `HumanoidPoseFactory` and a prediction-runner factory in the container; installers per area next to their code; a separate authoring installer for Editor, tests, and the startup content check; drop the `Dependency` parameter suffix; replace `ICombatHistory history = null` with an explicit empty implementation.

**Acceptance:** a test that every feature and system resolves from the container; content hash and EditMode results unchanged; adding one calculator to a pose layer touches one file.

**Decide (linked):** the static rule for pure formulas, see the candidates table.

<a id="r42-хранилище-чанков-без-ложного-камня"></a>

### R42. Chunk store never writes false stone

**P1 · M · Checked.**

When no slot is free or a chunk has a 17th block type, `ChunkStore.StoreGenerated` logs an error and stores the chunk as uniform `Stone` ([ChunkStore.cs](../../Assets/_Project/Code/Shared/World/Chunks/ChunkStore.cs):102–119). The chunk counts as resident and is never retried. The pool is fixed at 3072 slots.

**Risk:** by calculation, about 12 spread-out players exhaust a dedicated server pool. After that the server collides with stone the client does not see. M14 biomes and M17 building can reach 17 types in one chunk.

**Work:** on failure leave the chunk non-resident and retry. **Decide:** slots allocated in pages on demand; an 8-bit fallback format for rare chunks (the current decision in [world.md](../decisions/world.md) rejects variable packing).

**Acceptance:** a test that exhaustion never yields a resident chunk with wrong blocks; a measured slot count for the target player number.

<a id="r43-запись-чанка-и-снимок-для-задач"></a>

### R43. One chunk record and a data snapshot for jobs

**P1 for M13 · L · Read.**

- Chunk state lives in six collections (`ChunkStages`, two `ChunkStore` maps, two `ChunkMeshRegistry` sets, `PathGraph` built set, three queues, `ChunkPathGraphPipeline._runningBuilds`). The `ChunkStage` enum covers only “busy with a job”.
- Bug by reading: a chunk abandoned during generation and wanted again before the job is collected is never queued again until some center crosses a chunk border (`ChunkGenerationPipeline.cs`:47–85, 147–150). The hole reads as stone and blocks the meshes of 26 neighbors. No test covers this path.
- The store may change only when no mesh or graph job runs (`WorldService.cs`:154–160). For M13 this ties the moment of a block edit to thread load instead of a simulation tick.
- Outer-ring chunks stay in the mesh and graph queues forever and are retried every frame; the real draw distance is radius minus one.
- The mesher does up to two hash lookups per block read; packing runs on the main thread without Burst.

**Work:** one `ChunkRecord` with Data/Mesh/Graph axes and a data version (“outdated” = versions differ); jobs read a copied snapshot of the chunk with a one-block border; uniformity, palette, packing, and the base chunk hash computed at the end of the generation job. A block edit then becomes “version + 1”.

**Acceptance:** lifecycle tests including abandon-then-want; three Play starts and stops with no undisposed native collection; frame time while streaming measured before and after.

<a id="r44-граница-загруженного-мира"></a>

### R44. Behavior at the edge of the loaded world

**P2 · M · Read; ranges estimated from settings. Decide.**

- A server projectile leaving the 2-chunk server radius hits `Stone`; the client wrapper treats a non-resident chunk as empty (`ChunkVoxelReader.cs`:27–28, `ProjectileVoxelWorld.cs`:21–28). Host and dedicated server behave differently.
- No “world around the body is ready” state gates player spawn or the start of prediction.
- Underground chunks beyond radius 3 are not meshed, judged by base noise. After M13 a deep shaft will show an unmeshed chunk.
- The rule text “the player cannot reach non-resident stone because the simulation radius is smaller than the visual radius” does not hold on a dedicated server; residency following the player is the real reason.

**Decide:** one projectile behavior at the residency edge for both sides; whether to gate body simulation on resident chunks.

<a id="r45-генерация-сид-и-один-путь-высоты"></a>

### R45. Generation: seed, one height path, Burst golden hash

**P2 · M–L · Checked (seed offset); the rest Read. Changes generator output: Decide, natural with M14.**

- The seed only shifts one noise field: `SeedOffset = Mix(seed) % 8192` is added to the coordinate ([TerrainShape.cs](../../Assets/_Project/Code/Shared/World/Generation/TerrainShape.cs):20–35). All worlds are one terrain shifted by up to 8191 blocks. The rule “do not add the seed to a coordinate” is met in letter only. `snoise` periodicity (about 74 thousand blocks at scale 1/256) is derived from its design, not measured.
- One height formula runs in Burst (generation job) and in managed code (`ChunkResidencyPolicy.cs`:80, `SpawnPointFinder.cs`:94, `MobSpawnPlacement.cs`:30). Strict float mode applies only in Burst.
- The golden hash test does not fix which path it checks: no `CompileSynchronously`, no Burst-against-managed comparison.
- `TestCourse` is woven into the main generation path.

**Work:** integer-lattice gradient noise with a hash of (seed, layer, cell); a column pass that outputs a height map used by generation, residency, and spawn; golden hash run both with and without Burst; `TestCourse` as a separate pass. Needs a `GENERATOR_VERSION` bump and a new golden hash.

<a id="r46-объект-мира-и-несколько-миров"></a>

### R46. World instance object and several worlds

**P2 · M now, L later · Read. Decide.**

`WorldService`, `ChunkStore`, `PathGraph`, and `WorldSeed` are bound as singles; `IWorld` arrives through constructors in 108 files. Instances are required before MVP by the root instructions and placed in M17 by the roadmap ([debts.md](debts.md)).

**Decide:** (a) an instance is a separate scene or process with its own container; or (b) a world id on the entity and a world registry, which changes movement, combat, and navigation signatures and costs more the later it starts. Under either option, group everything a world owns into one `WorldInstance` object now.

<a id="r47-недостижимая-цель-и-бюджет-поиска"></a>

### R47. Unreachable target and search budget

**P2 · M · Read; scenarios not run.**

- Packs and camps never give up on an unreachable enemy. In `Chase` and `FindWay` the transition to `WaitAttack` (no permission) stands above `FindWay`/`GiveUp`, and `WaitAttack` has no transition to `FindWay`. Permission is granted only within approach distance and lasts 90 ticks, so the 600 ticks in a row needed for `GiveUp` are never reached (`MobBehaviourDefaults.cs` ~592–665, `AssignPackAttackPermissionsSystem.cs`:152–178, 409–433). All camps are fixed packs.
- For ground mobs `PathFailure.NodeLimit` means both `Unreachable` and “arrived” at the end of a partial path (`MobSituationReader.cs` ~212–225, `GroundMobPathFollower.cs`:33–41). `ReturnHome.Exit` on arrival removes the shield and heals fully, so a mob can “arrive” halfway home. `ReturnHome` has no time-based exit.

**Work:** check reachability before the queue; count search time from a component stamp that survives state changes; split “reached the goal” from “cannot go further”; treat `NodeLimit` for ground mobs as unknown and continue; heal only near home; give `ReturnHome` a time fallback.

**Acceptance:** tests for a camp below a ledge beyond approach distance, a pack larger than its slots under a 3-block pillar, and a return home with a partial path.

<a id="r48-одна-боевая-цель-моба"></a>

### R48. One combat target per mob

**P2 · S–M · Read.**

Three places pick a mob's target by different rules: `MobTargetSelector.Choose`, `AssignPackAttackPermissionsSystem.TryFindTarget` (lines 435–476), and `RegisterPackTargetsSystem.TryFindAlert`. The attack queue can grant a slot for a different target than the one the mob chose; the slot then idles for up to 90 ticks. `AdvanceMobActionsSystem.cs`:150–158 cancels a windup by `MobTarget` instead of the action's own target.

**Work:** one “current combat target” calculation written by one system before the pack systems; the queue and the pack alert read it.

**Acceptance:** a two-player test: one player hits and hides, another stands in view; no slot stays unused.

<a id="r49-общие-переходы-и-тесты-ассетов"></a>

### R49. Shared transitions and asset tests for behavior graphs

**P2 · M · Read.**

- The behavior graph is a flat state machine. `ReturnHome when far from home` and `Idle when no target` are written by hand into five states; the troll phase change is pasted into every state by a loop. R47 is a direct result: the order of shared transitions cannot be set in one place.
- Tests build graphs from `MobBehaviourDefaults`; the game reads `Settings/Mobs/Behaviours/*.asset`, and the menu never overwrites existing assets. Inspector edits are untested; code edits do not reach the game.
- `[SerializeReference]` blocks have no `MovedFrom`. `MobBehaviourValidator` checks null conditions only at the top level; a null inside `AllConditionsData` silently answers false.
- About 20 public mutators (`With…`, `Apply…ForAuthoring`) on shared assets live in the runtime assembly.

**Work:** “transitions from any state” in `MobBehaviourDefinition` with per-state exclusions; a parameterized test over every behavior asset; recursive validation through a virtual `Validate` on each block; mutators moved to Editor builders. Add `MovedFrom` before any move of these classes (R62).

<a id="r50-масштаб-мобов"></a>

### R50. Mob scale

**P3 · M · Read; not measured. Start with a measurement.**

`AssignMobPacksSystem.JoinNeighbours` compares all wanderer pairs every tick; sight scans all capsule entities; five systems each sort all mobs by `NetworkId`; `PackMembers` is rebuilt twice per tick. Per-tick allocations: `foreach` over `IReadOnlyList` in `MobBrain.cs` ~88–91 and `CheckMobShotLinesSystem` (against [code-style.md](../rules/code-style.md)); `ToArray()` in `ParallelPathfinder.WaypointsAt` and `NoticeMobAttackersSystem.cs` ~96, ~150.

**Work after measuring above the accepted 40/12 budget:** pack membership every N ticks; one grid shared by packs and sight; one sorted mob list per tick; fixed-capacity buffers. The `foreach` fixes need no measurement.

<a id="r51-воспроизводимость-ии-и-подгрузка-мира"></a>

### R51. AI reproducibility and frame-driven streaming

**P3 · S–L · Read. Decide.**

The path graph and chunk residency appear when background jobs complete in frames, not ticks (`ChunkPathGraphPipeline.cs`:65–82). Routes, mob despawn, and spawn placement depend on them. `MobBehaviourDeterminismTests` run on a fully loaded world.

**Decide:** narrow the wording of constraint 10 to “reproducible for the same loading state”, or apply streaming results at a fixed tick point and record the ready tick.

<a id="r52-оружие-и-слоты-как-данные"></a>

### R52. Weapons and slots as data

**P2 · L · Read. Plan with M10; extends the “Held weapon, M10” item in [debts.md](debts.md).**

Not named in that debt: `ComboIndex` means the slot number for abilities (`abilities.At(action.ComboIndex)`); the owner step derives the playing definition from (ActionId, ComboIndex, loadout) while the server uses `DefinitionId`; `AbilityRules.cs`:27–109 has six switches over three slots; `KatanaHitPredictor.cs`:119 predicts only `CombatActionId.Katana`; `SynchronizeCombatFeedbackSystem.cs`:160–163 and `BridgeCombatContent.cs`:19–20 hard-code katana and bow. A third weapon touches at least eight places; a fourth slot about eight switches plus state, snapshot, and serializer.

**Work to plan:** the owner step reads the definition by `DefinitionId` from its catalog; the slot is its own field; slots are an indexed fixed buffer; “what can cancel this” and “predicted by the owner” are definition data; the hit predictor is named for the mechanism.

<a id="r53-реестр-частей-и-данные-рас"></a>

### R53. Part id registry, stable appearance keys, race data

**P1–P2 · M · Read; id numbers counted in the manifests. Decide. Before the lizardfolk upgrade and before M12.**

- Part ids are one byte, assigned by hand in three Python tables, with removed ids kept only in `removed` lists of `character_study_import.py`. After three races ids reach 139 of 255; one wolf fur marking used 10 ids. Combat ids already have a registry (`CombatIdRegistry`); parts do not: two paths.
- Saved appearance stores row indexes. Inserting or removing an option in the middle silently changes every saved look; nothing enforces append-only. This is the other side of “renumbering is safe” in [debts.md](debts.md).
- Race composition, palettes, and pivots live in the 720-line Python file. `RaceContentBuilder.SaveRace` overwrites the race asset on every build, so Inspector edits are lost. `ReadManifest` checks `hands` length but not `feet`.

**Decide:** widen ids to `ushort` or add a registry with names in the manifest; stable option keys in the profile or an append-only test against the committed manifest; split “geometry and color roles” (script) from “race composition and palettes” (asset the builder does not overwrite).

<a id="r54-пути-анимации-тел"></a>

### R54. Body animation paths

**P2 · L · Read.**

- A mob is a humanoid only if its catalog has a valid weapon (`MobView.cs`:489–539). An unarmed humanoid falls into the quadruped path with no climb, swim, fall, or stagger-seat pose.
- The composer is shared, but creature attacks use `CreatureBiteAnimation` (five numbers per phase) and write the body root `localPosition` past the composer (`MobAttackPoser`). A second quadruped attack cannot be expressed; bites do not open in the pose preview window.
- A new pose layer needs edits in about seven places; the full layer order is saved in nine assets and silently falls back to the default when incomplete; reset on death is a hand list.
- Player and mob frame orchestration differ; damage flash is duplicated (`CharacterActionPresentation.cs`:123–143, `MobView.cs`:712–729); `RefreshWeapon` runs twice per frame for the player; mobs have no hit stop.
- `HumanoidPose` caches layer order forever while `CreaturePose` rereads it each frame; the rule promises “edits apply on next Drive”.

**Work:** an explicit animation kind in the species; creature attacks on `PoseTrack` before the second quadruped attack; layers that declare their own reset and advance, with assets storing only differences from the default order; a shared combatant body (render parts, hit reaction, flash, rig smoothing) with three animators: player, humanoid mob, creature.

**Acceptance:** pose baseline tests unchanged; [visual] player, goblin, troll, wolf, bat.

<a id="r55-редакторные-рецепты-поз"></a>

### R55. One-time Editor pose recipes

**P3 · S · Read; drift of numbers not compared. Decide.**

About 1200 lines in `Editor/Mobs` (`TrollMoveTracks`, `TrollThrowTracks`, `TrollStrikeTrack`, `TrollRoarTrack`, `GoblinSpearTracks`, `GoblinCarriedTrack`, gait settings) run only when the asset is missing. After the first Inspector edit they no longer match the game but look like the source. Combat content already dropped production recipes ([content-configs.md](../rules/content-configs.md)).

**Decide:** delete them and keep the assets, or move them to tests as isolated data.

<a id="r56-ввод-через-действия"></a>

### R56. Input through actions

**P2 · M · Read. Before M9 step 9 (settings and rebinding).**

`DesktopKeyBindings` reads keys directly (`keyboard.wKey.isPressed`); no `InputActionAsset`; seven more places read `Keyboard.current`; mouse sensitivity is a constant; Back is only Esc. Risks by reading, not measured: jump is read only as held, so a press and release between two ticks is lost; `PressedInputBuffer` keeps one time stamp for all buttons; the click that recaptures the cursor may enter the buffer as an attack.

**Work:** an action asset with Gameplay, UI, and Debug maps; `DesktopKeyBindings` reads actions; Back is an action; rebinding saves as JSON overrides.

<a id="r57-навигация-интерфейса"></a>

### R57. UI navigation

**P3 · M · Read.**

Views reference each other directly (`EscapeMenuView` → `InviteFriendsView`, `CharacterEditorViewModel`; `ServerListView` → three other views). The editor opens through a view-model `IsOpen`, the rest through a view `Open()`: two paths. View models call `Application.Quit` and hold `CharacterStage` and `Contexts`. HUD (vitals, crosshair) uses IMGUI while menus use UI Toolkit. UI text is hard-coded in views and view models.

**Work:** a navigator with screen keys; view models receive interfaces (`ICharacterPreview`, `IAppExit`); plan HUD on UI Toolkit with M9 step 6.

<a id="r58-зоны-видимости"></a>

### R58. Interest management

**P2 · L · Checked in prefabs by the area pass; traffic not measured. Decide.**

`NetworkManager.prefab` has no observer conditions and the player prefab has no `NetworkObserver`. Combat visuals go through `ServerManager.Broadcast` to every client; [net-layer.md](../rules/net-layer.md) fixes this (“observer sets do not limit normal broadcasts”). Every client mirrors every mob in the world, and each moving mob sends a reliable RPC every tick.

**Decide after a traffic measurement** with the target player and mob counts: a distance or grid condition; one-time combat messages by observers or radius; catch-up of zones and resting arrows on entering range. Links to “Velocity traffic” in [debts.md](debts.md).

<a id="r59-контент-мобов-и-определений"></a>

### R59. Definitions that hold fields for one user only

**P3 · M · Read.**

`CombatActionDefinition` (311 lines) carries about 15 creature-only fields (five phase masks, spin, leap, follow-up, wall stagger) on every katana strike and ability. `MobSpeciesDefinition` (426 lines) has eight sections. `MobSituation` is a flat bag of about 30 fields built whole for every decision. A new mob mechanic touches six or seven places.

**Work:** a list of phase modifiers or a creature block on the action; nested serializable blocks on the species with `FormerlySerializedAs`; grouped `MobSituation` with lazy expensive parts. Asset migration needed: check every species and action asset.

<a id="r60-границы-модулей"></a>

### R60. Module boundaries inside Shared

**P2 · S guard, L split · Checked by `using` counts.**

All of Shared is one assembly, so its folders have no compiler boundary. Cycles: `Combat` ↔ `Gameplay/Features` (13 `using` lines one way, 431 the other); `World` ↔ `Navigation` (`WorldService.cs`, `ChunkPathGraphPipeline.cs`); `Navigation` → `Features/Movement` (four files); `EntitasCore` → `Net.Input` and `Characters` through `CommonComponents.cs`; `AI` ↔ `Features`. `InputCommand : IReplicateData` sits in `InputComponent`, so the predicted simulation depends on a FishNet interface; constraint 5 is not compiler-checked.

**Work, in steps:** (1) an architecture test banning `using` by folder, with today's exceptions listed; (2) remove the cycles: pure geometry (`VoxelBox`, voxel sweep, `LedgeFinder`, `WallFinder`, `WaterDepth`) to `Shared/World/Collision`; entity readers out of `Shared/Combat` and `Shared/AI`; a “chunk data consumer” interface in World implemented by Navigation; a pure intent struct in simulation with `InputCommand` as its network wrapper; (3) only then **Decide** an assembly split (simulation without FishNet and Addressables, network, content). The split costs Jenny, the codec generator, and hundreds of `using` lines.

Also **Decide:** a server-only feature table so a pure client does not create mob AI, spawn, packs, and pathfinding systems; split `GameplayAssets` (22 references) into shared, server, and client roots, which is the content split that lets a headless build exclude Client.

<a id="r61-крупные-классы"></a>

### R61. Large classes with several roles

**P3 · M each · Read.**

| Class | Lines | Roles to separate |
|---|---:|---|
| `MobView` | 731 | identity, late body assembly, animator choice, host smoothing, aim reading, held-body link, flash |
| `AssignPackAttackPermissionsSystem` | 498 | sync queues, expire permissions, grant turns; the cursor as a component on the pack entity removes about 80 lines |
| `PlayerClimbing` | 522 | by climb mode: grab, climb, transition, mantle |
| `GroundStepper` | 551 | gait switch and period calculation |
| `HumanoidPose` | 485 | layer factory, stance state, weapon refresh |
| `CharacterView` | 443 | half of the public members forward `PlayerPresentationReader` |
| `FireActionInstructionsSystem` | 327 | instruction schedule and instruction executor |
| `DecideMobBehaviourSystem` | 240 | deciding and applying the decision |
| `CharacterViewRegistry` + `MobViewRegistry` | 369 + 384 | one generic registry with an index by `NetworkId` and two factories |

Systems with `And` in the name (`RequestMobStatusesAndHealsSystem`, `HoldAndThrowBodiesSystem`) break the naming rule. Do R41 first: several of these shrink by half once dependencies are bound.

<a id="r62-папки"></a>

### R62. Folders

**P3 · M · Read. Last; pure moves with no code change, one commit per area.**

| Now | Proposal |
|---|---|
| `Features/Mob` (25 files in the root) | `Species`, `Factions`, `Validation`, `Actions`, `Creation` |
| `Features/Movement` (29) | `Climb`, `Glide`, `Swim`, `Spawn`; geometry leaves with R60 |
| `Features/MobBehaviour` (two features) | `Features/MobPerception` and `Features/MobBehaviour` |
| `Features/Spawn` | `Features/MobSpawn` |
| `Features/Health` (teams, parry, protection) | `Features/Teams`, `Features/Parry`; filters stay stages of `HealthFeature` |
| Mob combat inside `Features/CombatAction` | `Features/Mob/Combat` |
| Non-systems in `Features/Ability/Systems` | feature root |
| `Shared/Gameplay/PlayerSimulation` | `Movement` and `Combat` subfolders |
| `Shared/Navigation` (38 flat) | `Search`, `Ground`, `Flight`, `Graph`, `Settings` |
| `Shared/Net/Messages` (28) | `Session`, `World`, `Appearance`, `Combat`, `Debug` |
| `Shared/Net/Bridges` | only `NetworkBehaviour` types; the rest to `Prediction`, `Replication` |
| `Shared/World/Streaming` | `Residency`, `Pipeline`, `Buffers` |
| `Server/Features` (no feature inside) | rename, or hold the server feature table from R60 |
| `Presentation/Characters/Poses` (65) | `Composer`, `Tracks/Data`, `Tracks/Playback`, `Layers` |
| `Presentation/Characters/Locomotion` (42) | `Feet`, `Gait`, `Body`, `Settings` |
| `Presentation/Characters` (shared base + player + humanoid) | `Posing`, `Humanoids`, `Players`; camera files into `Camera` |
| `Client/UI/Screens` (infrastructure) | `UI/Common`; `Hud`, `Debug` groups; `Client/Input` without the `Features` level |
| `Editor/Mobs` (21 flat) | `Common`, `Goblin`, `Troll`, `Wolf`, `Winged` |
| `Tools/Vox` (three generator generations) | `races/` data, `study_import/` code, `legacy/` until removal |

Each move changes namespaces: update `using`, rule `paths`, both doc sets, and HTML pages. `[SerializeReference]` types need `MovedFrom` and a check of real assets. The voxel-world rule lists a `ChunkCache` path that does not exist.

<a id="r63-статус-и-размер-планов"></a>

### R63. One status file and readable plans

**P1 for agents · S–M · Checked (sizes). Decide.**

- [plan-m9.md](plan-m9.md) is 247 lines but 129 033 bytes; one line is 33 845 characters. A full read is required before milestone work and does not fit one read call.
- M9 status is written in six places: the root status paragraph, the plan header, the roadmap table and section, `milestones-done.md` lines 5 and 188, the site index, and agent memory. Three already disagree (“frogfolk is next” against “lizardfolk upgrade is next”; “M9 is next” in `milestones-done.md`).
- This file is about 154 KB and R01–R29 are accepted; the roadmap says a plan is deleted after acceptance.

**Decide:** a `docs/status.md` of 10–20 lines as the only status source; the M9 plan split into the plan (goal, agreed behavior, open steps) and a race art log read only for race work, with accepted steps 1–4 moved to `milestones-done.md`; this file cut to open items plus the candidates table.

<a id="r64-правила-требования-отдельно-от-справки"></a>

### R64. Rules: requirements apart from reference

**P2 · L · Checked (sizes, one stale number). Decide.**

Rules total 351 997 bytes. One edit under `Client/Presentation/Characters` loads about 134 KB (`character-presentation` 64 835, `combat-presentation` 48 680, plus bridge and style rules). Rules hold dated history and content numbers, against [documentation.md](../rules/documentation.md).

Stale facts found (33 claims checked, these failed):

- Goblin capsule height: rule and site say 1.32 m; `GoblinArcher.asset` and `GoblinSpearman.asset` have 1.53. Nearby goblin hitbox and scale numbers were not checked.
- `TypicalBox` in [character-presentation.md](../rules/character-presentation.md) and the site; removed from code.
- `MobBodyYaw`, `AddInLocalPose`, `AddTurnInBoneAxes`, `EmptyLeading`, `WithoutHandRoleTargets`, `TorsoLayers`, `ShatterCubeMover`, `SwimDown`, `GoblinPosePreviewStand`: absent from code.
- `WHEEL_NOTCH = 120` in [debts.md](debts.md): the constant is `WHEEL_UNITS_PER_NOTCH`.
- Root layout: `Client/Features/<Name>` holds only `Input`; the Shared list omits `AI`, `Navigation`, `Infrastructure`, `Inspector`, `Diagnostics`.
- [concept.md](concept.md) says one scene; there are three. `milestones-done.md` says numbers live in `CombatCatalogDefaults`, which is test-only.

**Work:** fix the stale facts now (S). **Decide** the larger change: each rule keeps contracts, owners, bans, and order with no dates and about 12 KB at most; implementation description and content numbers move to a reference file opened by link or are replaced by a pointer to the asset; overlapping `paths` are separated. Missing rules: tests; session, handshake, and profile (today only in the M9 plan, which will be deleted).

<a id="r65-проверки-документации-и-зеркала"></a>

### R65. Documentation checks, mirrors, hooks

**P2 · M · Checked (script, one hook matcher). Decide the mirror option.**

- `check-agent-docs.ps1` compares mirror text and file existence only. It drops `#anchor` before checking; anchors of 892 links are unchecked, and numbered anchors such as `сделать-1` shift when a section is inserted.
- Not checked: that a rule `paths` glob matches any file, that named classes exist, line and file size, dates in rules.
- The two agent doc sets are a hand-made byte copy of about 1 MB. The normalization hides references to the other agent's folder: one set's style log calls scripts that exist only in the other set's tools. The character-art skill has no pair.
- One reminder hook matches only `Bash`, while the session's main shell is PowerShell. “Live code-documentation hooks” is still open in [debts.md](debts.md).
- Evidence referenced in plans and debts lives under ignored `Logs/` and exists on one machine only.

**Work:** add checks for anchors, globs, backticked identifiers (with an allow list), size limits, and dates in rules. **Decide:** generate one doc set from the other with a script, or keep hand copies. Add PowerShell to the hook matcher and verify hooks live.

<a id="r66-противоречия-для-решения-пользователем"></a>

### R66. Contradictions for the user to resolve

**P1–P2 · S each · Checked as text. Decide each; then write one decision and remove the other mentions.**

| Topic | Texts that disagree |
|---|---|
| Race effect | Decisions and the M9 plan: “appearance only”. Concept: race limits class, wolf beastfolk hold no weapons. MVP content is one class with two weapons |
| Milestone order | M12 saves list chunk deltas (M13) and chests and checkpoints (M15); levels and inventory from M10–M11 live only in RAM until M12 |
| Instances | Required before MVP in root instructions; M17 in the roadmap; five places record the conflict |
| Stamina | Roadmap: “only for dodging”. Concept and movement rule: also climbing |
| Player count | Root: about 100 overall, tens per session. Roadmap: 2–4. Code: default 8, maximum 32. Boss health scaling by group size is open while the boss is accepted |
| Dedicated server | Roadmap excludes a production dedicated server; M9 final acceptance runs on a dedicated server |
| M9 scope | Ten steps; an unplanned upgrade of all races runs inside step 5; party and PvP (step 7) stand before MVP but are not MVP content |
| Open designs without a milestone | Sacrifice as a mechanic, beastfolk transformation: “design with the classes work”, which has no milestone number |

<a id="r67-малые-локальные-правки"></a>

### R67. Small local fixes

**P3 · S each · Read unless marked.**

- `WorldSeedMessageTests.cs`:14 uses `GENERATOR_VERSION = 7`; the code constant is 8 (Checked).
- `simulationTick` is stored as `int` and cast to `uint` in 64 of 65 reads.
- `AdvanceSimulationTickSystem` has an optional clock; a lost binding silently starts a private time axis. Make it required.
- Linear lookups on hot paths: `CombatCatalogData` by id (lines 129–133, 166–170), `MobSettings.SpeciesById`, views by `NetworkId` in both registries, `ActionHitRecords.WasHit`.
- `SynchronizeCombatFeedbackSystem` sends through `NetworkManager` itself while the other sync systems use `ICombatVisualSender`: two send paths.
- `AppearanceSetSerializer.cs` lies in `Bridges` and holds a message serializer.
- `EntityReplicator.ApplyOrKeep` buffers packets before the mirror exists with no bound.
- `SendLastingCombatVisualsToNewPlayersSystem` collects and sorts every tick with no new players.
- `PredictedProjectileBuilder.cs`:58–73 predicts only the first firing tick of an action.
- Server frame rate cap is 500 at a 30 Hz simulation.
- `MobView.Update` resets the stagger pose of a dead creature every frame, through a `foreach` over an interface list.
- `MobFactory` and `PlayerFactory` validate content in constructors; move to an explicit step before network start.
- `ChunkStore._paletteSizes` is written and never read; `ChunkStages.Of` throws on a missing record.
- `RemeshNeighboursOf` queues without a duplicate check, past the priority order.
- `ParallelPathfinder.Find` allocates an array per call.
- `StageCharacter.cs`:72–76 loses tick precision after hours; `MouseLook.Yaw` grows without wrapping.
- `CharacterEditorViewModel.Done` waits for the server answer with no timeout.
- `SpawnWorldMobsSystem.cs`:325 ties the random key to `GetHashCode`; `MobBehaviourState.StateIndex` is an index, and M12 saves need a state key.
- Broken indents after the mass static migration: `CombatActionState.cs`, `CombatPoseTime.cs`, `ActionFiring.cs`, `CombatTargetPicker.CompareTargets`.

<a id="что-аудит-подтвердил"></a>

### What this audit confirmed

- No `UnityEngine.Random`, gameplay `Time.deltaTime`, LINQ, or `GetEntities()` without a buffer in simulation; FishNet in Shared appears only under `Shared/Net`, apart from the `InputCommand` case in R60.
- Pairwise and shared-resource systems sort by `NetworkId`; `ApplyDamageSystem` uses a stable composite key and rereads the target.
- `CombatHistory` is bounded: 32 frames for a 15-tick window, future and too-old ticks rejected, cleanup on entity destruction.
- The replicator sends byte-compared changes, a full set to late observers, and derives owner-skipped components from the state copier.
- Generation jobs use strict float mode with no banned functions; disposal order completes jobs before the store is released; negative coordinates and the voxel index are correct.
- Movement substeps and axis order match [movement.md](../rules/movement.md). Reconcile restores server state and replays input, so `math.normalize` and trigonometry in movement cause no false rollbacks.
- One writer per mob component matches the owner table in [mob-behaviour.md](../rules/mob-behaviour.md); A* open list, path queue order, and random keys are sound.
- `PoseComposer` is one path for player, humanoid mobs, wolf, bat, and the Editor stand; pose time comes from ticks in one place per frame; view subscriptions are removed in pairs.
- Both documentation check scripts pass; the pitfalls files keep the symptom → cause → action form.

Not covered by any pass: projectile flight and parry bodies, zones, statuses and stats, `CombatHitQuery` float geometry, client hit prediction against the server, flight navigation search, `PathGraphBuildJob`, climbing and gliding bodies, most menu screens, UXML and USS, chunk and water shaders, and the full HTML pages.

<a id="кандидаты-на-пересмотр-принятых-решений"></a>

## Candidates for revisiting accepted decisions

These are alternatives for discussion, not approved migrations. No new libraries are proposed. If an option changes a required constraint, agree on that decision/rule change with the user first.

| Decision | Current benefit / observed cost | Alternative: pros and cons | When to choose |
|---|---|---|---|
| Shared combines model, bridges, and loaders | Few asmdefs, simple Jenny; Shared.asmdef references FishNet/Zenject/Addressables, so the compiler does not protect simulation internals | First an architecture test banning dependencies by folder. Then Model/Simulation + adapters: stronger boundaries and headless composition; cost: Jenny/reference cycles and namespace/assembly migration | A guard helps now; split assemblies when growth or a real adapter-exclusion task needs it |
| Replication through runtime reflection | Replaced by a source generator on 2026-10-10 (R29, stage 2). One [Replicated] for a new field; GetValue/SetValue, boxing, and AllocHGlobal fixed buffers in the hot path | Direct generated codecs: faster, testable schema; cost: another generator/diagnostics. Small step: schema fingerprint handshake. Stable wire IDs are needed only to support different versions | After CPU/GC measurement, an IL2CPP/stripping issue, or a mismatched-build requirement |
| uint/ushort without typed wrappers | Simple for ECS/serializers; names cannot prevent tick/NetworkId/ObjectId mixups at compile time | Narrow NetworkId/SimulationTick wrappers on external APIs with explicit conversions: boundary safety; cost: mapping/serializer/hash. Wrapping the whole project costs more | A new proven mixup bug or regularly costly reviews; do not cancel the current choice automatically |
| Direct Transform writes and capture/restore in each pose layer | Simple authoring/geometry checks; duplicate snapshots and hidden order dependencies | BonePoseBuffer: one base → ordered layers → one bone write, easier overlaps; cost: world/local/fitted-torso migration and risk to the accepted look | R18 first; a full buffer when M8 needs complex overlapping poses |
| Separate player/humanoid-mob code | Preserves networking/appearance/aim differences; shared pose changes need two fixes | Shared pose executor + adapters: local fixes and new humanoids; cost: explicitly model camera-aim/server-aim differences | Before the next armed humanoid; do not unify all network data |
| One PathSearchJob for several modes | Shared A*/pool/budget; mode branches and extra state | Specialized unmanaged modes + shared core: easier mode changes; cost: Burst specialization and risk of copying A* | A new mode or real maintenance difficulty; keep current A* |
| Manual switches for combat types | Clear dispatch; configs stay data; adding a type needs several edits | Typed handlers/descriptor registry + coverage tests: local support; cost: indirection/infrastructure and explicit order | Coverage tests first; registry for a series of new mechanics |
| All projectiles of an action emit on one tick | Simple prediction keys/ordinal/dedup; data cannot express a multi-tick channel/burst | Include instruction and trigger ordinals in the key: more content without special cases; cost: protocol/confirmation/reconcile | Only for a specific action the model cannot express. The validator checks this limit now; the existing builder is not considered a bug |
| Combat balance source | On 2026-10-15 the user chose working SOs, a manual catalog, and permanent ID reservation; the R24 migration was implemented and accepted on 2026-10-16 | Code recipes remain test data only, with no separate seed/rebuild path. Cost: validate references, catalog, and registry before builds | Migration criteria are in R24; do not revisit this choice automatically |
| One mutating owner per state | Explicit ownership; current Health/Movement pipelines naturally have sequential writers | One orchestrator with pure stages follows the rule but may become a new god class. Alternative: ownership by role/phase with documented transitions — less centralization, weaker local guarantees | R06 and writer map first. Agree on weakening the rule separately; do not hide it in a refactor |
| Per-frame renderer searches | Includes any late child automatically; repeated traversal and different effect sets | Parts revision: one explicit composition and caches; cost: every assembler must register parts | After CPU measurement or as dynamic equipment grows |
| Static only with a concrete reason (2026-10-24) | Explicit collaborators and no hidden globals; cost: calls such as `default(VoxelBox).IsSupported(...)` that are static in substance, about 180 container bindings of stateless objects, and constructors with 20–60 parameters (R41) | Allow `static` for pure formulas with no state and no collaborators: shorter constructors and one call form; cost: the rule needs a per-case judgment again | With R41; until then the current rule stands |
| Every number gets a name | Tuning numbers are findable; cost: constants such as `ON = 1f`, `HALF = 0.5f`, and several names for one value in a file | Allow literals 0, 1, 0.5, 2 and a side sign; keep names for tuning values: less noise; cost: a judgment line in the rule | At the next style-rule edit |
| Seed hashed, then added to the noise coordinate | Simple, uses stock `snoise`; cost: every world is one terrain shifted by up to 8191 blocks, and the field repeats (R45) | Integer-lattice noise hashed with seed, layer, and cell: independent worlds and layers; cost: new generator version and golden hash | With M14, which needs independent noise layers anyway |
| Fixed slot pool and 4-bit palette only | Fixed memory and one read path; cost: an exhausted pool or a 17th block type turns a chunk into stone (R42) | Paged slots and an 8-bit fallback for rare chunks: no false data; cost: a second read path | Before the player count grows or M14/M17 add block types |
| Saved appearance stores row indexes | Part ids can be renumbered freely; cost: inserting or removing an option changes saved looks (R53) | Stable option keys, or an append-only test on the manifest: safe saves; cost: profile format change | Before M12 |
| Flat mob behavior graph | Simple blocks and authoring; cost: shared transitions copied into every state, order cannot be set in one place (R47, R49) | Transitions from any state, or one super-state level: one place for shared rules; cost: migrate four behavior assets | Before the next mob species or behavior |
| Combat visuals broadcast to every client, no observer conditions | No visibility bugs, simple catch-up; cost: traffic and mirrors grow as players × all mobs (R58) | Distance or grid observers and messages by range: bounded traffic; cost: catch-up on entering range, harder testing | After a traffic measurement at target counts |
| Rules hold implementation reference and content numbers | One file answers everything for an area; cost: 85–135 KB loaded per edit, stale numbers (R64) | Requirements in rules, description in a reference file, numbers by pointer to the asset: smaller context; cost: a large one-time split and a risk of losing a requirement | Decide with R63–R65 |
| Persistence (M12) after loot and progression | Formats settle before they are saved; cost: characters reset with the host through M10–M11, and M12 lists data from M13 and M15 (R66) | A minimal versioned character save before M10: real persistence in playtests; cost: an early format to migrate | Before planning M10 |

<a id="что-сохранять-и-чего-не-раздувать"></a>

## What to keep and what not to expand

Keep server authority/30 Hz, one PlayerSimulationStep for server/replay, separate movement/hit shapes, procedural animation, shared CreatureRigDefinition/Binder/View, client foot state, component replication, and separate combat events. Possible boundary changes do not require replacing this foundation.

No confirmed UnityEngine.Random/System.Random, gameplay Time.deltaTime, R3, or direct FishNet API was found in the reviewed simulation. Frame deltaTime and exponential smoothing are allowed in presentation; do not report them as generator determinism violations. Do not generalize small Mathematics type drawers or species geometry recipes just for two matching lines.

WorldService is already split into pipelines; Randomness is small and consistent; Input follows the accepted MouseLook/DesktopKeyBindings/DesktopInputSource split. Do not add a universal event bus, service locator, base Controller, factory for all combatants with dozens of flags, or managed Strategy inside Burst.

Shared HLSL lighting calculations for opaque/water may be extracted when editing lighting. Keep separate blend/depth/cull queues. A separate architecture epic is not justified.

<a id="известные-долги--не-новые-находки"></a>

## Known debts are not new findings

[debts.md](debts.md) remains the source for open work: early charges, parry-window start, projectile child key, hit/land events, IL2CPP fixed buffers, reserialization reflection, Velocity traffic, CombatDebugAuthority, Transform registry symptom, chunk hash fallback, nav graph remainder, mob breath, camp persistence, CDN, and other recorded topics.

This plan does not close them or move M13/M14/M15 dates on its own. Small related checks may join the relevant task; define new scope and behavior changes separately. Instance timing remains an MVP-boundary question.

<a id="как-выполнять-принятый-этап"></a>

## How to execute an accepted stage

Each task must end with a separately verifiable result and a small diff. First state the contract to preserve, find external calls/serialization, and choose needed regression cases. For arithmetic/locomotion, preserve calculation order and compare before/after output. Do not mix a bug fix with moving methods.

Component changes: compilation → Jenny → compilation; never edit Generated by hand. SerializeReference, namespace, and Unity type changes need asset/.meta migration and real-content checks. Network prefab/contract changes need reserialization and a build; Editor checks alone are not enough.

**[auto] after implementation:** compile, relevant existing and needed regression tests; integration smoke after composition changes; client/headless builds for affected contracts; the same CPU/GC scenario for optimizations. Do not repeat broad checks without new changes/risks.

**[visual] needs user checks:** gait near steps/walls/slopes, climb/swim/glide/stagger transitions, player/goblin poses, camera/control feel. Use temporary test values for short windows and long waits, recording “normal → test”. Restore them before commit after acceptance.

With each implemented architecture task, update rules/decisions only within their roles, both doc copies, and relevant Documentation pages. The user closes milestones. R01, R02, R04, R05, and R06 are accepted; discuss other items before implementation. R30–R67 come from the 2026-11-12 audit and are proposed, not agreed.
