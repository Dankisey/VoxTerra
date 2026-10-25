---
paths: ["**/Net/**", "**/Replication/**", "**/*Bridge.cs", "**/*Replicat*.cs", "**/*Components.cs", "**/*Component.cs", "**/EntryPoint/Session/**", "**/NetworkSimulationClock.cs", "**/ClientEntityMirror.cs", "Assets/_Project/Prefabs/**", "Assets/DefaultPrefabObjects.asset", "Tools/ReplicationGenerator/**", "Assets/_Project/Code/Client/Features/Input/**"]
---

<a id="сетевой-слой"></a>

# Network layer

- Reflected projectiles send `ProjectileVisualMessage.StartsAtContact` from server `ProjectileReflected`, so the client starts the arc at contact. Normal shots retain a cosmetic start at the visible hand. The high prediction-key bit does not select this behavior.

Pitfalls: `.claude/pitfalls/fishnet.md`. Decisions: `.claude/decisions/architecture.md` and `.claude/decisions/combat.md`.

<a id="граница-и-размещение"></a>

## Boundary and layout

- Packet contracts and ECS components do not depend on each other. Bridges and sync code transfer data between them.
- `Shared/Net/` is shared by client and server: `Messages` (each one-time message beside its serializer), `Input` (input command and last known input), `Prediction` (state copier, reconcile snapshot, `PlayerPredictionRunner`, predicted projectiles), `Bridges` (network prefab bridges and serializers for synchronized fields), `Launch` (launch mode and arguments), `Session` (join rejections, nickname and profile id rules, build version, session limits), `Replication`. Bridge types exist on both client and server.
- `Server/Net/`: network object registry, spawning, one-time message sending; `Session/`: `JoinAuthenticator`, `JoinGate`, `JoinJudge`, connected players, server session settings. `Client/Net/`: mirror, owner lookup, client receivers, `JoinRequester`.
- `EntryPoint/`: tick source; `Session/`: `SessionCoordinator`, scene loaders, `NetworkManagerLoader`, `NetworkConnectionStarter`.
- The NetworkManager is an addressable prefab (`prefabs/network-manager`, with `JoinAuthenticator`) created once for the app by `NetworkManagerLoader`. After content is ready, `ContentStartup` reads launch arguments and hands them to `SessionCoordinator`. Without a mode the desktop opens the Menu scene. The first `-host` / `-connect [address]` (default 127.0.0.1) starts a session through the same coordinator as the menu; `-port`, `-seed`, `-maxplayers` set session values. Dedicated Server only serves and rejects client modes.
- Every role loads Gameplay before networking starts, so session services answer the handshake. `NetworkConnectionStarter` waits for transport results: a start call only queues the request, and the host client starts after the server is `Started`. `SessionCoordinator` ends a session in one path: the host broadcasts `SessionClosedMessage`, both transport sides stop, Gameplay unloads, and the menu shows the reason. A new session starts only from the menu, after both sides are `Stopped`. A failure while starting returns to the menu with `StartFailed`.
- Join handshake: on client `Started`, `JoinRequester` sends `JoinRequestMessage` (build version, replication schema fingerprint, combat content hash, profile id, nickname). Server `JoinGate` (broadcast registered with `requireAuthentication: false`) judges it through `JoinJudge` in a fixed order: build → schema → content → profile → nickname → already online → full. Accept calls `JoinAuthenticator.Accept`; FishNet then loads start scenes, and seed broadcast and spawn run as before. Reject sends `JoinRejectedMessage` before the disconnect; the client keeps the reason in `SessionEndNotice`. The build version is `Application.version` + short git hash, written to `Resources/BuildVersion.txt` by `BuildVersionStamp` before Play and before every build; the file is ignored by git.
- A bridge accepts intent, calls the shared owner step, and transfers reconcile/spawn data. It has no own movement, damage, or hit formulas and no independent game state.
- Only `NetworkObjectSpawner` spawns/removes entity network objects and writes `NetworkObjectRegistry`. Domain factories assemble ECS data and provide bridge setup. A failure mid-spawn removes the instance, registry entry, and entity, then rethrows. When the server stops, FishNet destroys spawned objects itself; the spawner then destroys their entities and clears the registry.
- FishNet does not call Zenject injection on spawn. The factory passes dependencies through `LinkEntity` or explicitly calls `DiContainer.InjectGameObject`.
- `IsOwner` identifies the local owner. `isPredictedMovement` is set on every server player and does not indicate ownership. The `LocalPlayer` flag marks the local character in ECS: `PlayerPredictionRunner` sets it when it completes the own client mirror, the bridge sets it on the host's own server entity (`MarkLocalPlayerIfOwned` from `LinkEntity`/`OnStartClient`). Presentation only; simulation never filters by it.
- `WriteEntityStateToTransformSystem` is the only place server simulation touches the scene: it writes Position/Rotation to the registered Transform, which `NetworkTransform` replicates.
- Bridge lifecycle: the bridge keeps FishNet callbacks, `[Replicate]`/`[Reconcile]` wrappers (FishNet requires them on the `NetworkBehaviour`), input reading, and the predicted-projectile event; it has no SyncVars. `LinkEntity` creates `PlayerPredictionRunner`, which holds the link data and runs the step, restore, look, and projectile prediction. `LinkEntity` must get the world and settings instances the systems use. `IsOwner` is unknown before `OnStartClient`, and mirror components arrive in any order, so own-mirror completion is retried from `LinkEntity`, `OnStartClient`, and every `OnTick` until body, stats, and loadout are present. The bridge reads input itself in `OnTick` and steps only predicted entities with a body; stepping others doubles their speed. Presentation reads simulation `IsGrounded`, not a ground probe, which finds ground about a meter early. The own object appears on spawn, not on connect, so input and camera retry `OwnedNetworkObjects.TryFind`.

<a id="ввод-снимок-и-время"></a>

## Input, snapshots, and time

- The client sends intent: `InputCommand` contains camera axes, yaw/pitch, held/pressed input, zoom, request ID, camera position, and crosshair point/target. The server validates claimed values. `MoveAxis` is in camera space (X right, Y forward); the simulation clamps its length and turns it by yaw; the input source clamps pitch. `PlayerInputButtons` sends held and pressed as separate masks; enum values are the wire protocol, and `SwimDown` is held-only.
- `Move` stores each command in `InputComponent` for server combat systems (aim, release, parry, dodge frames). Observers get look through the replicated `Look` component, which the bridge writes only for real server commands.
- Appearance and debug requests have separate contracts. The appearance channel is general, not debug-only: the M9 character editor will use it and save its result. Clients do not send final position, hits, or damage totals.
- F2 requests MobDebugRequest.SpawnInFront; Shift+F2: SpawnFlyingInFront. F1: SpawnPackInFront; Shift+F1: SpawnFlyingPackInFront (12 independent mobs each, with non-hostile neighbors later grouped by `AssignMobPacksSystem`). Ctrl+F1 / Ctrl+Shift+F1: SpawnGoblinInFront / SpawnGoblinPackInFront (`MobSettings.DebugGoblinSpecies`, currently spearman). F4: SpawnLargeInFront (`MobSettings.DebugLargeSpecies`); Shift+F4: SpawnCampInFront (`MobSettings.DebugCamp` as one closed group). Ctrl+F2 shows paths and queue. The client sends intent without a species ID. The server selects the first ground/flying species without ranged attacks from MobSettings.Species. The receiver exists only in Editor and dev builds (`UNITY_EDITOR || DEVELOPMENT_BUILD`).
- Network movement and pose are server-authoritative. Shared `PlayerSimulationStep` runs on server and in owner prediction/replay. The client does not simulate other entities.
- Input and reconcile use FishNet prediction with `Channel.Unreliable`. One-time confirmations and component replication use `Channel.Reliable`.
- Every predicted state field follows the full path: component → `PlayerEntityStateCopier` → step state → `PlayerReconcileSnapshot` and serializer → component restore. A snapshot field alone is not enough.
- `PlayerSimulationState` groups fields by feature: `Movement` (with `PendingImpulse`), `Stats`, `Climb`, `Glide`, `CombatModeUntilTick`, `Combat`, `Stamina`, `Health`, `Abilities`. Group structs live in their feature folders; the serializer writes, reads, and compares one group per method. The snapshot is `Tick` plus the state without fields the step derives (`Direction`, `Rotation` from `Yaw`, jump request), so local and received snapshots match. `PlayerPredictionSchemaTests` fills every field and fails on any field lost on the path or ignored by the comparer.
- Derived `CanMove`/`CanPerformCombatActions`/`CanJump`/`Alive` flags are not replicated and add no reconcile fields. The owner step derives them again from restored `IsDead` and `CombatActionState` through shared `CharacterCapabilityRules`.
- Serializers are handwritten static extension methods `Write<Type>` / `Read<Type>`; names are a FishNet contract. The code generator does not handle our value types with readonly fields. Helpers in serializer classes must not be extension methods, or FishNet treats them as serializers.

| Tick | Purpose |
|---|---|
| `InputCommand.Tick` | Owner-local tick, used by FishNet for queue/reconcile; simulation must not restamp it |
| `InputCommand.ClaimedTick` | The same instant on the shared axis; owner calculates `TimeManager.LocalTickToTick` before sending |
| `simulationTick` | Shared `TimeManager.Tick` through `ISimulationClock` |

- “Now” in the owner step is `ClaimedTick`. Compare phases, defense deadlines, and cooldowns on the shared axis. The server cannot recover another player's local tick through `LocalTickToTick`.
- `NetworkSimulationClock` steps the runner only on server. Set `TimeManager` rate from `SimulationTime.TICK_RATE` (30 Hz), not the reverse.
- `CombatTimeAxisTests` checks time axes.

- Buffer presses between frames and ticks; sample axes when building the command. Expire old presses before collecting new input, including before owner spawn. Held-primary ticks advance request IDs so later combo attacks pass server deduplication. Yaw/pitch use radians; positive pitch looks down. `LastKnownInput.Filled` also keeps `AimPoint` and `AimTargetNetworkId` from the last real command; otherwise a buffered ability starting on a lost-command tick is refused and rolls back.

<a id="репликация-компонентов"></a>

## Component replication

- `[Replicated]` marks observer data. No new sync system is needed.
- `MobFaction` replicates the faction enum and two relation masks. The client reads the server row. Player PvP teams remain `TeamId`; all players belong to `Players` for mob relations.
- Every combatant network prefab has `EntityReplicator`. After the tick (`OnPostTick`), it sends changed components in one packet. Compare repeat values byte by byte; send component and flag removals too. Packet: ushort `GameComponentsLookup` index, operation byte, fixed-length value, written little-endian by our own writer; floats travel as raw bits (NaN and −0 round-trip). A short packet is a format error (sides built from different code), never zero-padded. `ReplicationWriter.Written` lives until the next write and the FishNet RPC buffer only for the call, so `ApplyOrKeep` copies it.
- A new observer receives the full last-broadcast set, not current state, through `OnSpawnServer`, late observers included. `TrackServerEntity` is the last factory step before spawn.
- The client applies the packet to `ClientEntityMirror`. On host, the mirror is the server entity; RPC must not overwrite it (`ExcludeServer`). A mirror starts empty (`isClientMirror` only) and is keyed by FishNet ObjectId; components arrive with the first packet, and `LinkEntity` runs after `LinkMirror`. Do not add zero-filled components on creation: they look like real data.
- Reconcile owns the local character's predicted components. Derive `OwnerPredictedComponents` by running `PlayerEntityStateCopier`; do not list them by hand. Skip components through `ReplicatedComponentCodec.EncodedLength` without creating/parsing them, so replicated types must have fixed size.
- Systems and views read components; they do not call the replicator.
- ClimbComponent is predicted player climbing state: owner reconcile, observer replication for pose.
- SteppingUpComponent stores a started step-up direction through the same route: owner reconcile, observer replication for the stepper.
- SwimmingComponent marks swimming: owner reconcile (MovementState.IsSwimming), observer replication for pose. MarkSwimmingSystem writes it for mobs.
- GlideComponent follows ClimbComponent: owner reconcile, observer replication for pitch/roll pose. Changes every tick in flight.
- FlightComponent is only a server vertical-motion target, without [Replicated] or owner reconcile. Mobs fly through server Transform; Grounded and CombatActionState are already replicated and drive client falling/landing pose. No new visual Stagger message.
- MobAlertComponent is the observer “has enemy” flag for ready or relaxed weapon carry ([combat-presentation.md](combat-presentation.md#копьё-гоблина)); `DecideMobBehaviourSystem` writes it.
- MobAimPointComponent sends server float3 for bow pose and target TargetNetworkId for head look. Update during draw; lock on release. This is observer state, not client mob input/prediction. Removing the component clears aim.
- Allowed: numbers, bools, enums, structs made of them (`float3`, `quaternion`, `CombatActionState`), fixed buffers of primitives except bool and char. Declare structs with private fields or buffers `partial`; only Unity.Mathematics structs are allowed from other assemblies. References, strings, arrays, readonly fields, auto-properties, and `[Unique]` cause a generator compile error with the field path.
- Replication catalog and schema are session instances supplied through constructors; there is no catalog `Game` global. `GeneratedReplicationCodecs().CreateByComponentIndex()` creates the instance codec table; update the generator source rather than generated output. FishNet-required static serializer/comparer adapters forward to instance codec logic.
- Source generator `Tools/ReplicationGenerator` creates component codecs only in `_Project.Shared`. Edit its source there and rebuild with `build.ps1`, which tests diagnostics and copies the DLL to `Shared/Net/Replication/Generator/`. Rejection is compile error CPGR001–CPGR009 with field path. A new component absent from `GameComponentsLookup` gets warning CPGR010 and no codec until `Jenny-Gen.bat gen` and recompile: Jenny reads a compiled DLL, so an error would create a cycle. `ReplicationRecordedBytes` fixtures (recorded by the old reflection codec) lock the packet format. A new component/field may add a row; changes to recorded bytes are format changes. `GeneratedReplicationCodecTests` catches components missed by the generator.
- Codec fields follow Roslyn member order without sorting. Reordering instance fields changes the wire layout, including nested structs.
- A component changing every tick sends a reliable RPC every tick. Check this path first when traffic grows.
- Send `CombatFeedbackMessage` even without a source, such as drowning; otherwise the victim gets no flash or number. `FeedbackId` is the tick the hitting instruction fired; the owner drops confirmations of hits it already showed.
- Prediction/reconcile are a separate stream. Hits, parries, projectile spawn/cancel, and zones use separate messages, not persistent state.

<a id="идентификаторы-и-спавн"></a>

## IDs and spawn

- Only the server allocates `NetworkId` (`NetworkIdAllocator`). The factory writes `EntityReplicator._networkId` before spawn; mirrors never derive it from local data. It travels in an `EntityReplicator` field at spawn, not in packets, so the mirror has it from the first frame.
- FishNet `ObjectId`, `GetInstanceID()`, and Entitas `creationIndex` are different ID spaces, not substitutes for `NetworkId`.
- `OwnerConnectionId` is FishNet `ClientId` for player lookup by connection.
- Send `CombatSourceKind` separately from the number: action, projectile, ability, status, and effect-set ID spaces may overlap.
- Player spawn data travels as `[Replicated]` components: body (`CapsuleShape`, `StepUp`, `JumpSpeed`), `CombatStats` (move speed base), `AbilityLoadout`, `Appearance`. The only SyncVar left is `EntityReplicator._networkId`. The owner step reads the body from components through `MovementBodyReader`, as mob systems do. The set is the player's choice, not catalog definition order. Empty slots are valid. `PlayerStartingStateWriter` builds the predicted starting state on the server entity and on the own client mirror; each side adds only its own extras (server: team, PvP, stats, breath, spawn protection; client: `LocalPlayer`). On the mirror it keeps components already received and takes current move speed and swim share from replicated stats, since the client has no stat resolver. Charges come from the loadout, so completion waits for it; mirrors never get `TeamId` or the PvP flag.
- Convert starter `PlayerSettings` references to ids. `PlayerFactory` validates the set and catalog before server startup.

- PlayerSpawner waits for client startup-scene loading, not just connection. Validate saved appearance against current catalogs and fall back to defaults for invalid sets. Appearance storage uses session ClientId and is not persistent. `AppearanceAuthority` owns the replicated appearance component; the request is a broadcast handled by a service that validates it against the catalog. A live change reaches every observer through the replicator.

<a id="префабы-и-разовые-сообщения"></a>

## Prefabs and one-time messages

- Network prefabs use FishNet `Assets/DefaultPrefabObjects.asset`. Addressables creates a separate build copy unsuitable for network spawn.
- After scripted network prefab edits: `Tools > Fish-Networking > Utility > Reserialize NetworkObjects > Reserialize Prefabs`. Generator code uses `Editor/Net/FishNetPrefabAuthoring` (the only FishNet reflection site; `RequireSupportedFishNet` checks every internal method it calls, including `DefaultPrefabObjects.SetAssetPathHashes`, before writes; a missing one throws). Verify actual `NetworkBehaviour` composition and spawn in a build, not just menu results.
- `NetworkObject` prediction gets graphical `Rig` and `NetworkTransform`. A second smoother is forbidden. Host exception: `mono-entity-bridge.md`.
- Projectiles and zones have no network object. `SynchronizeProjectileVisualsSystem` and `SynchronizeZoneVisualsSystem` call `ICombatVisualSender`. `CombatVisualBroadcaster` sends projectile spawn/cancel/rest and zone spawn/remove through session broadcast with `Channel.Reliable`. Source life/kind, PlayerNetworkBridge presence, and observer sets do not limit normal broadcasts. After accepting a shot, `SynchronizeProjectileVisualsSystem` counts projectiles at `Input.ClaimedTick` and sends `ProjectileCancelMessage` for each prediction key without a server projectile, so the owner removes early shots.
- Projectile key: `SourceNetworkId + PredictionKey`. Deflection cancels the old pair and creates a new one owned by the parrying actor. Send direction from its current aim and reduced speed through existing `ProjectileVisualMessage.Velocity`, with `StartsAtContact = true`. Keep original strength, `LaunchSpeed`, and expiry; the new key is not predictable. The client does not recalculate deflection from the shooter. Combat rules: [combat.md](combat.md). Client arcs repeat the shared 30 Hz water/updraft step; frames interpolate positions.
- `ProjectileRestMessage` is self-contained: key pair, DefinitionId, world Position/Direction, UntilTick, SurfaceNetworkId, local Position/Direction. The receiver may create a stuck arrow without prior spawn or source object. On a block, the visual stays at the world point; a late spawn must not restart flight after rest. The client chooses head/torso from replicated BodyHitbox and local point; the message has no zone field. BodyRestPlacer derives cosmetic body placement, tilt, and roll from the key pair ([combat-presentation.md](combat-presentation.md)), identical for all observers.
- `CombatParryMessage` confirms one flash for both early deflection before a damage request and the late damage filter. OriginalTick is the same ParryWindowRules.JudgedTickOf decision tick; for projectiles it is the current server tick. Serialize ReactsOnSource separately: Action/Ability allow attacker cosmetic recoil; Projectile forbids it. Old melee prediction calls default to true. Internal ProjectileParriedEvent is not component-replicated; defense state arrives separately through statuses. Both paths and event Cleanup: [combat.md](combat.md).
- `SendLastingCombatVisualsToNewPlayersSystem` sends active zones and stuck arrows with remaining lifetime. Only this catch-up recipient is found through a ready PlayerNetworkBridge/Owner. An unready bridge or failed send delays the attempt. Forget departed players so reconnect sends a snapshot again. This catch-up excludes flying projectiles.
- Clients expire zone visuals from the supplied lifetime even without removal. Removing a missing key is harmless; repeated spawn for a live key is ignored.
- A zone key uses server `creationIndex` only within this cosmetic channel, to link spawn/remove; it does not address a simulation entity. `ZoneVisualMessage` sends sizes as numbers so presentation needs no combat rules; `DefinitionId` only picks the visual; `Position` is the zone bottom.
- The combat content hash is checked in the join handshake. After authentication the client takes `CombatAimParams` from its own matching catalog and enables combat input. The world receives seed, generator version, and terrain parameters (`voxel-world.md`).
