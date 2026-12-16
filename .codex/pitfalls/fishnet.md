---
paths: ["**/Net/**/*.cs", "**/*Bridge.cs", "**/*Launcher.cs", "**/*.prefab", "**/*Installer.cs"]
---

# FishNet

<a id="zenject-не-находит-networkmanager-в-иерархии"></a>

## Zenject cannot find NetworkManager in the hierarchy

The manager's Awake (DefaultExecutionOrder(short.MinValue)) runs before SceneContext and moves it to the DontDestroyOnLoad scene. Bind through `FromMethod(_ => InstanceFinder.NetworkManager).AsSingle()`, not FromComponentInHierarchy. Do not remove DontDestroyOnLoad to fix binding.

<a id="addressables-префаб-ломает-спавн-только-в-билде"></a>

## Addressables prefab breaks spawn only in a build

Expected to be initialized / unset PrefabId / get_IsOwner NullReference: the bundle contains a copy missing from the FishNet collection. The server uses NetworkManager.SpawnablePrefabs; keep the network asset outside Addressables. Editor checks do not catch this duplicate.

<a id="скриптовая-правка-префаба-ломает-спавн"></a>

## Scripted prefab edits break spawn

PrefabUtility does not populate FishNet's internal PrefabId/NetworkBehaviour/WasActive data. After edits: Reserialize NetworkObjects, **Run Task**, rebuild. ExecuteMenuItem opens the window; it does not run the task. Programmatic equivalent: [unity-editor.md](unity-editor.md).

<a id="двойное-сглаживание-дёргает-графику"></a>

## Double smoothing causes visual jitter

NetworkTransform and an extra tick smoother conflict. Historical measurement: 22% stationary frames, 6.2±5.7 m/s; without the second layer: 0%, 6.0±0.01. The old TickSmoothingSwitch was removed.

Current rule: NetworkObject smooths the owner's graphics; NetworkTransform smooths client observers. Separate RigSmoothing is only for a remote player on the host. Do not add a second layer to the owner or a normal client.

<a id="invalidprogramexception-на-первом-replicate"></a>

## InvalidProgramException on the first replicate

The FishNet comparer expects bool from ==; Mathematics returns bool2/bool3. Write a static `[CustomComparer]` (FishNet.CodeGenerating): two parameters of the same type, bool result, component-wise comparison. InputCommandSerializer/PlayerReconcileSnapshotSerializer already have these. Check the comparer before runtime when adding a Mathematics type to prediction data.

<a id="собственный-меш-дрожит-prediction-сходится"></a>

## Owner mesh jitters while prediction converges

The smoother captured the root during replicate; Transform moved later in OnPostTick. Historical measurement: 58 direction changes/s, 69 cm deviation. Write Transform **inside Replicate/Reconcile after the calculation**, not in a later pass.

<a id="корень-чужого-едет-меш-стоит"></a>

## Remote root moves while its mesh stays still

Detach Graphical Object with State Forwarding disabled detaches graphics from NetworkTransform. The project keeps the Rig attached and uses NetworkTransform for observers; remote input is not forwarded. Either deliberately enable both forwarding/detach, or keep the current setup.

<a id="стрела-владельца-есть-серверной-нет"></a>

## Owner arrow exists, server arrow does not

The old PhaseStartedAtTick==ECS tick check missed a short Release from another time axis. **The historical input.Tick comparison workaround has been replaced.** Current emission uses ActionTriggerClock from the definition and ClaimedTick on the shared tick axis: [architecture.md](../decisions/architecture.md). The regression must use different LocalTick/ClaimedTick values.

<a id="хост-и-клиент-по-разному-видят-боевой-режим"></a>

## Host and client disagree on combat mode

LocalTick is not synchronized: after a minute, the client started 1800 ticks behind. On 2026-10-02, the old ready-made _isInCombatMode SyncVar was replaced: the mirror receives CombatModeUntilTick and compares it with the shared TimeManager.Tick. Tradeoff: an observer exits the mode about half a ping early.

isPredictedMovement on every server player does not mean “mine”. Ownership is IsOwner.

<a id="удары-клиента-отвергаются-tooold"></a>

## Client strikes are rejected as TooOld

History used the runner's time axis; ClaimedTick was local, and server LocalTickToTick is an identity conversion. Since 2026-08-29, the shared Tick comes from ISimulationClock. **The owner converts it before sending.** InputCommand.Tick is internal and must not be restamped. CombatTimeAxisTests catches axis mismatches. If a deadline never expires or an action silently fails to arrive, check both axes first.

<a id="клиент-соединяется-и-сразу-выходит"></a>

## Client connects and immediately disconnects

`JoinGate` rejects a client whose build version, replication schema, or combat content hash differs; the menu shows the reason and the host log has `[JoinGate] ... rejected`. Check Builds/client.log first. After changing CombatCatalog/simulation content, rebuild the client for an Editor-host/build-client pair. Cosmetic catalogs are not part of the hash.

<a id="поле-чистого-шага-не-переживает-тик"></a>

## Pure-step field does not survive a tick

PlayerEntityStateCopier reads components again every tick. A field present only in PlayerSimulationState/reconcile resets to zero. Full chain: component → Read → Write → snapshot serializer. Pure-step tests without the bridge miss this loss; search for every use of the field name. `PlayerPredictionSchemaTests` now catches a field missing from the copier, serializer, or comparer.

<a id="копия-movement-затирает-запись"></a>

## Movement copy overwrites a state write

Step code copies `MovementState movement = state.Movement`, changes the copy, and ends with `state.Movement = movement`. A write to `state.Movement.X` in between (for example `PendingImpulse`) is lost, and the old value returns. Inside such a block, read and write only the local copy.

<a id="после-боя-персонаж-довернулся-на-z"></a>

## Character turns to +Z after combat

FishNet calls Replicate without a new command; zero Yaw turns the body during combat. WithKnownLook/LastKnownInput supplies the previous look. **Movement/buttons are cleared**, so the player does not keep running.

<a id="пропущенная-команда-оживила-сроки"></a>

## A missing command revived deadlines

FishNet sets only the local Owner.ReplicateTick; the constructor replaced zero ClaimedTick with Tick. LastKnownInput.Remember stores the axis offset; Filled restores the shared tick and look. The reverse test got 15 instead of 4015. Handle a missing command separately for each field read; do not fill everything with zeros.

<a id="однотиковая-active-не-дала-эффект"></a>

## A one-tick Active phase produced no effect

Advance at the end of the step set the phase for T+1, then switched it to Recovery on T+1. The current-Active check never saw an active tick. Compute the trigger from the definition: historically ActionStartedAtTick+max(1,WindupTicks), now ActionTriggerClock.

The test must run the real PlayerSimulationStep and transfer state as the bridge does. Manually setting Active hid the bug. Regression: Ability_WithSingleTickActivePhase_EmitsItsEffectsExactlyOnce.

<a id="чужой-игрок-на-хосте-идёт-ступеньками"></a>

## Remote player moves in steps on the host

NetworkTransform only reads on the server. Without State Forwarding, the prediction smoother refuses to run if the host is not the controller. Feet derive speed per frame and restart the gait.

HumanoidPose.SmoothRig enables RigSmoothing through NeedsOwnSmoothing (`IsServerStarted && !IsOwner`). Enabling it for the client/owner adds a second interpolator.

<a id="клик-до-спавна-стал-первым-ударом"></a>

## A click before spawn became the first strike

DesktopInputSource buffers pressed events; the consumer bridge appeared later. PressedInputBuffer limits their lifetime to **three ticks**. Any event buffer with a late consumer needs an expiry.

<a id="objectid-принят-за-networkid"></a>

## ObjectId was mistaken for NetworkId

These are different ID spaces; an accidental match sent damage to the wrong entity. Use only the server NetworkIdAllocator; pass EntityReplicator._networkId before spawn (formerly a PlayerNetworkBridge field). A mirror must not derive the ID from ObjectId/ClientId/creationIndex. Never assign zero to a mirror: two zeros break the context's primary index.

<a id="хост-показал-попадание-вместе-с-парированием"></a>

## Host showed a hit together with a parry

The server consumed the window before host frame cosmetics ran. `ParryWindowRules.IsStrikeParried` checks the window **or ParryCaughtAtTick==strike tick**, both from components/the replicator. UntilTick alone is not enough after the event. Found on 2026-09-29; the remote client predicted before closure and did not reproduce it.

<a id="цифра-попадания-есть-полоски-здоровья-нет"></a>

## Hit number appears without a health bar

`KatanaHitPredictor` checked the movement capsule; the server checked `BodyHitbox`. A slash above a bat gave a false number/flash; a strike outside the movement capsule (wolf muzzle) was not predicted. Cosmetics also build `BodyHitbox` zones from the mirror with the body heading. `LastDamagedTick` and the health bar remain server-confirmed. Regressions: `KatanaHitPredictionTests`. A number does not prove health was reduced.

<a id="хост-пишет-порт-занят-хотя-порт-свободен"></a>

## Host says the port is busy though it is free

**Symptom:** starting a host (or joining) ends with a start failure; before the fix the menu said "The server could not start. Is the port already in use?". Editor.log has `[B]Bind exception ... SocketException` (10055, WSAENOBUFS), then `InvalidOperationException: Client is not running`. **Cause:** another program used up all dynamic UDP ports (seen with an MSI Center leak). The Tugboat client binds port 0, `NetManager.Start()` returns false, Tugboat ignores it and `Connect` throws. The menu now shows `LocalConnectionFailed`. **Check:** PowerShell `(Get-NetUDPEndpoint).Count` against the dynamic range (`netsh int ipv4 show dynamicport udp`, 16384 by default); find the owner with `Get-NetUDPEndpoint | Group-Object OwningProcess | Sort-Object Count -Descending | Select-Object -First 5` and `Get-Process -Id <pid>`. **Fix:** restart or remove the leaking program (or reboot); the game code needs no change.

<a id="поздний-replicate-после-пустого-тика"></a>

## A late replicate runs after a default (filled) one

**Symptom:** after one starved server tick the server ran one more player step than the client sent commands; server claimed ticks drifted one ahead of the owner, or repeated. **Cause:** with an empty queue FishNet runs `ReplicateDefaultData` (`NetworkBehaviour.Prediction.cs`, `Replicate_NonAuthoritative`) and still queues the late real command, which runs on a later tick; nothing drops it. With `DropExcessiveReplicates` on, the server runs one replicate per tick and the backlog shrinks only on overflow (`MaximumServerReplicates`), so it never catches up. **Fix:** `DropExcessiveReplicates` is off in `NetworkManager.prefab`, so FishNet runs a second queued replicate when the backlog is over `StateInterpolation`; `RemoteStepInputPicker` steps the player once per server tick, absorbs stale and extra commands (their presses carry into the next step), and the server claim grows by one per step.
