<a id="план-реворка-кода-cubepg"></a>
<a id="план-реворка-кода-voxterra"></a>

# VoxTerra code rework plan

Undone rework items from the code audits, with files, reasons, proposed work, and acceptance. Execution order: [plan.md](plan.md). Items marked **Decide** need a user choice first. Line numbers refer to the audit source commit `b01d0265`.

<a id="охват-и-границы-доказательств"></a>

Evidence: **Checked** = the cited code was reread; **Read** = an area pass read it; **Risk** = a derived consequence, not reproduced. **P1/P2/P3**: contract first / significant maintenance / local or conditional. **S/M/L**: small / medium / separate large stage (relative size).

<a id="как-выполнять-принятый-этап"></a>

How to execute an item: end with a separately verifiable result and a small diff; state the contract to preserve first; do not mix a bug fix with moving methods; preserve calculation order and compare output for arithmetic or locomotion. Component changes: compile → Jenny → compile. SerializeReference, namespace, and Unity type changes need asset/.meta migration; network contract changes need reserialization and a build. [auto]: compile, relevant tests, smoke after composition changes, builds for affected contracts. [visual]: hand to the user with “normal → test” values. Update rules, decisions, both doc sets, and the site within their roles.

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

Rule candidate: one orchestrator with pure stages keeps “one owner per state” but may become a god class; ownership by role/phase with documented transitions is weaker locally. Weakening the rule is agreed separately.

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

**Decide (linked):** allow `static` for pure formulas with no state and no collaborators (shorter constructors, one call form; the rule then needs a per-case judgment), or keep the current rule.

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

`WorldService`, `ChunkStore`, `PathGraph`, and `WorldSeed` are bound as singles; `IWorld` arrives through constructors in 108 files. Personal islands come with M17 ([plan](plan.md#после-mvp)).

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

**P2 · L · Read. Extends the “Held weapon, M10” item in [debts.md](debts.md).**

Not named in that debt: `ComboIndex` means the slot number for abilities (`abilities.At(action.ComboIndex)`); the owner step derives the playing definition from (ActionId, ComboIndex, loadout) while the server uses `DefinitionId`; `AbilityRules.cs`:27–109 has six switches over three slots; `KatanaHitPredictor.cs`:119 predicts only `CombatActionId.Katana`; `SynchronizeCombatFeedbackSystem.cs`:160–163 and `BridgeCombatContent.cs`:19–20 hard-code katana and bow. A third weapon touches at least eight places; a fourth slot about eight switches plus state, snapshot, and serializer.

**Work to plan:** the owner step reads the definition by `DefinitionId` from its catalog; the slot is its own field; slots are an indexed fixed buffer; “what can cancel this” and “predicted by the owner” are definition data; the hit predictor is named for the mechanism.

<a id="r53-реестр-частей-и-данные-рас"></a>

### R53. Part id registry, stable appearance keys, race data

**P1–P2 · M · Read; id numbers counted in the manifests. Decide.**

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

Separate player and humanoid-mob code keeps networking, appearance, and aim differences but needs two fixes per pose change; a shared executor with adapters must model camera aim against server aim. Decide before the next armed humanoid.

**Work:** an explicit animation kind in the species; creature attacks on `PoseTrack` before the second quadruped attack; layers that declare their own reset and advance, with assets storing only differences from the default order; a shared combatant body (render parts, hit reaction, flash, rig smoothing) with three animators: player, humanoid mob, creature.

**Acceptance:** pose baseline tests unchanged; [visual] player, goblin, troll, wolf, bat.

<a id="r55-редакторные-рецепты-поз"></a>

### R55. One-time Editor pose recipes

**P3 · S · Read; drift of numbers not compared. Decide.**

About 1200 lines in `Editor/Mobs` (`TrollMoveTracks`, `TrollThrowTracks`, `TrollStrikeTrack`, `TrollRoarTrack`, `GoblinSpearTracks`, `GoblinCarriedTrack`, gait settings) run only when the asset is missing. After the first Inspector edit they no longer match the game but look like the source. Combat content already dropped production recipes ([content-configs.md](../rules/content-configs.md)).

**Decide:** delete them and keep the assets, or move them to tests as isolated data.

<a id="r56-ввод-через-действия"></a>

### R56. Input through actions

**P2 · M · Read.**

`DesktopKeyBindings` reads keys directly (`keyboard.wKey.isPressed`); no `InputActionAsset`; seven more places read `Keyboard.current`; mouse sensitivity is a constant; Back is only Esc. Risks by reading, not measured: jump is read only as held, so a press and release between two ticks is lost; `PressedInputBuffer` keeps one time stamp for all buttons; the click that recaptures the cursor may enter the buffer as an attack.

**Work:** an action asset with Gameplay, UI, and Debug maps; `DesktopKeyBindings` reads actions; Back is an action; rebinding saves as JSON overrides.

<a id="r57-навигация-интерфейса"></a>

### R57. UI navigation

**P3 · M · Read.**

Views reference each other directly (`EscapeMenuView` → `InviteFriendsView`, `CharacterEditorViewModel`; `ServerListView` → three other views). The editor opens through a view-model `IsOpen`, the rest through a view `Open()`: two paths. View models call `Application.Quit` and hold `CharacterStage` and `Contexts`. HUD (vitals, crosshair) uses IMGUI while menus use UI Toolkit. UI text is hard-coded in views and view models.

**Work:** a navigator with screen keys; view models receive interfaces (`ICharacterPreview`, `IAppExit`); plan the HUD on UI Toolkit for the HUD step.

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

**P3 · M · Read. Pure moves with no code change, one commit per area.**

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

<a id="r64-правила-требования-отдельно-от-справки"></a>

### R64. Rules: requirements apart from reference

**P2 · L · Checked (sizes). Decide.**

Rules total 351 997 bytes. One edit under `Client/Presentation/Characters` loads about 134 KB (`character-presentation` 64 835, `combat-presentation` 48 680, plus bridge and style rules). Rules hold dated history and content numbers, against [documentation.md](../rules/documentation.md).

**Decide:** each rule keeps contracts, owners, bans, and order with no dates and about 12 KB at most; implementation description and content numbers move to a reference file opened by link or are replaced by a pointer to the asset; overlapping `paths` are separated. Missing rules: tests.

<a id="r65-проверки-документации-и-зеркала"></a>

### R65. Documentation checks, mirrors, hooks

**P2 · M · Checked (script, one hook matcher). Decide the mirror option.**

- `check-agent-docs.ps1` compares mirror text and file existence only. It drops `#anchor` before checking; anchors of 892 links are unchecked, and numbered anchors such as `сделать-1` shift when a section is inserted.
- Not checked: that a rule `paths` glob matches any file, that named classes exist, line and file size, dates in rules.
- The two agent doc sets are a hand-made byte copy of about 1 MB. The normalization hides references to the other agent's folder: one set's style log calls scripts that exist only in the other set's tools. The character-art skill has no pair.
- One reminder hook matches only `Bash`, while the session's main shell is PowerShell. “Live code-documentation hooks” is still open in [debts.md](debts.md).
- Evidence referenced in plans and debts lives under ignored `Logs/` and exists on one machine only.

**Work:** add checks for anchors, globs, backticked identifiers (with an allow list), size limits, and dates in rules. **Decide:** generate one doc set from the other with a script, or keep hand copies. Add PowerShell to the hook matcher and verify hooks live.

<a id="r67-малые-локальные-правки"></a>

### R67. Small local fixes

**P3 · S each · Read unless marked.** Each bullet runs with the step of the item it names.

- `WorldSeedMessageTests.cs`:14 uses `GENERATOR_VERSION = 7`; the code constant is 8 (Checked). **With R33.**
- `simulationTick` is stored as `int` and cast to `uint` in 64 of 65 reads. **With R32.**
- `AdvanceSimulationTickSystem` has an optional clock; a lost binding silently starts a private time axis. Make it required. **With R32.**
- Linear lookups on hot paths: `CombatCatalogData` by id (lines 129–133, 166–170), `MobSettings.SpeciesById`, views by `NetworkId` in both registries, `ActionHitRecords.WasHit`. **With R36.**
- `SynchronizeCombatFeedbackSystem` sends through `NetworkManager` itself while the other sync systems use `ICombatVisualSender`: two send paths. **With R39.**
- `AppearanceSetSerializer.cs` lies in `Bridges` and holds a message serializer. **With R41.**
- `EntityReplicator.ApplyOrKeep` buffers packets before the mirror exists with no bound. **With R33.**
- `SendLastingCombatVisualsToNewPlayersSystem` collects and sorts every tick with no new players. **With R36.**
- `PredictedProjectileBuilder.cs`:58–73 predicts only the first firing tick of an action. **With R40.**
- Server frame rate cap is 500 at a 30 Hz simulation. **With R32.**
- `MobView.Update` resets the stagger pose of a dead creature every frame, through a `foreach` over an interface list. **With R54.**
- `MobFactory` and `PlayerFactory` validate content in constructors; move to an explicit step before network start. **With R34.**
- `ChunkStore._paletteSizes` is written and never read; `ChunkStages.Of` throws on a missing record. **With R43.**
- `RemeshNeighboursOf` queues without a duplicate check, past the priority order. **With R43.**
- `ParallelPathfinder.Find` allocates an array per call. **With R50.**
- `StageCharacter.cs`:72–76 loses tick precision after hours; `MouseLook.Yaw` grows without wrapping. **With R56.**
- `CharacterEditorViewModel.Done` waits for the server answer with no timeout. **With R34.**
- `SpawnWorldMobsSystem.cs`:325 ties the random key to `GetHashCode`; `MobBehaviourState.StateIndex` is an index, and M12 saves need a state key. **With R51.**
- Broken indents after the mass static migration: `CombatActionState.cs`, `CombatPoseTime.cs`, `ActionFiring.cs`, `CombatTargetPicker.CompareTargets`. **With R41.**
