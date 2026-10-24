# Code comment cleanup and translation plan

Updated: 2026-10-24. Blocks 1–5 are complete. Blocks 6–9 have not started under this plan.

## Scope and rules

The goal is less commentary and clearer agent documentation, not a literal translation of every comment.

- Change comments and agent documentation only. Renames and method splits require separate approval; record candidates without implementing them.
- Remove comments that repeat code or existing documentation. A non-obvious reason goes to agent docs by default; keep it in code only when it means nothing away from that line. Wanting a comment is a reason to record a rename/split candidate.
- Move useful missing contracts into existing thematic rule sections in both agent mirrors. Split a section only when needed; avoid duplicate facts.
- Write project text in simple, concise English. Use common technical terms. Discuss tasks in the user's language in chat.
- Preserve executable code, identifiers, strings, directives, serialized data, and public contracts.
- Exclude generated code, third-party code, HTML documentation, and archived documents. User-facing strings and log messages are outside this comment pass.

The user approved implementation of blocks 1–5. The remaining blocks describe proposed work, not permission to start it.

## Logical blocks

Counts and estimates below come from the original inventory. Files are assigned to one block; relevant tests follow their area. Character counts cover Russian comments before cleanup, not total source text.

| Block | Area and order within the block | Files | Russian comment characters | Original usage estimate | Status |
|---|---|---:|---:|---:|---|
| 1 | Foundation: ECS infrastructure, randomness, startup, input, UI, camera, selected tests | 91 | 27,944 | 1–2 pp | Done |
| 2 | World: storage and generation → meshing and shaders → streaming/cache → navigation and tests | 112 | 47,815 | 1–2 pp | Done |
| 3 | Movement: player simulation → movement capabilities, breath and dodge → tests | 75 | 42,912 | 1–3 pp | Done |
| 4 | Combat: definitions → actions and effects → health, statuses and projectiles → tests | 288 | 137,084 | 4–7 pp | Done |
| 5 | Networking: contracts and serialization → bridges → replication and prediction → tests | 68 | 26,847 | 1–2 pp | Done |
| 6 | Mob AI: behavior → packs and spawning → steering → tests | 125 | 49,231 | 2–3 pp | Not started |
| 7 | Presentation: character/creature rigs → poses and locomotion → combat visuals and effects → tests | 354 | 187,163 | 6–10 pp | Not started |
| 8 | Editor: content authoring → pose/character tools → world and VOX tools | 102 | 54,128 | 2–4 pp | Not started |
| 9 | Tools and agent scripts: import/export and generation tools → hook/helper comments | 27 | About 33,000 | 1–2 pp | Not started |
| Total | All nine blocks | 1,242 | About 606,000 | See cost notes below | 5/9 blocks done |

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

## Time and usage

The first three blocks took about **14 minutes** with three parallel agents, including audits, shared documentation, hook implementation, and validation. The observed weekly counter changed from **48% to 59%: +11 pp**. This is one combined measurement; no reliable per-block allocation is available. Account readings are rounded and may lag or include concurrent account activity.

The original full-plan estimate was about **20–35 pp and 1–2 hours**, with a **40 pp reserve**. The original estimates for the six remaining blocks sum to **16–28 pp**, but this is provisional: the completed pass used a stricter review and included shared hook setup. Do not treat the original estimate as a validated forecast or subtract the measured 11 pp from it. Measure the next approved batch and revise the remaining estimate.

These figures describe allowance usage, not token billing or a cash price. No monetary charge was measured.

## Separate item: Russian string literals

Not started; needs its own approval. The comment pass left string literals alone, but project text must be English. A scan on 2026-10-24 found about 2,200 Russian literals in 263 files outside Generated: mostly test assertion messages, then validator errors, exceptions, logs, debug and Inspector text.

- Translate into short plain English; keep meaning, placeholders, and format arguments.
- Unlike comments, strings are behavior: tests may compare messages, and logs or UI may show them. Find such uses first, then run EditMode tests and compile after each batch.
- Split into batches by area, like the comment blocks, and measure usage on the first batch.

## Rename and split candidates

All entries below are **suggestions only, not approved or implemented**. Proposed names illustrate the missing meaning; review callers and contracts before choosing a final name. Method length alone is not a reason to split.

| Block | Candidate symbols | Distinct affected files | Share of reviewed files |
|---|---:|---:|---:|
| 1 | 10 | 6/91 | 6.6% |
| 2 | 1 | 1/112 | 0.9% |
| 3 | 5 | 4/75 | 5.3% |
| 4 | 25 | 22/288 | 7.6% |
| 5 | 12 | 10/68 | 14.7% |
| Total | 53 | 43/634 | 6.8% |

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

## Procedure for the remaining blocks

1. Agree on the next batch. Refresh its inventory against current files and assign disjoint file ownership if running in parallel.
2. Snapshot the selected files and record usage/time before editing. Read all applicable rules.
3. Review comments under the approved policy. Move useful missing facts into existing thematic sections in both mirrors; keep only indispensable local reasons in English.
4. Record candidate file, symbol, reason, and kind. Do not perform refactoring under this plan's comment-only scope.
5. Compare non-comment tokens, literals, and directives against the snapshots. Review disabled C# branches and shader files too.
6. Have the coordinator combine shared documentation, run fresh compilation for changed source batches, and check mirrors, links, and whitespace. Add tests only if a newly discovered issue changes the agreed scope.
7. Update this plan with actual file/comment counts, candidates, checks, elapsed time, usage, and any pending verification. Keep measured costs separate from estimates.

Completion requires all approved blocks to pass these checks and all remaining comments in their selected files to follow the English/minimal-comment policy. Refactor candidates remain separate follow-up work; they do not authorize code changes.
