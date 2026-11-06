---
paths:
  - "**/AI/**"
  - "**/Features/MobBehaviour/**"
  - "**/Features/Pack/**"
  - "**/Features/MobSteering/**"
  - "**/Inspector/**"
  - "**/Editor/Mobs/MobBehaviour*.cs"
  - "**/Editor/Mobs/MobStateLinkDrawer.cs"
  - "Assets/_Project/Settings/Mobs/Behaviours/**"
---

<a id="поведение-мобов"></a>

# Mob behavior

Decides what a mob does: looks, remembers enemies, selects state and intent. Paths: [navigation.md](navigation.md). Attacks and sides: [combat.md](combat.md). Requests and owners: [entitas-systems.md](entitas-systems.md). Reasons: [mobs-and-ai.md](../decisions/mobs-and-ai.md).

<a id="устройство"></a>

## Design

- The brain uses plain classes, not systems (decision 2026-10-01). `MobBrain` runs the graph. `MobActivityData` blocks (state activity) and `MobConditionData` blocks (transition conditions) are `[Serializable]` without mutable fields: one asset instance serves every creature of the species. Do not split states across systems and component flags. A new block class is for a new mechanic, not a new species.
- One species graph asset: `MobBehaviourDefinition` (`MobSpeciesDefinition.Behaviour`), containing senses, memory, and `MobStateData` entries: name, key, decision period, activity, transitions. First state is initial. Check transitions top to bottom; take the first match, at most one per decision.
- Species attacks use `MobSpeciesDefinition.Attacks` (`MobAttackOption`, at most `MAX_ATTACKS` = 8 rows): action, min–max distance (measured by each activity), weight, cooldown ticks. Attack activity asks `MobAttackChooser` to select among ready, range-fitting rows through weighted `DeterministicRandom` (`RandomStream.AttackChoice`, world seed, NetworkId, decision tick), then writes row number to `MobAttackSelfRequest.Index`. Row cooldowns live in `MobAttackCooldowns` (`MobAttackCooldownBuffer`, per-row ready tick). `StartRequestedMobAttacksSystem` rechecks readiness and starts cooldown at attack start. Wolf, bat, and goblin have one-row tables without expanding the graph. `IsReachChecked` rows (troll) use `MobStrikeReachJudge`: action target-search volume (`StrikeVolumeFinder.FindFirstTargetVolume`) from feet toward the enemy, expanded only horizontally, against enemy `BodyHitbox` boxes. A row is ready (`ReadyAttacks`) only with the enemy inside `MobSettings.AttackStartMargin` (0.5 m). During target-tracking windup, before course lock, `AdvanceMobActionsSystem` cancels (`EndedEarly`) if the enemy is missing or outside `AttackCancelMargin` (1.5 m). After lock, finish the strike. Cancel margin exceeds start margin to avoid start/cancel loops at the edge. Validation requires a volume for these actions. If an enemy is below the strike on a ledge, the troll faces it without swinging in air. Windup lead comes from row `LeadShare`/`MaxLeadTicks` (troll 0.7 and 15, others zero). During windup, `MobStrikeLeadFinder` provides `MobSituation.StrikeLead`: enemy ground velocity × time until active, capped by the limit, × share. `AttackActivityData` looks at this offset enemy point; pre-lock look turning also updates `LockedYaw`. Start/cancel reach checks use actual enemy position. Table maximum range is `MobSpeciesDefinition.AttackReach` (read by decision snapshot and shot line). Rows filter by `MinCombatPhase`/`HasMaxCombatPhase`/`MaxCombatPhase`; `IsOnlyFromBehaviour` excludes random selection.
- Spearman (species 5, `MobBehaviourDefaults.CreateSpearman`): wolf graph with combat entry at 8 m, exit beyond 10 m, queue approach 9 m, wait 4 m. Table: thrust 0–2.5 m, weight 3, cooldown 60 ticks; running dash 3–8 m, weight 2, no own cooldown, but opener `MobAttackOption.TicksAfterAnyAttack` = 180 (6 s). Every attack start makes `StartRequestedMobAttacksSystem` postpone such rows in the same cooldown buffer. Close thrusts block dash; a retreating enemy can be dashed after 6 s. During dash (`MobSituation.ChaseCourse` nonzero), `AttackActivityData` runs straight along course (`MobDecision.RunStraight`) without looking at the enemy: sidestepping after lock avoids it. Hit changes to rebound, miss to skid, wall to stun ([combat.md](combat.md)).
- `AttackActivityData` closes distance when the enemy is out of reach, or the creature is free but no row is ready at that distance (`MobAttackChooser.HasReadyFitting`: troll sweep/slam on cooldown and overhead unavailable close up). It approaches shorter-range attacks instead of standing still. During moving action phases (`MobSituation.ChaseSpeedShare` > 0, tornado), the activity moves toward the enemy at that share and looks at it while moving (`LookAt`); the action owns heading spin, so turning does not reduce speed. Troll graph (`MobBehaviourDefaults.CreateBrute`) enters combat within 18 m, returns to chase beyond 21 m, and approaches the band queue at 18 m. Entry must exceed every row's start range, or distant-start rows such as tornado never roll while approaching (`TrollMoveSetTests.Behaviour_StartsAttacking_FromWhereEveryRowFits`; feedback 2026-10-19). Troll table for a 4.5 m club: overhead 3.75–6.75 m, weight 3; sweep 0–5.25 m, weight 3, cooldown 90 ticks; slam 2–7 m, weight 2, cooldown 240. Overhead/sweep use `IsReachChecked`; slam does not (leaps 4 m to impact; the circle from its starting point cannot reach). Short/long tornado: 4.5–9.75 m, weight 1, cooldown 600, no reach check because it moves toward the target. Ally throw: 7–18 m, weight 4, cooldown 180, lead 0.7 up to 30 ticks; ready only with a throwable ally nearby (`MobSituationReader`, same `ThrowableBodyFinder`, [combat.md](combat.md)). Club reach checks make a troll above an enemy descend instead of swinging in air (`TrollMoveSetTests.Troll_OnALedge_ComesDownToAnEnemyBelow_InsteadOfSwingingAtTheAir`).
- Camp compositions and wanderer list choose world spawns ([content-configs.md](content-configs.md)); trolls appear only as band leaders. F4 spawns one `MobSettings.DebugLargeSpecies` (troll), without a group (`MobDebugRequest.SpawnLargeInFront`). Shift+F4 spawns `MobSettings.DebugCamp` (band) as one closed group with budget/leader (`SpawnCampInFront`), rolling composition as for a camp in the player's column.
- Transitions reference stable state keys, not indices. `OnValidate` gives new/copied states a key. `MobBehaviourState` state index is runtime-only, never saved or networked.
- `DecideMobBehaviourSystem` alone writes enemy memory, state, and intent. `MobTargetSelector` returns `MobTargetChoice`; `MobSituationReader` builds `MobSituation`; `MobBrain.Decide` returns `MobDecision`. Both helpers only read entities. Blocks read only the snapshot, never entities or world. Separate systems calculate expensive voxel rays/paths before decisions.
- A condition with nothing to answer about (no enemy/home) is false even when inverted (`CanAnswer`).
- `RangedAttackActivityData` keeps 6–16 m range, prefers 10 m. It flees a visible target within 6 m XZ toward a point 10 m away (`FleeSpeedShare` 1), with its back to the enemy. If caught within `CornerDistance` (2 m), it backs away facing the enemy at `BackOffSpeedShare` 0.5 and shoots when possible (user choice 2026-10-16). Far away, approach facing along the path; stop and request a shared attack for a visible in-range target. Chase hidden close/high targets toward remembered position along a path: minimum shot range must not block approaching a wall to grab it. Flee/backoff condition: SeesTarget && distanceSquared < minimumSquared. `CreateArcher` keeps normal patrol, memory, home, and queue. Unreachability triggers detour search only without line of sight (`TargetOutOfReachConditionData.WithOnlyWhenUnseen`). Recheck pack permission at start; goblin approach/wait: 18/12 m. Do not shoot through allies: see “Shot line”.

- `MobSituation.IsDrawingShot` means active MobAimPoint with Windup, or recorded upcoming Active while tick < PhaseStartedAtTick. StateMachine writes next Active one tick before release; that last tick also blocks approach using existing deadline fields. During draw, RangedAttackActivityData only stops or backs away facing a visible close target at `BackOffSpeedShare` 0.5 (goblin 2.5 m/s, like a player with a drawn bow). After release with enemy 2–6 m away, flee again. Lost Sight, range > 16 m, or an ally blocking the shot must not trigger approach/sidestep before release. Closing distance does not reset phases, ActionInstanceId, or the started shot. Check shot line on release under the existing contract; death/interruption keep existing rules.

- If fleeing ends at an unreachable goal, `MobSituation.IsMoveBlocked` lets the archer shoot from the reached distance: `MobArrived`, movement goal, and `PathFailure.Unreachable`, with `Path.Goal` matching current goal within `RepathDistance`. Keep GoTo and flee share, turn toward the enemy (`LookAt`), so the endpoint marker survives and flee/stop does not alternate. A new shot requires normal CanStartAttack/HasAttackPermission, no IsDrawingShot, and no IsShotBlocked. NodeLimit and paths to old goals do not permit this shot.

- `MobDecision.Move` defaults to `Keep`, preserving the previous movement goal. Look intent has no keep mode: a decision without `HasLookGoal` clears `MobLookGoal`. Repeat look intent on each decision when it must persist.
- Attack-table distance is activity-specific: `AttackActivityData` uses full 3D feet distance; `RangedAttackActivityData` uses XZ distance.

<a id="данные-и-владельцы"></a>

## Data and owners

Decision components are server-only. `MobAimPoint` replicates for procedural ranged pose; only `AimMobRangedAttacksSystem` writes it (contract: [combat.md](combat.md)).

| Component | Writer |
|---|---|
| `MobBehaviourState`: state, entry tick, next decision | `DecideMobBehaviourSystem` |
| `MobTarget`: enemy, last seen position/time | `DecideMobBehaviourSystem` |
| `MobSight`: currently visible target | `SenseMobTargetsSystem` |
| `MobAttackedBy`: fresh hit for pack alert | `NoticeMobAttackersSystem` |
| `MobAttackers`: personal attackers and full-heal tick `ClearedAtTick` | `NoticeMobAttackersSystem`; replaces the whole value array |
| `MobIgnoredTarget`: target ignored until deadline | `DecideMobBehaviourSystem` |
| `MobPackId`, `PackId` lifecycle, `MobPackChangedEvent` with previous ID | `AssignMobPacksSystem`; factories set initial state only |
| Camp group: `PackId` + `FixedPack` (slot budget), member `MobPackId` and `PackLeader` flag | Camp spawn (`SpawnWorldMobsSystem`, debug Shift+F4) through `PackEntityFactory.CreateFixed`; `AssignMobPacksSystem.Cleanup` removes empty groups |
| `PackTarget`: pack target, position, original sight tick | `RegisterPackTargetsSystem` |
| `PackAttackCursor`: one pack ECS queue, `PackId`, last `NetworkId` in `Value` | `AssignPackAttackPermissionsSystem` |
| `PackAttackPermission`: permitted target, grant tick, `HasStarted` | `AssignPackAttackPermissionsSystem`, including `Cleanup` |
| `MobMoveGoal`: destination, speed share, stop | `DecideMobBehaviourSystem` |
| `MobLookGoal`: look `Point`, including while moving (`WhileMoving`) | `DecideMobBehaviourSystem` |
| `MobArrived`: arrived or cannot get closer | `SteerMobsAlongPathsSystem` |
| `MobAlert` (replicated): has enemy, observers ready the weapon | `DecideMobBehaviourSystem`, every tick from `MobTarget` |
| `MobLooksWhileMoving` (replicated): faces the look goal while moving, observers keep strafing feet | `DecideMobBehaviourSystem`, with `MobLookGoal` |
| `MobSteering`: speed share, path point, path request, progress | `SteerMobsAlongPathsSystem` |
| Creature `Direction`, mob `FindPathSelfRequest`, `JumpSelfRequest` | Set by `SteerMobsAlongPathsSystem` |
| `MobShotBlockedByNonEnemy`: non-enemy blocks shot, sidestep point (`StepAside`) | `CheckMobShotLinesSystem` |
| `MobAttackSelfRequest` | Decision sets it; `StartRequestedMobAttacksSystem` executes/removes it through `MobAttackStarter` |
| `MobStatusSelfRequest`, `MobFullHealSelfRequest` | Decision sets them; `RequestMobStatusesAndHealsSystem` converts to normal requests and removes them |

<a id="порядок-и-частота"></a>

## Order and frequency

- After final capability resolution: `MobPerceptionFeature` (attacker memory → sight → shot line) → `PackFeature` (`AssignMobPacksSystem` → `RegisterPackTargetsSystem` → `AssignPackAttackPermissionsSystem`) → `MobBehaviourFeature` (decision → attack start), then `MobSpawnFeature` and `NavigationFeature`. Membership changes before memory transfer/shared queue. The brain sees current-tick death, interruption, fresh alerts, and permissions.
- New sight checks and decisions run when `NextDecisionTick` is due. Owners clear invalid memory every tick before skipping for time. Each state sets its period. Decisions fall on ticks where (tick + `NetworkId`) is divisible by period (`MobBrain.NextDecisionTick`), spreading mob work across ticks.

<a id="рулёжка"></a>

## Steering

- `MobSteeringFeature` follows `NavigationFeature`: a path found this tick guides the creature immediately. Movement reads `Direction`/jump at the next tick's start.
- Look is separate `MobLookGoal` intent, set/removed anew by decisions. `WaitForAttackActivityData` calls `LookAt` only while backing away, `LookAtWhenStopped` while approaching. Other combat activities also look at the known target only after stopping. While approaching, body follows the path, including detours/diagonals. Turn/capability rules: [movement.md](movement.md).
- `Direction` length is speed share. Increase it by species acceleration (`MobSpeciesDefinition.Acceleration`, 8 m/s²); reduce over `BrakingDistance` (2 m) to 0.15 near stop. After arrival, restart only once the goal moves beyond `RestartMargin` (0.75 m). When facing away from movement, retain at least `TurningSpeedShare` (0.1), turning almost in place instead of looping. Without it, mobs jittered near slow targets (locomotion log, 2026-09-29). No direction means zero share immediately.
- Straight run (`MobMoveGoal.IsStraight`, action dash): set `Direction` straight at the point with full requested share immediately, without path, acceleration, endpoint braking, or body alignment; reset stuck marker. Place the point far ahead along course so it is never reached.
- Request a path when missing, when the goal moves over `MobSettings.RepathDistance` (1.5 m) from its endpoint, or when stuck (less than `StuckDistance` 0.3 m over `StuckTicks` 30), no more often than `RepathTicks` (10). Start a new path at point 1 (point 0 is start). Pass a point within 0.35 m horizontally or after moving beyond it along the leg. On flat ground, test the next meter toward the following point with body boxes every 0.1 m. If a wall corner is hit, reach the previous point center first. Early point completion otherwise cut corners and stuck the body's side against walls.
- Ground point/goal height matches within 0.9 m only while supported (ground/water). A 2 m tolerance made wolves under ledges consider themselves arrived, stop mid-jump, then jump again (feedback 2026-10-05). Flyers use `LevelTolerance` (0.25 m). For vertical-leg endpoints (including sloped moves with horizontal shift ≤0.35 m), also accept species `PersonalSpaceRadius` (Bat 0.6 m) if its own vertical path is clear with ground clearance (`FlightStepRules.HasVerticalRoom`). Otherwise personal spacing prevented neighbors reaching a shared point within 0.35 m and they descended one at a time (feedback 2026-10-07). On a vertical within 0.35 m with clear motion, or above its endpoint within 0.35 m while height differs, use no horizontal motion: zero `Direction`, change only `Flight.TargetHeight`, retain heading or face `MobLookGoal`. Normalizing centimeter leftovers from spacing pushes turned bats every tick (feedback 2026-10-07: spinning on descent). Beyond 0.35 m, approach the vertical on a steady heading: from an adjacent column, each new path otherwise started by retreating and never climbed the ledge. After a vertical, horizontal speed accelerates anew from species settings.
- A path ending short of the goal sets `MobArrived`: cannot get closer, not stuck. Do not repath until the goal moves. A completed path uses a final straight leg to the current goal because it may have moved.
- Flyer `PathFailure.NodeLimit` means `MobTargetReach.Unknown`: budget exhaustion does not prove unreachable. Do not set `MobArrived` or reset progress at that partial endpoint. A stopped mob retries through normal `StuckTicks` / `RepathTicks`. Ground completion rules stay unchanged.
- Jump through `JumpSelfRequest` when next point is `PathMove.Jump` or `PathMove.JumpUp`, grounded, within 0.9 m of takeoff height and 0.4 m of takeoff point (cell center before gap/ledge). Disable goal braking on jump approach and in air, otherwise a nearby ledge target removes run-up. Takeoff height prevents jumping again from a ledge edge over the same cell. Path `JumpBlocks` is from takeoff cell to landing cell; the gap is one block shorter.
- Host Ctrl+F2 (Editor/dev only): `MobDebugDisplay` draws path and label: state, goal, speed, path result, `pack #`, `turn` / `wait`. F1 requests 12 wolves, Shift+F1 12 bats, 4×3 grid at 2 m spacing. Before creation, `GroundSpawnPlacement` checks every full shape/support and skips rejected points. Spawn independent mobs with zero `MobPackId`, no pack entity; `AssignMobPacksSystem` groups non-hostile neighbors afterward. Home is the accepted spawn point; no permanent gameplay locations. Placement: [movement.md](movement.md#начальное-размещение). Separate clients cannot see behavior/queue because they live in server entities.

<a id="зрение-и-цель"></a>

## Sight and targets

- Initial detection requires `SightDistance` (16 m full 3D distance, eyes to body center), `SightAngleDegrees` (120° horizontal from body heading), and a clear ray to one of the same three retention points. The cone does not limit directly overhead targets; a glider alone does not hide enemies.
- Retain current `MobTarget`, including attacker/pack knowledge, without a cone, up to `ChaseDistance` (96 blocks XZ inclusive, ignoring height). One clear full-segment `VoxelRaycast` is enough, from creature eyes (0.8 height) to enemy head/chest/feet (0.9 / 0.6 / 0.15 height). `MobChaseRange` checks current live-enemy position during sight, personal/pack memory, attacker memory, and queue grants: old nearby points cannot bypass the limit. Beyond it, forget personal targets when a decision is due; shared pack memory remains for nearby members.
- Sight excludes dead targets, `TeamRelation` allies, `CombatInvisibility.IsHidden` targets, and temporarily ignored enemies. `IgnoresEnemies` remains blind. After forgetting, initial detection rules apply again. `SenseMobTargetsSystem` chooses the nearest visible personal attacker, otherwise nearest normal enemy; the old target cannot override a nearer one. Within each category use full 3D distance, then lower `NetworkId`.
- `MobTargetMemory.CanRemember` rejects dead/removed enemies and observations no later than their last `DeathTick`. Personal target, old hit, sight, `PackTarget`, and new queue grants must not carry aggro into the same `NetworkId`'s next life. Respawn requires new detection within 16 m or a new hit. Life checks apply even if AI skipped its pass during death.
- After health, `NoticeMobAttackersSystem` reads one-tick `DamageApplied`. Indirect damage and allies reveal nobody; neutrals provoke (below). `MobAttackers.Value` stores all personal attackers (`NetworkId`, known `Position`/`LastKnownPositionTick`, `LastHitTick`, `IsProvoked`) sorted by `NetworkId`. `MobAttackedBy` alerts the pack to a fresh hit; two same-tick hits choose the lower source ID. Direct-damage marks have no timer and survive target changes/forgetting. Full HP and mob death clear marks and `MobAttackedBy`; unloading removes the entity; source death/new life removes its entry through `MobTargetMemory`.
- `MobTargetSelector.Choose` priority: nearest visible personal attacker > nearest valid attacker by remembered point > nearest visible normal enemy > pack signal > prior normal memory. Lost attackers remain valid under `ForgetTargetAfterTicks`, chase limit, life, and ignore rules; a new hit clears ignore. Damage marks outlive location memory, so a seen-again attacker regains first priority. Memory choice uses full 3D distance to stored point, then lower `NetworkId`.
- Visible: update position. Lost: keep sensing actual position for `TrackLostTargetTicks` (90, 3 s; user decision 2026-10-05, chase memory, not hearing), then search the last point. Forget after unseen `ForgetTargetAfterTicks` (300, 10 s), or enemy death. `IgnoresEnemies` states (return home) are blind and forget targets.
- Attack only a visible reachable enemy while free. Sight, attacker tracking, memory, and late start require `TeamRelation.AreEnemies` (Hostile for a mob pair or provocation). Switching to Friendly/Neutral stops target selection and blocks new starts; an active action completes.

- `MobAttackerMemory.LastKnownPositionTick` dates its known position; `LastHitTick` dates direct damage and validates the attacker's life. Position updates do not count as fresh hits. Overriding an active ignore requires `LastHitTick > MobBehaviourState.EnteredAtTick`.

<a id="стая-и-очередь-атаки"></a>

## Packs and attack queue

- Two group kinds. **Camp:** closed `FixedPack`; spawn assigns its ID to all members, including a different-bodied leader. Distance/neighbors never change membership; wanderers cannot join. Camp target is shared at any distance; normal chase/home limits still apply. Partial restoration uses live members' ID; a camp with no survivors gets a new group. **Roaming pack:** built dynamically below.
- Only `AssignMobPacksSystem` owns roaming `MobPackId` and runtime `PackId` lifecycle; skip camp members. `PackEntityFactory` allocates from the shared server counter. A new solo mob stays zero; a former member keeps a nonzero pack after splitting off. Pack/queue data are not replicated.
- Wanderers group only by sides and proximity, without checking species, body, locomotion, swimming, or attack range (decision 2026-10-16). Only navigation groups by body/locomotion (`PathAgent`); combat packs and path batches are different. Combat dimensions use `BodyHitbox` ([combat.md](combat.md)).
- Membership uses `MobSpeciesDefinition.Faction` enum: `Players`, `Creatures`, `Wildlife`; reject `None`. All players count as `Players` regardless of separate PvP teams. `MobSettings.Factions` sets `WithinFactionRelation` (default `Neutral`); `FactionRelations` sets mutual cross-faction pairs, missing pairs neutral. Current `Creatures` is explicitly hostile to `Players`. Factory snapshots the relation row into replicated `MobFaction`: enum and Friendly/Hostile masks, missing bit neutral. Asset changes affect new spawns; runtime changes need an owner updating components.
- Injected `IPackGroupRelations.GetRelation(GameEntity, GameEntity)` reads relations; default `FactionPackGroupRelations` uses pure `MobFactionRules`. Before merging, check every cross-group pair both ways: only mutual Friendly/Neutral. A neutral intermediary cannot merge enemies. Membership requires `MobFaction`; PvP teams are irrelevant. Unknown faction is hostile and blocks merging.
- Recalculate membership every tick using full 3D distances. New links join at ≤16 m; existing same-pack links persist to ≤24 m. Packs are spatially connected, not center-radius bounded: outer members may be over 24 m apart, but no hostile pair is allowed. Greedy merging in `NetworkId` order is reproducible, not guaranteed optimal. Relation changes split enemies next tick even within 24 m. Merge keeps the lower old `PackId`; split gives it to the branch with lower `NetworkId`.
- On membership change, `MobPackChangedEvent.Value` keeps the previous ID until `AssignMobPacksSystem.Cleanup`. `RegisterPackTargetsSystem` snapshots every pack's original memory before transferring through events, so a new merge cannot alter memory of a simultaneously split branch. Accept inherited memory/fresh signals only if every live member is Hostile to the target (provoked signals: attacker must not be a pack member). Include members without `MobBehaviourState`. Preserve `SeenAtTick`; prefer newer memory, then lower target and source `PackId`. Membership owner removes empty packs in Cleanup; permission owner removes empty queues.
- `PackTarget.SeenAtTick` is a real observation tick: use `MobSight` only from a mob due to look now, attacker only from current-tick `MobAttackedBy.Tick`. Never refresh time between looks or during transfer. Equal-tick fresh signals choose lower `NetworkId`. Decisions use original deadline, forgetting, and `MobIgnoredTarget`. Returning-home mobs neither send nor accept alerts. Alerts grant chase targets, not personal attack visibility.
- One shared ECS `PackAttackCursor`, no species split. Cycle by `NetworkId` after `Value`, then wrap. Count slots by `MobSpeciesDefinition.PackTurnCost` (troll 2, others 1): occupied cost sums permission holders and active attackers. Limit is camp `FixedPack.AttackBudget` (wolves 3, bats 5, goblins 2, band 3), or minimum live member `PackAttackLimit` for roaming packs. Do not grant cost above remaining slots. A cost above the whole limit may be granted only when no slots are held; otherwise a troll in a limit-1 roaming pack could never attack. On merge/limit reduction, remove excess waiting grants, keeping earlier grants; started attacks finish. Solo zero-`MobPackId` mobs have no queue limit.
- Leader (`PackLeader`, composition leader slot) gets slots before the normal cycle. If needed, revoke unstarted non-leader grants, newest first; started attacks finish. While a leader waits, grant no new slots to others. In a band (budget 3, troll cost 2), at most one goblin attacks alongside the troll (`CampPackTests`).
- Queue candidates are alive, able to act, not returning home, not ignoring the target, within `AttackApproachDistance` (6 m horizontal). Their own target must stay Hostile under pack policy or waiting permission is revoked. Permission allows `AttackTurnTicks` (90) to approach/start. A started `CreatureAttack` holds it until the whole action ends, even after relation changes. Death, interruption, lost conditions, or approach timeout releases the slot. `AssignPackAttackPermissionsSystem.Cleanup` records `HasStarted` after late start; otherwise the shortest attack could finish before next `Execute` and keep its slot. `StartRequestedMobAttacksSystem` rechecks `PackAttackPermissionRules.HasPermission` before start.
- Without permission, `WaitForAttackActivityData` keeps `AttackWaitDistance` (4 m): closer, back away facing the enemy; farther, approach along path facing forward; within ±0.5 m, stop and look. Backoff share 0.4, approach 1. Steering caps actual share by intent, including from running, and does not penalize backoff for facing opposite movement. `MobSituation` carries permission/distance; transitions use `HasAttackPermissionConditionData`. No circle slots: side is XZ direction enemy→creature (`EnemySideFinder`; directly overhead uses fixed `NetworkId` side). Physical capsules and `PersonalSpace` spread positions ([movement.md](movement.md)), compressing in tight spaces. A flyer (`MobSituation.IsFlying`) waits at `FlyingWaitHeight` (1.5 m, normal species hover) over enemy feet and stops only when distance and height are both within ±0.5 m. Ground mobs retain path-ground height. Old “own height” goals plus body offset ratcheted waiting bats to ~10 m above enemies (feedback 2026-10-07). Waiting remains normal path intent.
- Flyer chase (`ChaseActivityData`) targets its own approach point, not the enemy center: enemy + creature side × `StopDistance` (1.2 m), stop `FlyingStopDistance` (0.3 m). Previously bats descended over one point and waited for each other. The approach point is within `RepathDistance` (1.5 m), so it counts as an enemy goal and gets body height offset; flyer `StopDistance` over 1.5 m removes that offset. Ground chase is unchanged.

<a id="фазы-боя"></a>

## Combat phases

- Only `DecideMobBehaviourSystem` changes `MobCombatPhase` (replicated byte, absence = 0) from graph decisions. `HealthBelowConditionData.WithIncludingEqual`, `CombatPhaseConditionData`, `IsActingConditionData`, and `AllConditionsData` define transitions without a new simulation system. Entry requires queue permission and readiness of the exact selected action (`CanStartActionConditionData`), so distant leaders keep approaching instead of stopping outside queue range. `StartCombatPhaseActivityData` waits for free action/permission, starts the exact table row, and records phase. Random selection skips `IsOnlyFromBehaviour`.
- Troll at HP ≤50% finishes the current action then gives one uninterruptible roar. During windup it stands and turns toward the enemy through `TracksTargetInWindup` under the species turn cap. From active onward heading is locked; `RootedPhases` holds the body during active/recovery. Short tornado only at phase 0; long from 1. New cooldowns multiply by `MobSpeciesDefinition.LaterPhaseCooldownShare` (troll 0.75, otherwise 1), rounded up. Action durations and existing cooldowns stay unchanged. Full healing requested after return sets `MobCombatPhaseResetSelfRequest`; the phase owner consumes it and resets phase only after actual full health, avoiding a repeat roar before heal processing.

- `PackMembers.Read` requires input sorted by `NetworkId`. `GetBufferFor` returns reused internal lists: do not mutate them or retain them across `Read`. Each consuming system owns its derived membership view.

<a id="провокация"></a>

## Provocation

- User decision 2026-10-08, like an accidental Minecraft arrow: a neutral (neither side ally nor enemy) dealing direct damage becomes the victim's enemy. Personal provocation stays in `MobAttackers` until full heal, mob death, or unload, unaffected by normal forgetting. `MobAttackedBy`, `MobTarget`, and `PackTarget` carry `IsProvoked` for current target/alert. An undamaged neighbor's pack provocation uses normal memory lifetime.
- After full heal, empty `MobAttackers` retains `ClearedAtTick`: old personal provocation and pack alerts with original tick no later than cleanup cannot restore the attacker. Fresh pack signals are allowed. An old faction-hostile target remains a normal enemy. Full heal after returning home uses the same reset.
- `MobProvocation.IsProvokedBy` answers this for all readers: `TeamRelation.AreEnemies` (sight, bite, attack start) and `PackGroupRules.IsHostile` (pack target/queue) treat the attacker as an enemy. `TeamRelation.AreEnemiesBySide` checks sides only and sets `IsProvoked` on new memory.
- The victim's whole pack retaliates against an outsider: accept the signal without checking member hostility. A packmate triggers a one-on-one duel (user 2026-10-08): `PackGroupRules.CanShare` ignores provocation, the pack stays together, reject signals about its own member, and others do not intervene. Retaliation provokes the original attacker too, still one-on-one.
- Friendly faction allies never provoke. Players are normal sources: a neutral creature retaliates against them too.

<a id="линия-огня"></a>

## Shot line

- Do not shoot through allies (user 2026-10-08). `ClearShotFinder` tests target body points: random shot point (`RandomStream.RangedAim`), then centers/edges (0.7 half-size) of boxes in the same/other zone. The line runs from bow side to aim point after lead and arc lift. Blocks and non-enemy bodies block it (`BodyHitbox`, projectile-radius sphere plus ally travel during flight, capped at 1 m); enemies and invulnerable bodies do not. Calculate lead/lift for the random point; shift fallback points by the same vector. First clear point wins; if all blocked, keep the random point.
- After sight, when decision is due, `CheckMobShotLinesSystem` checks a visible target if the archer is free, has pack permission, and target is in attack range. Use decision tick so a same-tick start gets the same random point. If non-enemy bodies block every point, set `MobShotBlockedByNonEnemy`; `RangedAttackActivityData` sidesteps `StepAsideDistance` (2 m), facing the enemy at `StepAsideSpeedShare` 0.6, away from the nearest blocker (exactly on-line: choose by `NetworkId` parity). Lines blocked only by blocks still shoot as before.
- During draw, `AimMobRangedAttacksSystem` keeps the random point (`RandomAimOf`, pose only), checks line on release tick, and substitutes a clear fallback. If allies block everything, clear the point and emit no arrow (lower bow). An ally is hit only if it enters the line faster than the margin; damage/provocation follow normal neutral rules. Cost with 3 archers on a live host: aim 0.053 ms, check 0.043 ms average per tick.

- `CheckMobShotLinesSystem` uses the first tracked-projectile attack row and the species-wide maximum range, rather than selecting a ready row. Review this limitation before adding several different ranged attacks to one species.

<a id="недостижимый-враг"></a>

## Unreachable enemy

- Reachability (`MobSituation.TargetReach`) uses the last path to the enemy itself: its endpoint within `RepathDistance` of the enemy. A path to another point means Unknown.
- A truncated enemy path enters “Look For A Way” (`FindWayActivityData`, user 2026-10-05). Every 75 ticks alternate paths to the enemy itself and a random point within 5 m of its current position (`WaySearch` stream). Paths naturally end at the nearest reachable point, guiding the creature around the base. If the enemy jumps away, search near the new position. A found route returns to chase.
- After 600 ticks (20 s), enter “Give Up” (`GiveUpActivityData`): forget enemy and ignore it through `MobIgnoredTarget` for 150 ticks (5 s), otherwise it is seen again on the same ledge next tick. A hit from that enemy clears ignore and restores chase.

<a id="воспроизводимость"></a>

## Determinism

- Creature decisions do not depend on iteration order: each reads its own snapshot. Break target/attacker ties by `NetworkId`. `MobBehaviourDeterminismTests`: two 100-tick fights with the same seed match bit for bit; without enemies a different seed sends wanderers to different points; 10 idle werewolves produce at most two decisions per tick.

- `MobDecisionCostProbe` compares runs in the same Editor configuration. Its heap-growth total sums positive Mono used-heap changes on ticks without a generation-0 collection; it is not an allocation counter. Its final outcome hash does not prove tick-by-tick replay equivalence.

<a id="дом-и-случайность"></a>

## Home and randomness

- Camp/wanderer is a spawn property (`MobSpawn.WithHome`), not a species property: one species may be both. Without home, home conditions are false and return-home activity just stops the mob.
- Return home (user decision 2026-10-05): beyond tether (`FarFromHome`, werewolf 128 m; user 2026-10-05 called 32 m “far too little”), camp mobs abandon target and run home blind with `ReturnHomeShield` (invulnerability, safety duration 1800 ticks), a combat-catalog status referenced by `ReturnHomeActivityData`. State exit on arrival removes shield and fully heals. The block's status must be cataloged; `MobSettingsValidator` checks it.
- A transition calls old state's `Exit`, then new state's `Enter`. Decisions return self-effects as delayed `MobStatusSelfRequest` / `MobFullHealSelfRequest`: behavior follows status/health, so cleanup would remove normal requests before processing. Next tick, `RequestMobStatusesAndHealsSystem` at the start of `MobFeature` converts them to normal requests, sourced from the creature itself.
- Arrival means near the point in horizontal distance and height, or at a path end below the goal: paths lower airborne goals to ground.
- Randomness uses `DeterministicRandom`: patrol points use `Patrol`, state duration uses `DecisionJitter`; subject `NetworkId`, tick is decision/entry tick.

<a id="ассеты-и-инспектор"></a>

## Assets and Inspector

- Mark `[SerializeReference]` fields with `[TypeDropdown]` (`TypeDropdownDrawer`): type list, then selected type fields. `[InspectorNameForType]` provides type name/tooltip. Transition target keys use `[MobStateLink]` (`MobStateLinkDrawer`, state names from the same asset). Inspector text is simple English.
- `MobBehaviourValidator` (through `MobSettingsValidator`) blocks server startup for species without behavior, states without activities, or transitions to missing states.
- Starter graph: Editor `MobBehaviourDefaults`. `VoxTerra > Mobs > Create Mob Content` creates missing assets only, never overwrites Inspector tuning. Tests build the same graph.
