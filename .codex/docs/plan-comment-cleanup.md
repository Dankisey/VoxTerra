# Code comment cleanup and translation plan

Updated: 2026-10-24. Blocks 1–9 of the comment cleanup are complete. String translation is complete; live hook loading remains unverified.

## Scope and rules

The goal is less commentary and clearer agent documentation, not a literal translation of every comment.

- Change comments and agent documentation only. Renames and method splits require separate approval; record candidates without implementing them.
- Remove comments that repeat code or existing documentation. A non-obvious reason goes to agent docs by default; keep it in code only when it means nothing away from that line. Wanting a comment is a reason to record a rename/split candidate.
- Move useful missing contracts into existing thematic rule sections in both agent mirrors. Split a section only when needed; avoid duplicate facts.
- Write project text in simple, concise English. Use common technical terms. Discuss tasks in the user's language in chat.
- Preserve executable code, identifiers, strings, directives, serialized data, and public contracts.
- Exclude generated code, third-party code, HTML documentation, and archived documents. User-facing strings and log messages are outside this comment pass.

The user approved implementation of all nine blocks.

## Logical blocks

Character counts and usage estimates below come from the original inventory; file counts include the reviewed inventory refresh. Files are assigned to one block; relevant tests follow their area. Character counts cover Russian comments before cleanup, not total source text.

| Block | Area and order within the block | Files | Russian comment characters | Original usage estimate | Status |
|---|---|---:|---:|---:|---|
| 1 | Foundation: ECS infrastructure, randomness, startup, input, UI, camera, selected tests | 91 | 27,944 | 1–2 pp | Done |
| 2 | World: storage and generation → meshing and shaders → streaming/cache → navigation and tests | 112 | 47,815 | 1–2 pp | Done |
| 3 | Movement: player simulation → movement capabilities, breath and dodge → tests | 75 | 42,912 | 1–3 pp | Done |
| 4 | Combat: definitions → actions and effects → health, statuses and projectiles → tests | 288 | 137,084 | 4–7 pp | Done |
| 5 | Networking: contracts and serialization → bridges → replication and prediction → tests | 68 | 26,847 | 1–2 pp | Done |
| 6 | Mob AI: behavior → packs and spawning → steering → tests | 125 | 49,231 | 2–3 pp | Done |
| 7 | Presentation: character/creature rigs → poses and locomotion → combat visuals and effects → tests | 354 | 187,163 | 6–10 pp | Done |
| 8 | Editor: content authoring → pose/character tools → world and VOX tools | 102 | 54,128 | 2–4 pp | Done |
| 9 | Tools and agent scripts: import/export and generation tools → hook/helper comments | 36 | About 33,000 | 1–2 pp | Done |
| Total | All nine blocks | 1,251 | About 606,000 | See cost notes below | 9/9 blocks done |

“pp” means percentage points of the weekly usage allowance. These are rough estimates from before the stricter deletion policy and shared hook work. They are not measured costs per block.

## Completed work

- [x] Blocks 1–3: inspect all comments in the selected 278 files, including English comments.
- [x] Remove redundant comments; keep essential short English reasons.
- [x] Move missing contracts into existing sections of both agents' rules.
- [x] Record rename and split candidates without changing identifiers or method boundaries.
- [x] Add the code-documentation reminder to both agents and test its payload handling.
- [x] Verify unchanged non-comment tokens, strings, and directives; run fresh Editor compilation and documentation checks.
- [ ] Verify that the running agent hosts load and fire the new hook. Payload tests alone do not establish this; Codex hook trust review remains pending.

| Block | Files reviewed | Comment fragments before | After | Removed |
|---|---:|---:|---:|---:|
| Foundation/input | 91 | 468 | 23 | 445 |
| World/navigation/shaders | 112 | 708 | 6 | 702 |
| Movement | 75 | 584 | 6 | 578 |
| Total | 278 | 1,760 | 35 | 1,725 (98.0%) |

A fragment is a lexer comment, not necessarily a paragraph or a line. The cleanup counts include English comments; the inventory character counts above cover Russian comments only.

### Documentation and hook

Contracts were added to the existing rules for [networking](../rules/net-layer.md), [content loading](../rules/content-configs.md), [debug views](../rules/mono-entity-bridge.md), [tick and randomness](../rules/entitas-systems.md), [camera](../rules/combat-presentation.md), [world](../rules/voxel-world.md), [navigation](../rules/navigation.md), [combat input](../rules/combat.md), and [movement](../rules/movement.md).

The [code-docs reminder](../hooks/code-docs-reminder.py) uses rule paths and matching sections to remind agents to maintain both mirrors when a contract changes. It also repeats the [minimal-comment policy](../rules/code-style.md#readability). It neither writes documentation nor blocks edits. Computed paths and unusual write commands may escape detection; a rule-level link is used when no section can be identified. See [documentation rules](../rules/documentation.md) for hook maintenance.

### Verification, 2026-10-21

- Roslyn comparison passed for 272 C# files, including disabled branches and directives. Shader token/literal comparison passed for 6 files. Non-comment content was unchanged.
- Fresh Unity Editor compilation completed without errors; compiled assemblies were newer than the selected source edits. Console error count was zero.
- Both hook implementations passed 78 subprocess fixture executions in total. Live host loading remains unverified.
- Mirror, local-link, and whitespace checks passed. At cleanup completion the checker covered 44 mirror pairs, 17 rules, and 746 Markdown links; adding this plan changes those counts.
- No rename, method split, gameplay test run, or manual gameplay acceptance is claimed by this comment pass.

Local audit evidence is under `Logs/Codex/2026-10-21/comments-first-three/`: `baseline.json`, source snapshots in `before/`, `result.json`, `token-check-result.json`, and `hook-tests/results.json`. Logs are local evidence, not tracked project documentation.

### Block 4, 2026-10-24

Five Claude Code workers took disjoint file sets: combat core (91), actions and abilities (41), health/status/projectile/zone/effects (82), and combat tests (37 + 37). `StaggerStarsLifecycleTests.cs` was added: it was missing from the inventory and had one comment.

| Part | Files | Comment lines before | After |
|---|---:|---:|---:|
| Combat core | 91 | 775 | 0 |
| Actions and abilities | 41 | 233 | 1 |
| Health, statuses, projectiles, zones, effects | 82 | 554 | 2 |
| Tests | 74 | 639 | 1 |
| Total | 288 | 2,281 | 4 (99.8%) |

Block 4 counts comment lines (each `///` line counts once), not lexer fragments as in blocks 1–3. Kept: the one-tick fall formula in `ProjectileFall`, the discrete flight-time derivation in `BodyThrowArc`, the top-face ray offset in `AimedTargetFinder`, and the ownership order in `ParrySparkPresentationTests`.

Workers proposed 53 doc facts. About 45 were moved into [combat](../rules/combat.md), [content configs](../rules/content-configs.md), [feature order](../rules/entitas-features.md), [combat presentation](../rules/combat-presentation.md), and [debug views](../rules/mono-entity-bridge.md); duplicates and low-value test notes were dropped. `combat.md` also got a correction: hit records are keyed by instruction index too. Two findings went to [debts](debts.md): zone order tie-break and katana test defaults drift.

Checks: Roslyn token comparison passed for all 288 files; only block files changed; `git diff --check` is clean; fresh Editor compilation rebuilt `_Project.Shared` and `_Project.Tests` with 0 console errors and warnings; agent and HTML doc checks passed (44 mirror pairs, 794 links). No rename, split, or gameplay test run is claimed.

Usage, Claude Code counters read by the user: 5-hour 2% → 60% (+58 pp), weekly 26% → 31% (+5 pp); about 15 minutes. Blocks 1–3 were measured on the Codex counter, so the two are not comparable.

Evidence: `Logs/Codex/2026-10-24/comments-block4/` (`baseline.json`, `before/`, worker notes, `token-check/`, doc edit scripts).

### Block 5, 2026-10-24

Three Claude Code workers: shared network code (37 files), client/server network code (19), network tests (12). No network file was missing from the inventory.

| Part | Files | Comment lines before | After |
|---|---:|---:|---:|
| Shared network code | 37 | 296 | 0 |
| Client/server network code | 19 | 107 | 0 |
| Network tests | 12 | 61 | 0 |
| Total | 68 | 464 | 0 |

Workers proposed 28 doc facts; 25 were moved into [networking](../rules/net-layer.md), [world](../rules/voxel-world.md), [systems](../rules/entitas-systems.md), and [combat presentation](../rules/combat-presentation.md). Dropped: index loops in hot paths, an unverified FishNet SyncVar order claim, and a pool warm-up test note. One removed comment was wrong: `PlayerNetworkBridge.Move` stores the command for server combat systems, not for observers.

Checks: Roslyn token comparison passed for all 68 files; only block files changed; `git diff --check` is clean; fresh Editor compilation and agent/HTML doc checks passed.

Usage, Claude Code counters read by the user: 5-hour 60% → 82% (+22 pp), weekly 31% → 33% (+2 pp); the start includes the block 4 commit.

Evidence: `Logs/Codex/2026-10-24/comments-block5/`.

### Block 6, 2026-10-24

Three workers reviewed behavior (39 files), mob/pack/spawn/steering (63), and AI tests (23).

| Part | Files | Comment lines before | After |
|---|---:|---:|---:|
| Behavior | 39 | 260 | 3 |
| Mob, packs, spawning, steering | 63 | 289 | 10 |
| AI tests | 23 | 121 | 3 |
| Total | 125 | 670 | 16 |

Missing contracts were added to existing behavior, systems, and content rules: intent lifetime, attack distance metrics, attacker clocks, borrowed pack lists, first-row shot checks, spawn indexes/bounds/occupancy, and conservative visibility. The AI cost probe records heap growth, not allocation counts; its final hash is not a replay proof. Duplicate facts, general authoring advice, and fixture-local setup details were not copied into rules. `MobAimPoint` field roles were already covered by combat presentation.

Removed inaccurate comments: unknown reachability can satisfy inverted `TargetInReachConditionData` when a target exists; `SpeedShare` is not limited to one; flyer arrival explicitly checks height. Behavior was preserved.

Evidence: `Logs/Codex/2026-10-24/comments-block6/` (`baseline.json`, `before/`, worker notes, `result.json`, `token-check-result.json`). Numeric usage counters were not supplied. Compilation and combined documentation checks are recorded below for blocks 6–8.

### Block 7, 2026-10-24

Three workers reviewed creature/mob presentation, shared rigs and tests (109 files), character presentation (142), and combat presentation (103). Comment lines: 971 → 12, 1,138 → 18, and 534 → 18; total **2,643 → 48**. The initial line heuristic counted one multiplication continuation as a comment; the corrected count excludes it.

Missing contracts were added to existing presentation rules: rest capture, serialized rig/part identity, independent target channels and axes, planted/rendered foot state, empty-hand targets, clock domains, pose-reference boundaries, bite endpoints, exact action references, bounded visual catch-up, phase-mask compatibility, and mesh crossing assumptions. Zone visual expiry was added to networking. Broad fixture descriptions and already documented ownership rules were omitted. Removed stale claims about pelvis exclusion, draw-call count, a void method returning false, and disk sampling density.

Evidence: `Logs/Codex/2026-10-24/comments-block7/` (`baseline.json`, `before/`, worker notes, `result.json`, `token-check-result.json`).

### Block 8, 2026-10-24

One worker reviewed 102 Editor files: **662 → 13** comment lines. Missing VOX import/cache contracts went to existing art pitfalls; asset ownership labels and config packing to content rules; preview rewind, borrowed worlds, moved roots, handle coordinates, and cosmetic throw limits to presentation rules. Existing tuning, ID reservation, shader, and art-reload contracts were not duplicated.

Evidence: `Logs/Codex/2026-10-24/comments-block8/` (`baseline.json`, `before/`, worker notes, `result.json`, `token-check-result.json`).

### Combined verification, blocks 6–8

- Roslyn comparisons passed for all 581 C# files, including literals, directives, and disabled branches; executable content is unchanged.
- Fresh Editor compilation completed with zero errors and warnings. Shared, Client, Server, Editor, and Tests assemblies are newer than all selected source edits; timestamps and console evidence are under block 6.
- Mirror, local-link, HTML navigation, and whitespace checks passed. No gameplay test run, pose-reference regeneration, asset/balance change, or manual gameplay acceptance is claimed.
- Pose principles remain unchanged: anticipation, timing, arcs, support/center of mass, reach, follow-through, and secondary motion use identical code and data.
- Numeric usage counters were not supplied; the user reported sufficient allowance. All three blocks took about 9 minutes including inventory, documentation, and validation. This is elapsed work, not an allowance or money measurement.

### Block 9, 2026-10-24

The refreshed inventory contains 36 files rather than the original estimate of 27: nine Blender/VOX Python scripts, ten generator C# files, three PowerShell scripts, eight agent hooks, three Claude helpers, two authored generator projects, and the Jenny launcher. Three files had no comments and remained unchanged. Two workers reviewed art scripts and replication tools; the coordinator reviewed hooks, helpers, and build files.

Comment lines/tokens: **542 → 23** (519 removed). Counts include inline Python comments and XML comments in authored project files; interpreter shebangs are directives and excluded. All retained comments are concise English local reasons. Python docstrings, diagnostics, generated-comment string literals, and all other strings were preserved as executable data.

Useful missing contracts went into existing mirrored networking and art-pitfall sections: Roslyn member order determines codec field order; disconnected procedural bones and disabled exporter leaf bones preserve independent effectors and the authored hierarchy. General art descriptions and existing contracts were not duplicated. No necessary rename/split candidate was established.

Verification:

- All 36 files passed language-appropriate comparisons: Roslyn for ten C# files; Python token/AST/string/directive checks for 18 scripts; PowerShell parser/token/directive checks for three scripts; XML structure checks for two authored projects; exact non-comment-line checks for two shell scripts and the batch launcher. Shell syntax was checked with CRLF normalized in memory; files were not executed.
- The standalone replication generator built and its existing checks passed. Warning RS1032 also occurs when building the original snapshot; no new warning is claimed. The generator DLL was not copied into Unity; no assets or Unity gameplay sources changed in this block.
- Hooks matched in 80 before/after subprocess comparisons (160 runs). This proves payload behavior for those cases, not that live agent hosts load or fire hooks; the earlier live-host item remains open.
- Both documentation checks and whitespace checks passed. Prior block source edits are unchanged; only the selected tools and intended mirrored documentation changed. No Blender generation, asset import, gameplay test run, or commit was performed.

Evidence: `Logs/Codex/2026-10-24/comments-block9/` (`baseline.json`, `before/`, worker/coordinator notes, language-check reports, hook comparison, prior-change check, and `result.json`). Numeric allowance counters were not supplied.

## Time and usage

The first three blocks took about **14 minutes** with three parallel agents, including audits, shared documentation, hook implementation, and validation. The observed weekly counter changed from **48% to 59%: +11 pp**. This is one combined measurement; no reliable per-block allocation is available. Account readings are rounded and may lag or include concurrent account activity.

The original full-plan estimate was about **20–35 pp and 1–2 hours**, with a **40 pp reserve**. The original estimates for the six remaining blocks sum to **16–28 pp**, but this is provisional: the completed pass used a stricter review and included shared hook setup. Do not treat the original estimate as a validated forecast or subtract the measured 11 pp from it. Measure the next approved batch and revise the remaining estimate.

These figures describe allowance usage, not token billing or a cash price. No monetary charge was measured.

## Separate item: Russian string literals

Approved and completed on 2026-10-24. Scope: 263 Unity C# files plus 19 tool/hook/helper/configuration files (282 total), including Python docstrings and generator-emitted comments inside string literals. Translate human text while preserving machine keys, paths, interpolation expressions, format placeholders, and code. No asset or balance changes.

Six disjoint areas: combat tests (58 files), AI tests (30), presentation tests (31), other tests (41), runtime/Shared (88), Editor and external tools (30), plus four reminder JSON files. The repository-owned replication generator DLL is rebuilt from its translated sources so Unity uses the new diagnostics; generated files are not edited by hand. Snapshot and verification evidence: `Logs/Codex/2026-10-24/string-translation/`. Existing message comparisons must follow the translated production diagnostics; unsupported machine/serialized text dependencies need review before changing them.

- Translate into short plain English; keep meaning, placeholders, and format arguments.
- Unlike comments, strings are behavior: tests may compare messages, and logs or UI may show them. Find such uses first, then run EditMode tests and compile after each batch.
- Split into batches by area, like the comment blocks, and measure usage on the first batch.

### String translation results, 2026-10-24

Completed: 282 source/configuration files, with 2,315 changed string values/expressions (2,266 C#, 45 Python, four JSON contexts). This includes display text, diagnostics, assertions, Python docstrings, and generated banner/summary prose stored in source strings. No Cyrillic remains in the selected files. Machine keys, paths, IDs, interpolation expressions/alignment/format clauses, composite placeholders, control escapes, directives and non-string code were preserved. Unit notation was translated to English without changing units or values.

Case-sensitive diagnostic substrings and log regex tests were aligned with their translated producers, including AI faction/spawn/behavior checks and combat catalog/effect/input validation. No unsupported machine or serialized-text dependency remained. The four animation/Unity reminder JSON contexts were translated in both mirrors; their keys and hook decisions are unchanged.

Verification: 267 C# files passed Roslyn structural and placeholder checks, including inactive branches; 11 Python files passed token/AST/placeholder checks; four JSON reminder schemas are unchanged. Sixty hook before/after subprocess comparisons (120 runs) preserved decisions and output shape, allowing human text to change. This does not prove live host hook loading.

The repository-owned replication generator was rebuilt, its checks passed, and the DLL was refreshed through build.ps1. Existing RS1032 remains. Fresh Shared/Client/Server/Editor/Tests assemblies are newer than the changed source. Full EditMode run: **2,704/2,704 passed**, zero failed/skipped/inconclusive, 56.97 s. The run's 15 Console errors are expected negative-test diagnostics; all tests passed. A test reset the Addressables cached hash; recomputing it returned the original value, which was saved through the Editor. No Addressables asset diff remains.

Documentation/mirror/link and whitespace checks passed. No gameplay balance or serialized content changed; no pose references were regenerated. Translation changes are not committed. The previous comment cleanup is commit `3e8f9857`; two authored csproj comment edits remain uncommitted under the project's no-csproj commit rule. Evidence: `Logs/Codex/2026-10-24/string-translation/`.

## Rename and split candidates

All entries below are **suggestions only, not approved or implemented**. Proposed names illustrate the missing meaning; review callers and contracts before choosing a final name. Method length alone is not a reason to split.

| Block | Candidate symbols | Distinct affected files | Share of reviewed files |
|---|---:|---:|---:|
| 1 | 10 | 6/91 | 6.6% |
| 2 | 1 | 1/112 | 0.9% |
| 3 | 5 | 4/75 | 5.3% |
| 4 | 25 | 22/288 | 7.6% |
| 5 | 12 | 10/68 | 14.7% |
| 6 | 12 | 10/125 | 8.0% |
| 7 | 23 | 19/354 | 5.4% |
| 8 | 9 | 6/102 | 5.9% |
| 9 | 0 | 0/36 | 0% |
| Total | 97 | 78/1,251 | 6.2% |

There are **14 rename candidates and 2 method split candidates**. Seven renames in three files concern field casing only. Excluding these, there are **9 semantic candidates in 8/278 files (2.9%)**. Percentages count distinct affected files, not methods, lines, or all project files.

| Block | File | Kind and symbols | Reason / possible follow-up |
|---|---|---|---|
| 1 | [PlayerVitalsView.cs](../../Assets/_Project/Code/Client/UI/Vitals/PlayerVitalsView.cs) | Rename: `BackColor`, `HealthColor`, `BubbleColor`, `SpentBubbleColor` | Four private static readonly fields should use `_camelCase`; casing only. |
| 1 | [CrosshairView.cs](../../Assets/_Project/Code/Client/UI/Crosshair/CrosshairView.cs) | Rename: `LineColor`, `ShadowColor` | Two private static readonly fields should use `_camelCase`; casing only. |
| 1 | [ECSRunner.cs](../../Assets/_Project/Code/Shared/EntitasCore/ECSRunner.cs) | Rename: `TickMarker` | Private static readonly field should use `_camelCase`; casing only. |
| 1 | [GameObjectPool.cs](../../Assets/_Project/Code/Shared/Infrastructure/GameObjectPool.cs) | Rename: `GameObjectPool.PoolItem.Instance` | `item.Instance.Instance` hides the distinction between the owned asset wrapper and its Unity GameObject. Name the wrapper role. |
| 1 | [MobDebugKeys.cs](../../Assets/_Project/Code/Client/Features/Input/MobDebugKeys.cs) | Split: `MobDebugKeys.Tick` | Separate modifier/shortcut request selection from network broadcast; isolate input precedence in a pure request reader. |
| 1 | [CombatDebugOverlay.cs](../../Assets/_Project/Code/Client/UI/CombatDebug/CombatDebugOverlay.cs) | Split: `CombatDebugOverlay.CollectContext` | Separate owner/network identity from server-only diagnostics before constructing the context. Preserve data availability rules. |
| 2 | [PathCorridorSearch.cs](../../Assets/_Project/Code/Shared/Navigation/PathCorridorSearch.cs) | Rename: `PathCorridorSearch.OfferLinks` | It queues links but returns whether unknown graph space was reached. Consider `OfferLinksAndDetectUnknown` or an explicit output flag; medium confidence. |
| 3 | [PlayerClimbing.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerClimbing.cs) | Rename: `PlayerClimbing.Advance.hasMovedBody`, `PlayerClimbing.ClimbWall.hasMovedBody` | Both flags mean ownership of tick movement, even without displacement. Consider `handlesMovement`. |
| 3 | [PlayerGliding.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerGliding.cs) | Rename: `PlayerGliding.Advance.hasMovedBody` | The flag suppresses normal movement; it does not report displacement. Consider `handlesMovement`. |
| 3 | [ClimbState.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/ClimbState.cs) | Rename: `ClimbMode.Shifting` | Name the outer-corner transition, for example `WrappingCorner`. Preserve enum values and serialization if later approved. |
| 3 | [StepUpRules.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/StepUpRules.cs) | Rename: `StepUpRules.WithStepAbove` | The name omits the water-surface/shore reference. Consider `WithShoreStepHeight`. |

Block 4 candidates (24 renames, 1 split), all suggestions only:

| File | Kind and symbols | Reason / possible follow-up |
|---|---|---|
| StrikeVolumeFinder.cs | Rename: `Find`, `FindTargetVolume` | Both return the first volume; consider `FindFirstStrikeVolume` / `FindFirstTargetVolume`. |
| CombatStatBuffers.cs | Rename: `Compare`, `SortModifierIndices` | Order is a determinism contract; consider `CompareByStableKey` / `SortModifiersByStableKey`. |
| CombatHistory.cs | Rename: `IsNewer` | Compares wrapping request IDs; `IsNewerAcrossWrap`, low confidence. |
| ClearShotFinder.cs | Rename: `MobShot.IsBlockedByFriend` | Also true for neutral bodies; consider `IsBlockedByNonEnemy`. |
| ClearShotFinder.cs | Rename: `SpareOffsets` | Unit is box half-sizes; low priority. |
| WindupTracking.cs | Named local in `IsTracking` | `courseLocksAtTick` would state the course-lock threshold. |
| CombatMark.cs | Rename: `UntilTick` | Zero when not marked; consider `MarkedUntilTick`; low priority. |
| FlyThrownBodiesSystem.cs | Rename: `MAX_FLIGHT_TICKS` | Means a stuck body; consider `STUCK_FLIGHT_TICKS`. |
| ProjectileAirflow.cs, ProjectileMotion.cs | Rename: `elapsedTicks`, `substepTicks` | Value is a share of one tick; consider `tickShare` / `substepTickShare` together. |
| ClaimedAimPoint.cs | Rename: `MAX_DISTANCE` | Client probe distance, not shot limit; `MAX_PROBE_DISTANCE`, medium confidence. |
| AbilityFeatureTests.cs | Rename: `Ability_WithoutCharges_DoesNotStart`, `StopAction` call | Test also needs a future cooldown; name the state-machine stand-in. |
| AbilityFeatureTests.cs, ActionEventTests.cs | Rename + shared helper: `WriteOwnerState` | Two copies; consider one `WriteStateAsTheBridgeDoes`. |
| ActionEventTests.cs, CombatActionInstructionsTests.cs | Rename + shared helper: `RunWholeAction` | Returns request ticks; consider `CollectRequestTicksOverWholeAction`. |
| ActionTrackPoses.cs | Rename: `withBlade`, `BLADE_STEPS` | Means blade drawn; `isBladeDrawn`, `BLADE_POINTS_CHECKED`. |
| CombatCatalogValidationTests.cs | Split: `Validate_InvalidActionPhases_Fails` | Tests two failures; one test per rule. |
| CrosshairTargetFinderTests.cs | Named local for literal `5f` | Expected ray-path middle; `rayPathMiddleZ`. |
| ProjectileBodyRestTests.cs | Rename: `Placement_TipIsInsideTheZone_…` | Fallback box placement; `BoxPlacement_` prefix. |
| ProjectileFeatureTests.cs | Rename: `NO_LAUNCH_SPEED` | Means no damage scaling. |
| CombatTimeAxisTests.cs | Rename: `Command` | Fixture with far claimed tick; `CommandWithFarClaimedTick`. |
| PlayerCombatActionsTests.cs | Rename: `SecondStrikeTick` | Returns `uint.MaxValue` sentinel; consider `TryGetSecondStrikeTick`. |
| ProjectilePredictionTests.cs | Rename: `OwnerKnife_LeavesAlongTheServerKnife_FromTheSameCommand` | Checks throw-tick look; medium confidence. |
| StrikeTrackTests.cs | Rename: `HIP_HEIGHT` and derived | Copy of standard rig values; low confidence. |
| TrollMoveSetTests.cs | Rename: `TurnAt` | Returns degrees turned; `DegreesTurnedAt`, low confidence. |

Block 5 candidates (10 renames, 1 helper extraction, 1 simplification), all suggestions only:

| File | Kind and symbols | Reason / possible follow-up |
|---|---|---|
| VisibleCombatAction.cs | API: `PhaseStartedAtTick`, `HasStartedAtTick` | Start is valid only with the flag; consider `TryGetPhaseStartedAtTick`. |
| ReplicatedComponentCatalog.cs | Rename: `Indices` | Ascending order matters; `SortedIndices`, low priority. |
| ReplicationWriter.cs | Rename: `Written` | Valid only until the next write; `CurrentPacket`, low priority. |
| PlayerNetworkBridge.cs | Rename: `HasSimulationState`, `IsOwnerPredicted`, `ShouldPredictHere` | Three similar flags; clearer names or merge. |
| PredictedProjectileBuilder.cs | Rename: `ordinal` | Must match server numbering; `serverProjectileOrdinal`. |
| SpawnedObjectTracker.cs | Rename: `Add(int, T)` | Test-only hook; `AddWithoutNetwork`. |
| ProjectileVisualMessageBuilder.cs | Rename: `StraightTicksAfter` | Counts from the next arc step; optional. |
| DistinctFieldValues.cs | Rename: `BLOCK_BYTE_LIMIT`; named const for `sbyte.MaxValue` | Keeps float bytes from forming NaN; remainder fits every integer type. |
| InputCommandSerializationTests.cs | Rename: `INPUT_COMMAND_BYTES`, `PLAYER_RECONCILE_SNAPSHOT_BYTES` | Packed sample sizes, not field sums. |
| EntityReplicationTests.cs | Extract helper in `MirrorPackets_AreAppliedAndSkippedWithoutGarbage` | Second apply is a pool warm-up; `WarmUpComponentPool`. |
| MobCombatVisualSyncTests.cs | Simplify: `CreateSync` | Builds Server systems by reflection although Tests references Server. |

Block 6 candidates (suggestions only):

| File | Kind and symbols | Reason / possible follow-up |
|---|---|---|
| SenseMobTargetsSystem.cs | Rename: `LookHeightShares` | Private static readonly casing: `_lookHeightShares`. |
| MobSituation.cs | Rename: `IsShotBlocked` | Means all tested lines are blocked by non-enemy bodies; consider `IsShotBlockedByNonEnemy`. |
| MobBehaviourFeatureComponents.cs | Rename: `MobShotBlockedComponent`, `MobAttackerMemory.Tick` | Distinguish body obstruction and known-position time; requires separate generated API/data review. |
| PackMembers.cs | Rename: `Of` | Returns a borrowed list; consider `BorrowMembersOf`. |
| MobSpeciesDefinition.cs | Rename: `MaxTurnSpeed` | Unit is radians per second. |
| MobSpawn.cs | Rename: `At` | Consider exposing the absence of home; later dynamic pack membership remains possible. |
| MobSettingsValidator.cs | Split: `MobSettingsValidator` | Separate population, attacks/behavior, and path validation while preserving diagnostics. |
| MobSpawnLayoutTests.cs | Rename: `WithoutPopulation` | Mutates fixture; consider `ClearTestPopulations`. |
| MobDecisionCostProbe.cs | Rename: local/parameter `allocatedBytes` | Positive used-heap growth, not allocated bytes; consider `heapGrowthBytes`. |
| BatPursuitTests.cs | Rename: `DescentTurnMeter.SwungDegreesOf` | Total absolute turn minus absolute net turn; consider `ExcessTurnDegreesOf`. |

Block 7 candidates (suggestions only):

| File | Kind and symbols | Reason / possible follow-up |
|---|---|---|
| TrollPresentationTests.cs | Rename/API: `RunStrikeTicks` | Nonpositive ticks settle without running a strike; expose the setup operation. |
| CharacterPartCatalog.cs | Rename: `PresetAt` | Wraps positive/negative indices; consider `PresetAtWrappedIndex`. |
| AppearanceSet.cs | Rename: `IsFilled` | Checks main parts only; consider `HasAllMainParts`. |
| CreatureTestMotion.cs | Rename: `Position`, `RenderedPosition` | Both describe feet; the latter smooths height. |
| HumanoidPoseRecording.cs | Split: nested `RecordedFrame` persistence/comparison | Separate traversal, text persistence, and comparison only when format work needs it. |
| TrollPresentationTests.cs | Extract geometry measurement helpers | Consider a test-only helper if measurements gain other consumers. |
| StrikePlayback.cs | Rename: `StrikePlayback` | Also times bow poses/release; consider `ActionPosePlayback`. |
| ActionPoseSampler.cs | Split lookup from release policy | Preserve completed/interrupted/canceled/rejected behavior and shared tick math. |
| FootStepper.cs | Split ground, cadence, and reach calculations | Preserve arithmetic order and one player/creature path. |
| PoseTrackDraft.cs | Extract anchor/point-space resolution | Keep reusable buffers and allocation behavior. |
| PoseTrackHands.cs, PoseTrackGrip.cs | Rename: `WithoutWeapon`, `NoHands` | Suppress hand targets rather than pose empty hands; preserve enum values. |
| PoseClock.cs | Rename: `Now` | Expose unscaled time domain. |
| FlyingProjectile.cs | Rename: `FlyingProjectile`; optional split later | Also owns resting attachment; consider `ProjectileView`, preserving one state owner. |
| BodyRestPlacer.cs | Move public `BodyRestPlacement` to its own file | Preserve coordinate contract and consumers. |
| ActionVisualData.cs | Separate three concrete visual data types | Preserve serialized type names, fields, and references. |
| CombatantRenderPart.cs | Move `RenderPartKind` to its own file | Preserve values. |
| CombatantShapeDisplay.cs | Move `CombatantShapeMode` to its own file | Preserve Editor/development boundary. |
| WeaponAssembly.cs | Extract grip queries if the type grows | Keep placement/lifetime ownership and avoid duplicate state. |
| ActionMotionFinder.cs | Separate phase clocks from pose lookup | Reuse the existing action resolver. |

Block 8 candidates (suggestions only):

| File | Kind and symbols | Reason / possible follow-up |
|---|---|---|
| VoxParser.cs | Rename: `ChildrenEndOf` | Clamps to file length; consider `ChildrenEndWithinFile`. |
| GeneratedAssetLabel.cs | Rename: `IsOn`, `PutOn` | Consider `IsAppliedTo` / `ApplyTo`; low priority. |
| VoxelCells.cs | Rename: `RoundedLayer`, `ChamferedBox`, `BoxWithCutVerticalEdges` | These mutate the grid; consider `Fill` prefixes. |
| PlayerStrikePlay.cs | Rename/API: constructor `index` | Selects either combo strike or ability slot; expose its role in creation calls. |
| TrollContentBuilder.cs | Split rig/body/gait from action-presentation authoring | Keep one entry workflow, dependency checks, tuned assets, and shared art pipeline. |
| PoseTrackPreviewWindow.cs | Extract scene/render/camera resources | Keep controls separate while retaining `PoseTrackPreviewRunner` playback ownership. |

## Cleanup procedure

1. Agree on the next batch. Refresh its inventory against current files and assign disjoint file ownership if running in parallel.
2. Snapshot the selected files and record usage/time before editing. Read all applicable rules.
3. Review comments under the approved policy. Move useful missing facts into existing thematic sections in both mirrors; keep only indispensable local reasons in English.
4. Record candidate file, symbol, reason, and kind. Do not perform refactoring under this plan's comment-only scope.
5. Compare non-comment tokens, literals, and directives against the snapshots. Review disabled C# branches and shader files too.
6. Have the coordinator combine shared documentation, run fresh compilation for changed source batches, and check mirrors, links, and whitespace. Add tests only if a newly discovered issue changes the agreed scope.
7. Update this plan with actual file/comment counts, candidates, checks, elapsed time, usage, and any pending verification. Keep measured costs separate from estimates.

Completion requires all approved blocks to pass these checks and all remaining comments in their selected files to follow the English/minimal-comment policy. Refactor candidates remain separate follow-up work; they do not authorize code changes.
