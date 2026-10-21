<a id="стилевое-переписывание"></a>

# Code style rewrite

**Original rewrite finished on 2026-09-28.** Resulting rules: `.claude/rules/code-style.md`. This log keeps approved examples, scope, and pass checks.

<a id="источник-и-одобренный-образец"></a>

## Sources and approved example

User `Dankisey` repositories: Cube-out is the main example; Minesweeper shows moving logic out of Unity; MagicGame and Roblox show only responsibility boundaries, not their specific techniques. The jam repository is empty. To fetch again in a scratchpad:

```
git clone --depth 1 https://github.com/Dankisey/<name>.git
```

Code should read as detailed English: one role per class, named intermediate calculations, few comments. Name an actor `Validator`, not `Validation`; close a multiline call on its own line.

The user approved splitting input into `MouseLook`, `DesktopKeyBindings`, and `DesktopInputSource`:

```csharp
Keyboard keyboard = Keyboard.current;
float2 moveAxis = DesktopKeyBindings.ReadMoveAxis(keyboard);
bool isJumpHeld = DesktopKeyBindings.IsJumpHeld(keyboard);
PlayerInputButtons heldButtons = DesktopKeyBindings.ReadHeldButtons(keyboard, Mouse.current);

return new InputCommand(
    tick,
    moveAxis,
    _look.Yaw,
    _look.Pitch,
    isJumpHeld,
    heldButtons,
    pressedButtons,
    _combatCamera.Zoom,
    _nextRequestId,
    cameraPosition: _combatCamera.Position
);
```

Do not copy Roblox `Controller`, the phased Lua bootstrap, or the old event layout. `_field` + `Prop => _field` is not mandatory. Constants use `UPPER_SNAKE_CASE`. A local “why” may stay in code; a cross-feature decision belongs in `decisions.md`.

<a id="граница-переписывания"></a>

## Rewrite scope

- Preserve behavior, arithmetic order, and side-effect call order. For example, call `_history.TryAcceptAction` only after strike validation.
- A discovered bug is a separate task or `debts.md` entry; do not fix it silently.
- Find external calls before splitting (`rg -n 'Name\.' Assets/_Project/Code`). Keep a facade or update consumers and tests together. Tests do not forbid API improvements.
- Do not change Entitas fields in a style pass; change them separately with Jenny. Report removed dead code.
- Search renames in `Documentation/` and both agent doc sets too.
- One coordinator runs compilation/tests. Follow each agent's instructions for Editor control. After composition changes, check host startup with a world and player.

<a id="что-переписано"></a>

## Rewritten areas

Commits from `ec304ba`, completed on 2026-09-28:

| Area | Result |
|---|---|
| Client | Input, Net, World, camera, F3/F8/aim |
| Server / EntryPoint | Full pass; installers by role, named order constants |
| Editor | Full pass; split vox parser |
| Shared | EntitasCore, Infrastructure, Diagnostics, Gameplay, PlayerSimulation, Combat, Net, World, Characters |
| Client/Presentation/Combat | One type per file; shared meshes/hash/subscription, hit predictor, damage number, deduplication |
| Client/Presentation/Creatures | Actor names for validators, common leg layout, named poser/driver steps |
| Client/Presentation/Characters | Damage reaction, pose selection/placement, bone blending, foot state/motion, and pelvis support |
| Tests | Braces at 239 locations; 18 counters named by meaning; XML explaining checks retained |

Key splits: `CombatCatalogValidator` into seven validator classes; hash writing into `CombatContentHashWriter`; `PlayerNetworkBridge` **1375 → 834 lines**; `WorldService` **789 → about 200 lines** and eight `Streaming/` classes. These sizes are from that pass, not current statistics.

Presentation gained `SeededFraction`, `CubeMeshBuilder`, `SpawnedObjectTracker`, `KatanaHitPredictor`, `DamageNumber`, `ParryDeduplicator`, `CharacterHitReaction`, `ActionPoseSampler`, `ActionPosePlacer`, `BoneBlender`, `FootState`/`FootMode`, `FootMotion`, `PairGroundProbe`, `StepFrame`, and `MotionCurve`. Removed duplicate `BonePlacement` and yaw calculations, unused overloads/constructors, and `LegCountOf`; validators received actor names.

Stepper and secondary-motion arithmetic stayed unchanged. `Generated/` was not edited.

<a id="проверки-и-приёмка"></a>

## Checks and acceptance

- **[auto], 2026-09-28:** compilation, **549/549** edit-mode tests, and a smoke run.
- **[visual] at pass closure:** the user checked input; a separate final combat check was deferred (katana, dash, bow, abilities, death, parry).
- **Later M7 checkpoint 1, 2026-09-29:** katana, bow, dash, abilities, parry, and camera were accepted after extracting the shared state machine. This style log records no separate death-check confirmation.

The old “smoke does not protect against katana” question is closed. Current check: `MeleeFeatureTests.SmokeInvulnerability_BlocksKatanaHit`. No new test run is claimed here.

The user rejected “types instead of numbers”: precise names suffice; the reason is in architecture decisions. Named `With...` methods and parameter context objects became style rules.

**Related change, approved 2026-09-27; implemented 2026-10-09:** combat definitions and owner settings pass through immutable `PlayerCombatContent`. Partial-overload chains were removed; calls and tests were updated together. Scope, checks, and manual acceptance: [rework plan R04](plan-code-rework.md#r04-завершить-контекст-боевого-контента-владельца).

<a id="вспомогательные-команды-прохода"></a>

## Supporting commands

Previous pass scripts are in `.claude/tools/`; these are shared files, not two maintained copies:

```
bash .claude/tools/verify.sh
bash .claude/tools/smoke.sh
python .claude/tools/closing-parens.py --dry "Assets/_Project/Code/**/*.cs"
```

`verify.sh` recompiles and runs edit-mode tests in an open Editor. `smoke.sh` enters Play/host, waits for a world and player, reads the console, and exits. `closing-parens.py` edits files without `--dry`; do not touch Jenny output. These scripts still need checking against the current CLI. Each agent's root file defines Editor control.

Write multiline Python to a file and run it: Bash heredocs broke on quotes during the pass.

| Pass pitfall | Fix |
|---|---|
| `bool has = x != null && Try(out var y)`, then reading `y`: CS0165 | Put the condition with `out` directly in `if` |
| `CombatMode` conflicts with namespace `Features.*` | Alias `CombatModeRules` |
| `System.Object` and `UnityEngine.Object` | Alias `Object = UnityEngine.Object` |

<a id="работа-нескольких-агентов"></a>

## Multiple agents

Verified on 2026-09-27: eight agents split Shared by folders; the result compiled on the first attempt.

Each agent edits only its assigned files and proposes cross-folder renames to the coordinator. Do not change public APIs, serialized fields, or Entitas components independently in separate work streams. Subagents do not run Editor checks. The coordinator combines changes, updates both doc sets and debts, and runs checks.

Pass commit: `Rewrite <area> in the new code style`, without a co-author. Current Git rules are in the agent's root file.

## Comment cleanup, 2026-10-21

The first three blocks are complete. Scope, measured results, checks, remaining blocks, and file-level rename/split candidates are in the [comment cleanup plan](plan-comment-cleanup.md). No refactor was performed.
