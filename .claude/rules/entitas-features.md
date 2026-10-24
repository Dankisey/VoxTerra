---
paths: ["**/*Feature.cs", "**/SimulationFeatureOrder.cs", "**/GameplayBootstrap.cs", "**/ECSRunner.cs", "**/SimulationTestHost.cs"]
---

<a id="фичи-entitas"></a>

# Entitas features

A feature defines its systems and their order. Reordering changes the state visible within a tick.

<a id="раскладка"></a>

## Layout

```text
Features/<Name>/
├── <Name>Feature.cs
├── <Name>FeatureComponents.cs
├── Systems/<Verb><Subject>System.cs
├── <Name>View.cs          # optional
├── <Name>Registrator.cs   # optional
└── <Name>Factory.cs       # optional
```

- One feature per folder. Do not use shared folders for all components or all systems.
- Components and simulation live in `Shared`. A client part may use the matching `Client/Features/<Name>/` folder for input, views, and effects. This exception does not allow other feature parts to be scattered.
- Declare components only in `Shared`; see `entitas-components.md`.

<a id="сборка-и-выполнение"></a>

## Assembly and execution

```csharp
public sealed class MovementFeature : Feature
{
    public MovementFeature(SystemsFactory systems) : base(nameof(MovementFeature))
    {
        Add(systems.Get<ApplyInputToMovementSystem>());
        Add(systems.Get<ApplyMoveDirectionSystem>());
    }
}
```

- Inherit from the Jenny-generated `Feature` in the global namespace, not `Entitas.Systems`, to support the Entitas window and profiling.
- Create systems through `SystemsFactory.Get<T>()`, never `new`.
- Briefly describe order dependencies in `<remarks>`: what changes if systems are reordered.
- Register every feature in `Shared/Gameplay/Features/SimulationFeatureOrder`; an unregistered feature never runs and reports no error.
- Keep tick order in one `SimulationFeatureOrder` table in Shared, so tests run the same tick. `EntryPoint/GameplayBootstrap` appends the server `NetworkSyncFeature` last and passes the list to `ECSRunner`.
- Tests build the tick through `Tests/Infrastructure/SimulationTestHost`: all features, all except named features (`StartWithout`), or only named features (`StartOnly`), always in production order. A manual system list is only allowed for a unit test of one system or feature. In the Editor, each `Feature` creates a GameObject in the active scene; the host removes them in `Dispose`.
- Tick: timeline → character capabilities → mob phases → recalculate capabilities → movement and effect sources → state handlers → health → `ProjectileRestFeature` → final capabilities → `MobPerceptionFeature` → `PackFeature` → `MobBehaviourFeature` → server lifecycle → pathfinding → mob steering → sync. One `CharacterCapabilitiesFeature` instance runs three times: before `MobFeature`, between it and movement, and after health. An expired `Stagger` must not delay movement by another tick. Late decisions see interruptions, death, and respawn from the current tick.
- `CombatActionFeature`: hitboxes → `RecordCombatHistorySystem` → `TrackActionGroundContactSystem` → `AimMobRangedAttacksSystem` → `FireActionInstructionsSystem` → `DestroyExpiredActionHitRecordsSystem`. History holds the current tick before instructions read it; landing is recorded before emission so landing instructions fire that tick; hit records expire after emission. `AimMobRangedAttacksSystem`, after support events and before instruction emission, updates aim during windup and the first active tick. `ProjectileRestFeature` resolves contacts after health: a defense window opened by `StatusFeature` this tick can still deflect a projectile. It then removes the temporary batch link, excess arrows, and expired arrows. The network layer reads the final state.
- Within `PackFeature`: `AssignMobPacksSystem` → `RegisterPackTargetsSystem` → `AssignPackAttackPermissionsSystem`. Membership changes first; original memory is then transferred and the shared queue assigned. Behavior reads the result. In Cleanup, the membership owner removes `MobPackChangedEvent` and empty packs; the permissions owner records late attack starts. Contract: [mob-behaviour.md](mob-behaviour.md). Combat order: `combat.md`.
- `MobSpawnFeature` runs after behavior and before navigation: `UpdateMobSpawnMemorySystem` → `DespawnMobsSystem` → `SpawnWorldMobsSystem`. A new death resets the shared timer before body removal; expired group memory is cleared before checking all its locations. A new mob starts decisions and movement on the next tick. The client does not run the root tick; the server factory links the network object.
- Within `MovementFeature`, after `MoveWithVoxelCollisionSystem`: `ResolveCapsuleOverlapsSystem` → `SeparatePersonalSpacesSystem` → `MarkGroundedSystem` → `MarkSwimmingSystem` → `DecayPendingImpulsesSystem` → `RotateTowardsMoveDirectionSystem`. Resolve physical capsule overlaps before soft personal spacing. Grounding and rotation read the final position. See [movement.md](movement.md) for boundaries.
- Owner input and replay use the shared `PlayerSimulationStep`. Frame presentation runs separately from the server tick.
- `Cleanup` runs after `Execute` of all features. The recipient removes a request; cleanup removes an event. See `entitas-systems.md`.
