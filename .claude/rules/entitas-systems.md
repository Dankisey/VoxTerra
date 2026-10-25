---
paths: ["**/Systems/**/*.cs", "**/*System.cs", "**/Features/CharacterCapabilities/**", "**/PlayerSimulation/**", "**/Randomness/**", "**/EntitasCore/**"]
---

<a id="системы-entitas"></a>

# Entitas systems

Pitfalls: `.claude/pitfalls/determinism.md`. Decisions: `.claude/decisions/architecture.md`.

<a id="роль-и-форма"></a>

## Role and form

- Systems execute simulation and may delegate calculations and focused operations to ordinary C# objects shared with the prediction step where needed. Zenject supplies these collaborators through system constructors; statelessness does not require static methods. Game state remains in components; infrastructure services do not own mechanics, and `MonoBehaviour` remains a bridge or view.
- One system does one action. Name = verb + subject: `ApplyDamage`, `MarkDead`, `DestroyExpiredProjectiles`.
- Inject dependencies through constructors. Create systems through `SystemsFactory.Get<T>()`, never `new`.
- Get the group once in the constructor. Its matcher describes the data it handles, including future entity types: body gravity requires `CapsuleShape`; `Velocity` alone is not enough.
- Iterate with `group.GetEntities(buffer)` and a reusable buffer. The overload without a buffer allocates an array. A buffer lets the system change components used by the matcher.
- Use `IteratingSystem` (`Shared/EntitasCore/`) for normal entity iteration. Implement `IExecuteSystem` directly for sorting or pairwise iteration over the whole group.
- A system handles every entity in its group and assumes no entity count. Simulation must not use `GetSingleEntity()`, store a specific entity in a system field, or filter by `LocalPlayer`. The owner step is a pure calculation for one entity, called for each entity. `[Unique]` is context data, not an entity.

<a id="владение-состоянием"></a>

## State ownership

- A system reads its own inputs: movement checks `CanMove`, not death, stun, or interruption. Only `ResolveCharacterCapabilitiesSystem` writes derived alive and capability flags. The owner step calls the same pure `CharacterCapabilityRules`.
- Turning toward `MobLookGoal` checks `CanTurnToLookGoal`, not the action phase. `CharacterCapabilityRules.Resolve` allows it when control is available and either the action is free or tracked aim is active. `ResolveCharacterCapabilitiesSystem` passes the presence of `MobAimPoint` as `hasTrackedAim` (default false) and writes the flag. Stagger and death block this turn. A started bite without tracked aim keeps its heading; an archer drawing a bow can look at an enemy while retreating. Existing rotation by `Direction` remains under `CanMove`. Only `DecideMobBehaviourSystem` sets and clears the `MobLookGoal` intent.
- If existing components and shared rules fully express a mechanic, extend them instead of adding a flag and checks to every consumer. Climbing disables `CanPerformCombatActions` in `CharacterCapabilityRules`, so strikes, abilities, and aim follow it automatically. Add components only for data existing ones cannot express.
- A mechanic affects another system through that system's own inputs. Map its state to an existing capability in one place, at the capability owner (`CharacterCapabilityRules` / `ResolveCharacterCapabilitiesSystem`). Readers check only the capability. This mapping combines states into capabilities; it contains no mechanic logic. If an existing capability is not enough, add one with a distinct meaning (`CanBufferCombatInput`: buffer presses during interruption, not on a wall; `CanPerformLandOnlyActions`: allow strikes in water, not dashes). Do not make readers check another mechanic's state directly.
- One system owns changes to each state. Others create a request or event.
- Exception: `HealthFeature` owns health through stages in a fixed order (filters → damage → lifesteal → healing → death → regeneration → respawn). A new health write must be a stage in this feature, not an external system. Other systems send `DamageRequest`/`HealRequest`.
- For roaming packs, only `AssignMobPacksSystem` changes `MobPackId` and creates or removes runtime `PackId` entities. Factories set initial state. Spawn creates a camp group (`FixedPack`) with its member count as initial state. The system skips its members and removes the empty group in Cleanup. It emits `MobPackChangedEvent` with the previous ID and clears it in Cleanup. Alerts and the shared queue read the event and old entity before cleanup, preserving original memory deadlines. They do not change membership. Contract: [mob-behaviour.md](mob-behaviour.md#стая-и-очередь-атаки).
- Within `MobSpawnFeature`, only `UpdateMobSpawnMemorySystem` owns death memory and the shared camp timer. Each new death resets the remaining time. Any player in the fixed camp chunk area plus one chunk along XYZ pauses the countdown. On expiry, all group records are removed, even without active players. Only `DespawnMobsSystem` removes mobs through `IMobSpawnFactory`; `SpawnWorldMobsSystem` checks all missing locations and spawns them together. Occupancy, boundaries, and memory use components/ECS indexes, not a service registry. A dynamic pack ID is not a camp key.

- Spawn occupancy and death memory have separate primary indexes (`MobSpawnKey`, `DefeatedMobSpawnKey`), so a corpse can keep its slot while memory exists. `MobSpawnGroupKey` identifies the group with slot zero. Restoration reads all survivors' fixed `MobSpawnBounds` before preparing missing slots; survivors must agree and replacements must fit. Despawn checks current position, but a living mob away from home still owns its original slot.

| Kind | Recipient and lifetime |
|---|---|
| Request as a separate entity | Source, target, and data; the recipient executes and removes it in less than one tick |
| Self-request on the actor | An action on itself; no source or target fields; name `<Action>SelfRequest` |
| Event | A fact that already happened; all readers may consume it; lasts one system cycle and is cleared by `ICleanupSystem` |

`ApplyJumpSystem` removes `JumpSelfRequest` as soon as it reads it, even when jumping is blocked or there is no ground support. The delayed parry response is an explicit request-lifetime exception in `combat.md`.

- Systems may receive infrastructure: factories, loading, saving, analytics, networking, pathfinding. Prefer this over a static class unless [code-style.md](code-style.md) justifies static use. Health, position, and target choice remain in components.
- The only exception for data stored outside ECS is `ChunkStore` (`voxel-world.md`).
- Use R3 / ObservableCollections for UI, meta, and services. Gameplay ECS uses systems and `[Event]` components.
- Entitas reuses pooled entity objects: a stored `GameEntity` is the same entity only while `isEnabled` holds and `creationIndex` matches.

<a id="время-и-воспроизводимость"></a>

## Time and determinism

- Simulation runs at 30 Hz with `SimulationTime.TICK_DELTA`. `Time.deltaTime` and game logic in `Update` are forbidden.
- The current system tick is `_game.simulationTick.Value` from `ISimulationClock`; the owner step uses `InputCommand.ClaimedTick`. No private time counters.
- Durations, cooldowns, and effect boundaries use integer ticks. Seconds are for display only.
- Systems with order-dependent results sort entities by server `NetworkId`: collisions, shared resources, area damage. Entitas creation order and `creationIndex` are not valid substitutes.
- `UnityEngine.Random` and `System.Random` are forbidden. Use `DeterministicRandom` from `Shared/Randomness/`:

```csharp
RandomKey.Of(stream, worldSeed)
    .WithSubject(networkId)
    .WithTick(tick)
    .WithRoll(roll);
```

- Give each new subsystem its own `RandomStream` with the next free ID. Use `WithRoll` to separate rolls within one decision. Check: `SimulationRandomnessBanTests`.
- The only randomness exceptions run outside simulation: a random session seed in `SessionCoordinator` (EntryPoint) when the host gives none, and the default nickname of a new profile.
- World generation must be bit-identical across platforms. Prediction needs reproducible replay with server correction. Simulation does not require fixed-point math.

- Keep RandomStream IDs stable. Change golden random outputs only for intentional algorithm changes. Range uses multiply-high scaling; preserve its output when refactoring.

<a id="сборки-и-очистка"></a>

## Assemblies and cleanup

- `Shared`: simulation and calculations shared with owner replay, including applying input to movement.
- `Client`: device input, presentation, cosmetics. Game state changes only through prediction of the local character.
- `Server`: authority, interest management, persistence.
- `Shared` must not reference `Client` / `Server` or read `UnityEngine.InputSystem`.
- `Cleanup` runs after all systems of all features. Do not clear an event in `Execute` before its readers run. The recipient removes a request after execution.
