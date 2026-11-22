<a id="закрытые-вехи-и-принятые-результаты"></a>

# Closed milestones and accepted results

Results of accepted work. Order and status: [plan.md](plan.md); open work: [debts.md](debts.md). Rules describe current code; historical results below do not restore removed mechanisms.

<a id="m0-каркас"></a>

## M0. Foundation

Installed the stack, created five assemblies with one-way references, got Jenny working, and compiled the project. Current assemblies/setup: `CLAUDE.md` and `.claude/rules/project-setup.md`. Code generation: `.claude/rules/entitas-components.md`.

<a id="m1-вертикальный-срез"></a>

## M1. Vertical slice

Two Zenject context levels, 30 Hz ECS runner, stable `NetworkId`, input, movement, entity-to-view bridge, follow camera, and movement tests. This slice set the feature structure. Conventions: `.claude/rules/entitas-*.md`, `mono-entity-bridge.md`, `di-zenject.md`.

<a id="m2-первый-сетевой-билд"></a>

## M2. First network build

FishNet, `TimeManager` tick, client → server input, position replication, custom capsule collisions, and listen-server.

M2 had no prediction and sent reliable input every tick. M4 added prediction; current `Move` and `Reconcile` use an unreliable channel. Axes and look travel over the network; `Shared` calculates world direction. The bridge passes intent and state; movement stays in simulation. Current contracts: `.claude/rules/net-layer.md`.

<a id="m3-воксельный-мир"></a>

## M3. Voxel world

**Accepted 2026-08-25.** 4-bit chunk palette, Burst generation in `FloatMode.Strict`, caves and water, meshing jobs with vertex AO, box/grid collision with substeps, frame-budgeted streaming, and network seed delivery.

Current constraints in `.claude/rules/voxel-world.md`: generator parameters are absolute and independent of world height; unloading uses 2-chunk hysteresis per center; simulation radius is smaller than visual radius; a nonresident chunk returns stone; voxels live in `ChunkStore` as an agreed ECS exception.

<a id="проверки-при-приёмке"></a>

### Acceptance checks

- **[visual] confirmed:** endless movement without freezes; loading ahead and unloading behind; no seams, holes, extra walls, or covered sky; accessible caves without falling through; transparent water with the character walking on the bottom; two processes see the same terrain and each other; character mesh stays outside blocks at walls and ledges.
- **[auto]:** compilation and clean console, **73/73** edit-mode tests. Host: 2312 resident chunks (17 × 17 columns × 8 layers), 1849 meshed, 413 pool objects, 0 jobs in flight. After moving 1200 m: 954 → 2312 chunks, no growth in created object count. 789 of 3072 slots used. Three Play mode entries without undisposed native collections.
- **Two builds, version mismatch:** host `GENERATOR_VERSION = 2`, client 999. The client disconnected before chunk generation with a mismatch message. The check used `Builds/VoxTerra-badversion/` and `Builds/badclient.bat`; neither exists locally as of 2026-10-02. To repeat, build a client with a temporary version change, then restore it. The spawn warning after disconnect is a race with an already sent packet and does not change behavior.

<a id="замер-m3"></a>

### M3 measurement

Editor, player stationary, visual radius 8:

| Metric | Result |
|---|---|
| Frame / worst in one second | 2,6 ms (388 fps) / 3,2 ms |
| Simulation / `WorldService.Tick` | 0,02 / 0,09 ms |
| Resident / meshed | 2312 / 1956 |
| Drawn / created objects | 649 / 649 |
| Voxels / meshes | 48,0 / 100,8 MB |
| Draw calls | 921 |

Review thresholds: about 800 drawn chunks and 250 MB of meshes. Greedy meshing did not pay off; radius stayed 8. While running in a Development build, the user saw `worst 1s = 2–4 ms`, with one 7 ms peak and no freezes. Re-measure LOD/greedy needs when increasing radius or adding structures.

Overlay `Client/UI/DebugOverlay/`, **F3**: frame/worst second, simulation/world time, chunks/pool objects, jobs/slots, memory, draw calls, range. Services measure durations through `Shared/Diagnostics/SmoothedDuration.cs`; `Simulation.Tick`/`WorldService.Tick` markers remain for the profiler. `ProfilerRecorder` reads only draw calls and process memory; these may show dashes in release builds. On a pure client, `sim tick` is a dash because there is no server simulation.

Accepted shadows: **2 cascades, 4096 map, 100 m range** in `Assets/Settings/PC_RPAsset.asset`. F4–F7 remain debug keys; `Client` references `Unity.RenderPipelines.Universal.Runtime`. Closed mesher/shadow bugs: `.claude/pitfalls/voxel-world.md` — cascade border, waiting for 6 instead of 26 AO neighbors, a surface chunk incorrectly classified underground, invalid timing recorder in builds.

<a id="m4-персонаж-и-предсказание"></a>

## M4. Character and prediction

**Accepted 2026-08-27.** `ScriptableObject` tuning, client mirror, rollback/replay of shared `MovementStep`, `.vox` import, bone-mounted parts, server appearance, procedural feet and secondary motion, debug gizmos.

This stage used Humanoid and an external clip sampled by tick. **M6 removed the avatar, Animator, clips, and their limits.**

Current rules: `.claude/rules/character-presentation.md`. Feet keep world support points; both legs share a lift queue and phase; limb lengths come from rest pose; graphic root scale comes from shape height. Revisit IK when visible limb segments appear. Fast cadence at 6 m/s was accepted as a proportion convention; change it with speed or model.

**[visual] confirmed:** two processes with different appearances, immediate owner response, forward/side/diagonal running, jump while running, turns standing and moving, symmetric strafe, return to one support after stopping. The then-current external clip with a 0,12 m crouch limit was also accepted; this mechanic no longer exists.

**[auto] at closure:** full **204/204** run before final tuning. Then 26 locomotion/crouch regressions were added; the project compiled without errors or warnings, but those 26 were not run again as a full Unity suite at closure. Reasons and later checks: `locomotion-debug-log.md`.

<a id="m5-боёвка"></a>

## M5. Combat

**Fully accepted 2026-09-25**, including nine abilities. Initial acceptance on 2026-09-02 excluded abilities; their completion ended with parry.

Result: predicted actions with tick phases, three-slash katana combo, bow with server arrow and fast-forward, stamina dash with invulnerability frames, health, damage, death and temporary spawn-point respawn, lag compensation, team PvP, two cameras, abilities, statuses, stats, zones, and feedback.

**M5 acceptance:** two players hit a dummy and each other; immediate response at up to 100 ms ping; no snaps or teleports with 150 ms artificial delay.

Current decisions: `.claude/rules/combat.md`, `combat-presentation.md`, `content-configs.md`, `net-layer.md`:

- “Now” is `ClaimedTick`; FishNet `Tick` remains local.
- Effect timing comes from the definition, including a one-tick phase. One-tick requests join cleanup.
- Combat is in snapshot/replay; no combat clips.
- Configs reference assets; state and packets use IDs. Working values live in the combat ScriptableObject assets; `CombatCatalogDefaults` is test data only.
- Abilities use charges and cooldown only; cooldown returns one charge. Weapons are split into `MeleeWeaponDefinition`/`BowWeaponDefinition`; spawn is in `SpawnSettings.asset`; animation settings use four assets.
- The owner shows hits and parries immediately; event keys suppress confirmations.

<a id="девять-способностей"></a>

### Nine abilities

| Ability | Action |
|---|---|
| Kick | Cone: damage, knockback, interruption |
| Knife throw | Projectile along aim |
| War cry | Damage/speed multipliers for self and allies for 300 ticks |
| Second wind | Healing and status removal |
| Mark | Incoming damage multiplier for the nearest aimed target |
| Leap | Up/forward impulse along aim; content has no landing damage |
| Smoke screen | Cloud and invulnerability for 60 ticks, invisibility for 900 |
| Trap | A thrown puck creates a periodic damage/slow zone on block impact |
| Parry | One window catches one strike; `ParryStagger` response lasts 30 ticks |

`DashStrike`, `Shockwave`, and `Heal` were deleted with their temporary poses. `StrikeInterruptTicks = 4` was accepted with the milestone. Other unconfirmed numbers are in `debts.md`.

<a id="m6-тела-существ"></a>

## M6. Creature bodies

**Accepted 2026-09-29** through three checkpoints: avatar-free player → quadruped → winged creature. Player migration was checked before adding creatures.

Result: `CreatureRigDefinition` describes bones and limbs; `CreatureRigBinder` binds transforms; players and creatures use `CreatureRigView`. Avatar, `Animator`, controller, and clip machinery were removed. The player model was rebuilt in Cube World/Trove style. Closure run: **574/574** edit-mode tests.

The shared stepper supports any even leg count: girdles, lift queue, shared named-gait phase, speed-based switching. The quadruped got trot, fast paired gait, and girdle step-up jumps; the bat got an asymmetric flap and flight pose. `CreatureDebugDriver` runs creatures without AI: F11 species, F12 mode, minus/equals speed.

Current constraints: `.claude/rules/character-presentation.md`. `animationType: None` (test `Rig_ImportsWithoutAnAvatar`); rig description is tested; gait owns phase; an out-of-reach leg steps out of turn; flight is a pose mode; `HumanRestSizes` calculates human sizes.

**[auto]:** generalized biped matched bit-for-bit in nine scenarios; the test holds 6,0 steps/s forward, 5,0 sideways, and a 1,30 m stride. **[visual] confirmed:** the player kept appearance/movement, quadruped walks slopes/steps without sliding, winged creature reads as flying.

Removed code took **17 ClipPlayback tests** and **3 LimitedAnimationHipsPosition checks** with it. No replacement is needed; `StrikePlayback` tests actions. If clips are ever approved again, restore the same-pose-at-same-tick check. Open wing folding and AI movement migration: `debts.md`.

<a id="m7-мобы-и-ии"></a>

## M7. Mobs and AI

**Fully accepted by the user on 2026-10-08** after retreat and ledge-shooting fixes (“great, closing it”).

- **2026-09-29, steps 1–2:** shared `CombatActionStateMachine` and stateless deterministic randomness. Checkpoint 1 accepted: player behavior unchanged; `Stagger` blocks new actions until `PhaseEndsAtTick`. Unused `StaggerUntilTick` removed.
- **2026-10-01, step 3:** all seven combat-content steps and checkpoints К1–К3 accepted. Status is an effect container; zones hold entry/stay effects; actions hold triggered instructions and input rules; client tracks hold poses and visual instructions.
- **2026-10-02, step 4 checkpoint 2 accepted:** mob simulation/network, wolf with separate jaw/tail, bite pose, gallop; component replicator; health bar and shared combatant outlines. Old debug quadruped removed.
- **2026-10-06, step 7 checkpoint 3 accepted:** species behavior graph, vision/short sensing, chase/bite, paths toward unreachable enemies, camp mob return under a shield with full healing. Cornering, +2 ledge jump, feet/hitboxes, and death scattering fixes accepted. Ignore after failure: 5 s; glider crash: 3 s stagger.
- **2026-10-06, step 8 accepted:** dynamic packs of compatible nonhostile species, shared enemy memory, attack queue, backward retreat. Type hitboxes/factions are separate from actual size and player PvP teams.
- **2026-10-07, step 9 accepted:** seeded 6–8 mob camps, hidden roamers, unloading, and shared recovery memory in ECS. Each kill resets it; any player in camp bounds plus one chunk XYZ pauses it. Fixed target memory after death/respawn and client hit shape. Restored normal 27000 ticks / 15 minutes after acceptance; accelerated testing does not validate normal-duration balance. Memory stays in RAM until M12.
- **2026-10-08, steps 5–6б:** accepted voxel A*, connectivity graph, gap jump, climbing, player swimming/diving with breath, glider, and updraft. Shared movement geometry defines traversability; flight near enemies uses bounded volume search. The user confirmed the earlier step 5 manual check.
- **2026-10-08, step 10:** melee Wolf, flying Bat, and Goblin Archer (ID 3) built from data. Goblin fires shared Arrow through GoblinBowShot (302). Lead aim, head/torso box aim, deflection, and embedded arrows are included. Mob projectiles/zones replicate without a source-player bridge.
- **2026-10-08, final fixes:** goblin swims, climbs 6 blocks, jumps gaps, and chases a diving player. Attackers are remembered until full healing: nearest visible attacker → fresh remembered attacker → normal nearest enemy. Provocation and ally line-of-fire protection accepted. A started shot finishes as the target closes in; backward retreat is allowed. A partial ledge path uses the reachable edge; after retreat ends, the archer can shoot from the reached distance. Swimming hit shape matches history/prediction.

Wolf: `WolfBite` id 301, creature team 255. Temporary F2 spawns a mob 6 m ahead; `MobBrain` chooses behavior; `StartRequestedMobAttacksSystem` executes the bite request.

Tail accepted visually on 2026-10-02. `TailAnimationSettings` defaults in `Wolf.asset`: 25° lift at 5 m/s, 20° deflection at 180°/s, 6° sway, 0,15 s smoothing. Eyes are bright through tint: the material is not emissive; without bloom this is only bright tint.

<a id="проверки-при-приёмке-1"></a>

### Acceptance checks

- **[visual]:** the user accepted all steps and final ledge-shooter regression #11/#20. [Test course](../../Documentation/debugging.html#mob-course) scenarios remain for regression checks.
- **[auto], 2026-10-08:** full EditMode **1923/1923**, failed/skipped/inconclusive **0**, **37.55 s**. Included PathGraphTests **9/9**, PathSearchTests **19/19**, RangedMovementTests **9/9** (including L geometry and #11/#20), RangedMobTests **56/56**. Before the fix, geometry reproduced stopping; afterward both archers retreat and fire.
- **Windows Development:** `build_da55e4b45006` — Succeeded, **49.188 s**, **190985561 bytes**, **0** errors, **5** existing warnings. Four real bundles and compiled Shared.dll contain fixes; **0** content errors; generator **8**. Normal Windup/ParryWindow/ParryRecovery **36 / 30 / 29** restored in Editor/build. Temporary long windows do not validate normal timing balance.
- **Accepted budget:** **40 alive / 12 aggressive mobs at 30 Hz**. Live Editor host: mean tick **1.49–1.66 ms**, p99 **3.0–3.7 ms**, isolated spikes up to **10.8 ms**. Mass target loss: mean **1.36 ms**, worst **6.85 ms**. Windows build tick time was not measured. After the ledge fix, 8 independent NoRoute requests: median **0.1555 ms**, p95 **0.433 ms** over 30 warm samples.

Current contracts: [navigation.md](../rules/navigation.md), [mob-behaviour.md](../rules/mob-behaviour.md), [movement.md](../rules/movement.md), [combat.md](../rules/combat.md). Deferred graph limits, mob breath, and disk camp memory remain in [debts.md](debts.md); M7 acceptance does not close them.

<a id="система-поз-и-анимаций"></a>

## Pose and animation system

**Э1–Э10 accepted by the user; plan closed 2026-10-13.** Player, goblin, wolf, and Bat use shared IPoseLayer/PoseFrame/PoseComposer. Separate pose apply/clear branches were removed. Winged has 13 layers. Current contracts: [character-presentation.md](../rules/character-presentation.md), [combat-presentation.md](../rules/combat-presentation.md). Reasons: [presentation decisions](../decisions/presentation.md).

PoseTrack describes actions, exact cycles, blending, and climbing transitions; owners provide clocks and anchors. Preview uses the runtime executor, weapon selection, sliders, and handles; Undo/Redo and Revert saved return to the last saved version. Glider is a separate replaceable model with grip points. FootPlacement is split into shared pair memory, calculations, and Ground/Air/Landing/StepUp scenarios with a pure query.

**[auto], 2026-10-13:** final EditMode **2151/2151, 42.73 s**. Bat migration comparison before separate wing pitch: maximum **0.0000022161 m / 0.000215841°**, all **2 332 690** clock/weight fields matched exactly. Wolf: **0.0000028 m / 0.0000330224°**, all **2 022 258** clock/weight fields matched exactly. Existing tolerances were not widened; random baseline differences were not overwritten. **[visual]:** the user accepted the full plan and separate RootPitchDegrees = −15° to reduce the inner wing gap; meshes and rig were unchanged.

<a id="m8-крупный-монстр"></a>

## M8. Large monster

**Closed by the user on 2026-10-21.** Accepted the troll leader, its melee moveset, closed goblin gangs, the spearman, goblin throw, and the roar/second health phase. Step acceptance: body/overhead strike 2026-10-17; melee, gangs, and spearman 2026-10-19; throw 2026-10-20; final roar pose and milestone closure 2026-10-21.

- Troll species 4 uses its own normal-height rig at x2 scale, voxel parts, a spring belly, a separate jaw, and shared procedural poses. Its analytical movement body and torso/head hit shapes have separate roles; the head weak spot is x1.5, with action-phase shapes for lowered or displaced poses.
- The attack table supplies overhead strike, swing, belly flop, short/long tornado, goblin throw, and mandatory roar. Only configured windows allow interruption; swing can be parried, other troll attacks cannot. All simulation remains server-owned at 30 Hz.
- Camps are closed spawn groups, with weighted compositions and optional leaders. Roamers use separate dynamic groups. Gang attack budget 3 combines troll cost 2 and goblin cost 1; the leader takes unused permission but waits for started attacks. Goblin archers/spearmen are selected equally in goblin camps/gangs.
- Spearman species 5 has a parryable thrust and fixed-heading charge, with distinct hit, miss, and wall outcomes. Goblin throw keeps the thrown character as a mob, with a scruff hold, shared body flight, one enemy hit, and landing damage/stun. The hand reaches the selected goblin; the body follows the hand after grab.
- At HP <=50%, the troll finishes its action and roars once, uninterruptibly, through the existing behavior graph. A 3-block wave pushes/interruption without damage; the living gang receives a status. Phase two uses long tornado and new attack-row cooldowns x0.75, rounded up. Full home healing resets the combat phase.
- **Accepted normal balance:** 600 HP; roar phases 45/3/72/0 ticks (4 s total), including 60 recovery ticks of held roar and 12 ticks returning to stance; gang buff 900 ticks (30 s), speed x1.2 and damage x1.25. Roar tracks during preparation at the species turn cap, then locks heading. Pose leans back 45 degrees, thrusts forward 25 degrees, sways the head, and extends head/jaw 0.25 world m during the roar. These are normal values, not temporary test settings. Earlier test cooldowns/composition weights were restored at their step acceptances.
- The shared pose composer drives the jaw and body-local head offset. Status tint/rising voxel sparks, phase tint, shockwave, and strike markers read replicated state through shared presentation paths. Phase hitboxes were remeasured from the displayed geometry; ordinary mesh intersections remain allowed.

**[auto], 2026-10-21:** full EditMode **2704/2704**, no failures/skips. Windows Player and Dedicated Server both **Succeeded, 0 errors**, with existing warning counts **151/159**. Both built content packages contain matching 600 HP, 45/3/72/0 phases, 900 buff ticks, and 0.125 normal-height head offset (0.25 world m). Final reports, pose frames, before/after jaw measurements, and build-content checks: `Logs/Codex/2026-10-21/RoarHead/`. These are recorded checks from implementation, not new runs performed by the documentation closure.

Current contracts: [mob-behaviour.md](../rules/mob-behaviour.md), [combat.md](../rules/combat.md), [character-presentation.md](../rules/character-presentation.md), [combat-presentation.md](../rules/combat-presentation.md). The unreproduced turning jitter and deferred player-count scaling remain in [debts.md](debts.md); closing M8 does not resolve unrelated debts. The closed step plan is retained in git history.

<a id="m9-сессия-и-меню"></a>

## M9. Session and menus: accepted steps

Steps 1–5 were accepted by the user on 2026-10-24 to 2026-11-22. The remaining steps are in [plan.md](plan.md#m9-сессия-и-меню).

- **Step 1, rework R07–R09 (2026-10-24):** predicted player state grouped by feature with a schema test; player presentation reads the entity through one reader, appearance and look became replicated components; the player bridge has no SyncVar, `PlayerPredictionRunner` runs the step, and `PlayerStartingStateWriter` writes the starting state for server and client. EditMode 2722/2722.
- **Step 2, session lifecycle with R03 and R29 stage 3 (2026-10-25):** scenes Bootstrap → Menu → Gameplay, session coordinator with one clean exit, profile GUID + nickname, `Authenticator` handshake (build version, replication schema fingerprint, combat content hash), dedicated server arguments. [auto] EditMode 2772/2772; menu → host → leave → host with another seed without errors or native leaks; `AlreadyConnected`, `HostClosed`, version mismatch, `ServerFull`, and `NoAnswer` checked with an Editor host plus a Windows client and on a dedicated server. A killed client stays online for the FishNet remote client timeout (about 60 s), so a quick rejoin gets “Already connected”.
- **Step 3, UI foundation and MVVM (2026-10-25):** UI Toolkit theme, pixel fonts, screen stack and cursor ownership, Minecraft-like main menu, saved server list, closed host world opened by Invite friends, Esc menu, end-of-session screens; every screen is a View + ViewModel. [auto] EditMode 2824/2824; [visual] fonts, button states, keyboard navigation, pause dim, layout accepted.
- **Step 4, character editor mechanism (2026-10-26):** `AppearanceSet` as indexes into a `CharacterRace`, server validation per profile GUID, `CharacterStage` preview before spawn, palette submenu, color groups per vertex. [auto] EditMode 2831/2831; Editor host: editor before spawn, rejection of an invalid race, live change. Known limit: answers carry no request id, so the editor sends one request at a time.
- **Step 5, race content (2026-10-26 to 2026-11-22):** human, orc, wolf beastfolk, and lizardfolk, first at 1/16 m and then upgraded to 1/32 m detail with taller body proportions, finger hands, clawed wolf hands, wolf markings, and race loincloths. Art decisions: [race-art-log.md](race-art-log.md). Last recorded run: EditMode 2951/2951 (2026-11-22).

<a id="post-translation-refactor"></a>

## Comment translation and follow-up refactor

**Accepted by the user on 2026-10-24.** All nine comment-cleanup blocks and string translation are complete. The follow-up review covered 80 inventory rows: 71 implemented, eight rejected, and weapon grip query extraction deferred in debts. Clearer names, separate validation/pose/math/preview responsibilities, standalone type files, and focused test helpers preserve gameplay, arithmetic order, network formats, balance, and asset references. Naming preferences are in `code-style.md`; current ownership is in the area rules.

**[auto], 2026-10-24:** fresh Editor compilation; EditMode **2705/2705**, 56.48 s (baseline 2704/2704, 58.8 s; one validation case split); stable Jenny output across 144 files; 242 authored asset hashes unchanged; 179 ScriptableObjects/489 managed references and six prefabs loaded without missing types/scripts. Editor host reached one player, 449 chunks, and 13 mobs including a requested troll; no new warnings/errors through Play exit. Windows x64 Development/Mono build succeeded, **0 errors, 151 warnings**, 193304627 bytes, 67.27 s. The first build hit a transient Win32 IO 1224 settings-file lock; retry succeeded, with no package/config workaround. No separate-client check is claimed by this pass.

The user closed the remaining visual acceptance. No balance or pose-reference values changed. Independent code reviews and mirror/link/navigation/whitespace checks passed. Local evidence: `Logs/Codex/2026-10-24/post-translation-refactor/`. Live agent-hook loading remains a separate debt; payload tests do not prove loading.

<a id="string-constants"></a>

## Code-dependent strings as named constants

**Accepted by the user on 2026-10-25.** Serialized field paths use `nameof` constants in their owners (`internal`, visible to Editor and Tests); third-party fields keep editor-local constants. Shader names and properties live in `Client/Presentation/ShaderNames` and `ShaderPropertyNames`. Test reflection on project members became direct `internal` calls; FishNet `SerializeComponents` goes through `Tests/Infrastructure/NetworkBehaviourLinker`. Object names come from their creators. Tests load content through `Tests/Infrastructure/TestContentFinder` (`GameplayAssets`, species, bodies, weapons, and actions by id); `TestAssetPaths` keeps only what no reference reaches. New contracts: `MobSpeciesIds`, troll and goblin spear action ids and `GOBLIN_RALLY` in `CombatContentIds`. Tests reference EntryPoint. Rules added: no reflection in game code, Unity null checks, `readonly` struct members, invariant number formatting, `using` aliases for Unity name clashes.

**[auto], 2026-10-25:** compilation without errors; EditMode **2731/2731**; combat content hash `7053633448104944857` unchanged. Deliberate path loads remain where a test checks that a reference points at that exact asset (`WolfAssetTests`, `TrollCombatTests`).

<a id="архив-планов"></a>

## Plan archive

Closed step-by-step plans were deleted; originals are in git:

| Plans | Commit |
|---|---|
| M0–M3, `plan-01` … `plan-04` | `88a1ec9` |
| M4, `plan-05` and `plan-06` | `c218718` |
| M5, `plan-07-combat.md`, `plan-08-abilities.md`, `plan-09-configs.md` | Git history |
| M6, `plan-10-creature-bodies.md` | `213b6cc` |
| M7, `plan-11-mobs-and-ai.md` and `plan-12-combat-content-model.md` | Git history |
| Pose and animation system, Э1–Э10 | Git history |
| M8, `plan-m8.md` | Git history (earlier steps); final state summarized above |

Examples:

```
git show 88a1ec9:.claude/docs/plan-04-streaming-world.md > plan-04.md
git show 213b6cc:.claude/docs/plan-10-creature-bodies.md > plan-10.md
```
