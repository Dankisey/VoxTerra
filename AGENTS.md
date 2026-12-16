# VoxTerra

VoxTerra is a co-op action RPG in an infinite voxel world for Windows desktop. Prioritize listen-server play and keep the dedicated server independent of client presentation. The design reserves building for personal islands and allows only block destruction in the shared world. See the [game concept](.agents/docs/concept.md) for design goals and the [plan](.agents/docs/plan.md) for implementation status.

Open the repository root in the Unity version from [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt). Check the [package manifest](Packages/manifest.json), [lock file](Packages/packages-lock.json) and [project setup](.agents/rules/project-setup.md) for dependencies and local changes.

## Libraries

| Library | Role |
| --- | --- |
| URP | World, character and UI rendering |
| Entitas and Jenny | ECS and generated component APIs |
| FishNet | Sessions, prediction and network transport |
| Extenject | Dependency injection and composition |
| Burst, Mathematics and Collections | Voxel jobs and native data |
| Addressables | Content delivery and scene loading |
| Input System and UniTask | Input and asynchronous operations |
| R3 and PrimeTween | Reactive UI and tweens |

## Working in the repository

1. Read this file in full and check [open work](.agents/docs/debts.md) before every task. Follow the [workflow](#workflow) before implementation.
2. Follow every matching row in [Guidance by task](#guidance-by-task) and [Guidance by location](#guidance-by-location). Read the guides explicitly. Rule `paths` list exact file patterns relative to the repository.
3. Check Git status and inspect the affected code, registrations and serialized assets. Preserve others' work. Coordinate overlapping edits with the user and avoid unsaved copies across IDEs. VS Code is the main IDE.
4. Before debugging, read the relevant [pitfalls](.agents/pitfalls/README.md). Check the result against the [acceptance criteria](#acceptance-and-writing) and update the [documentation](#documentation).
5. Use short English commit messages without assistant co-author trailers. Git LFS is configured. Keep `*.csproj`, `*.sln`, `Library`, `Temp`, `Logs` and `UserSettings` out of commits.

Delegate independent research, broad searches or parallel work when useful and supported. Give each contributor a clear scope. Handle tightly coupled work together. See [agent roles](.agents/agents/README.md).

## Workflow

- **Plan with the user before every task.** Until agreement, limit work to reading the project and gathering facts for discussion. Never choose an unapproved option, substitute an assumption for an answer or treat silence as consent.
- When defining a task, resolve all required branches in order: goal and scope, expected behavior and game scenarios, constraints, dependencies on existing systems, implementation, edge cases, and acceptance criteria. For a feature, discuss relevant co-op, server/client, saving, balance, and presentation questions. Do not expand irrelevant topics.
- Explain each new question briefly in plain language: what needs a decision, an example in VoxTerra, related mechanics and systems, and what the choice affects. Give reasonable options, pros and cons, your recommendation and why, then wait for the user's choice. Discuss related questions together. Ask dependent questions after their prerequisite choice.
- If a choice needs a game reference, ask which game and mechanic to use. Before searching the web for references, ask permission unless the user already allowed it. Do not claim a game behaves a certain way without checking.
- Before implementation, briefly state the agreed result and verification plan. Start only when the intended feature is fully clear, all required branches are resolved, and the user approved implementation. Reuse clear answers and accepted decisions without asking again. Handle routine details within the agreed approach yourself, without making new choices for the user.
- Do not automatically accept the user's proposed implementation. Assess architecture, complexity, performance, network correctness, testing, and maintenance. If it has drawbacks, explain the consequences and propose alternatives. Separate verified facts from assumptions. Do not argue for its own sake.
- If a new question, ambiguity, material risk, or change to the agreed approach appears, stop dependent implementation and return to the same discussion process. Do not choose the answer yourself. Record technical choices in [decisions](.agents/decisions.md), order in [plan.md](.agents/docs/plan.md) and agreed details in [current work](.agents/docs/current-work.md).
- Work goes strictly in [plan.md](.agents/docs/plan.md) order. When the user says “next” (“дальше”) without saying that something stays in debts, that accepts the current item: mark it done in plan.md and move nothing to debts. After acceptance, summarize the result in [milestones done](.agents/docs/milestones-done.md) and remove the details from current work.

## Required constraints

If a task requires breaking a constraint, stop and ask the user.

1. The server owns simulation. The client reads input, renders, shows UI, and predicts only its own character, with rollback to server state.
2. Simulation runs at a fixed 30 Hz, separate from frames. Game time uses integer ticks. Seconds are for display only. No game logic driven by deltaTime in Update.
3. The client receives a seed and generates base terrain locally. Normal sync and disk storage contain only deltas. A full chunk is allowed as a network fallback on a hash mismatch. This fallback is not implemented yet.
4. Generation must be bit-identical on all platforms: integer hashing and arithmetic, sqrt/lerp, Burst FloatMode.Strict. No sin/cos/pow/exp, rsqrt, or math.normalize that hides it. A generator version and hash check are required. See debts for the missing check.
5. Simulation and components do not depend on FishNet. ECS connects to networking only through bridges, sync systems, and the replicator. The client sends intent. The server decides hits with lag compensation. Predicted cosmetics are allowed.
6. Assembly definitions prevent Shared from referencing Client or Server. Declare all Entitas components in Shared. Never edit Generated by hand.
7. Game state is component data. The only recorded exception is the native-memory voxel cache ChunkStore. Do not move it into components.
8. Logic lives in systems, with one owner changing each state. Other systems leave a request/event. Services provide infrastructure. MonoBehaviour is a bridge or view, without simulation logic.
9. Movement and rollback collisions use custom code: capsules between entities, AABB against voxels, substeps no longer than one block. PhysX is forbidden in simulation. Colliders outside rollback are allowed. Do not build chunk MeshColliders.
10. Replay must be reproducible. Order-dependent calculations sort by server NetworkId. `creationIndex` and FishNet `ObjectId` are not substitutes. Use DeterministicRandom keyed by seed, stream, entity, tick, and roll number. UnityEngine.Random is forbidden.

Shapes have separate roles: `CapsuleShape`/`MovementBody` for movement and separation, `BodyHitbox` for hits. Before changing a hit shape, read [combat.md](.agents/rules/combat.md): its contract covers the server, history, and client hit prediction.

Adding a library or replacing an installed one requires explicit user approval after explaining its purpose, alternatives, and estimated cost. Do not use ready-made voxel engines. Limit R3 to UI, meta and services. Use UniTask for async work and the new Input System for input. Creature animation is procedural only: no Animator/Humanoid/clips. All humanoid and creature poses use one frame assembler ([pose rules](.agents/rules/character-presentation.md)).

One task uses one solution path. A second path for the same job (copied logic, a parallel scheme, or temporarily keeping the old way) needs a strong reason recorded in decisions and a deadline for unification. When the client and server do the same job (for example, building an entity's starting state), use one shared part and add only each side's own extras.

## Acceptance and writing

Use the user's language for chat replies and task discussions. Be brief and clear. Bad news first. Preserve numbers, names, and paths exactly.

Write all project text in English, including documentation, comments, names, UI text, diagnostics and commit messages. Use simple, common words and standard technical terms. Be concise and factual. Preserve meaning and omit filler.

- [auto] — show an observed result: compilation, tests, entity data, or command output. success: true and ExecuteMenuItem(true) prove only that a call was made.
- [visual] — list what “needs your check”: geometry, behavior near walls/slopes, and control feel. Do not mark these complete yourself.
- Before handing over manual tests, temporarily tune numbers for one person, including two-window tests: widen short windows and shorten long waits, leaving time to perform the scenario. Keep the normal values and report “normal → test” with the behavior to check. Test assets and the build must match. After acceptance, restore normal values before commit/publication unless the user explicitly accepts test values as the new balance. An accelerated test does not validate balance at normal timings.
- Only the user closes a milestone. Mark unverified work “done, not verified” and give a way to check it.

## Guidance by task

Apply these guides whenever behavior changes, including changes to assets, tools or tests.

### Planning and validation

| When working on | Read |
| --- | --- |
| Gameplay or milestone scope | [Concept](.agents/docs/concept.md) for gameplay. [Plan](.agents/docs/plan.md) and [current work](.agents/docs/current-work.md) for milestones. |
| Design choices or alternative architecture | [Decision index](.agents/decisions.md) and the affected topic. Use [design interview](.agents/skills/grill-me/SKILL.md) to work through open choices. |
| Unity commands, builds or test runs | [Project setup](.agents/rules/project-setup.md) and [Editor pitfalls](.agents/pitfalls/unity-editor.md) |
| Reviewing changes | [Self-review](.agents/skills/self-review/SKILL.md) |
| Project guidance, navigation or checks | [Documentation](.agents/rules/documentation.md) and [skill authoring](.agents/skills/write-a-skill/SKILL.md) for workflows |

### Code and simulation

| When changing | Read |
| --- | --- |
| Any C# | [C# style](.agents/rules/code-style.md) and the [rewrite log](.agents/docs/code-style-rewrite.md) for continued style passes |
| Libraries, assembly boundaries, scenes or Editor integration | [Project setup](.agents/rules/project-setup.md) |
| Startup, installers or dependency injection | [Zenject](.agents/rules/di-zenject.md) |
| Components, attributes or Jenny | [Component generation](.agents/rules/entitas-components.md) and [replication](.agents/rules/net-layer.md) |
| ECS systems, ticks or randomness | [Systems](.agents/rules/entitas-systems.md) and [determinism](.agents/pitfalls/determinism.md) |
| Feature composition, tick order or test hosts | [Features](.agents/rules/entitas-features.md) |
| Sessions, bridges, replication, prediction or reconciliation | [Network contracts](.agents/rules/net-layer.md) and [FishNet pitfalls](.agents/pitfalls/fishnet.md) |
| Settings, definitions, catalogs or content generators | [Content configuration](.agents/rules/content-configs.md) |

### Gameplay and world

| When changing | Read |
| --- | --- |
| Player simulation, combat, hit shapes, history or predicted hits | [Combat](.agents/rules/combat.md) |
| Movement, separation, physical shapes or voxel collision | [Movement](.agents/rules/movement.md) |
| Pathfinding, connectivity or path settings | [Navigation](.agents/rules/navigation.md) |
| Behavior graphs, sight, memory, home, packs, attack queues or their inspectors | [Mob behavior](.agents/rules/mob-behaviour.md) |
| Chunks, blocks, terrain, world settings or rendering | [Voxel world](.agents/rules/voxel-world.md) |

### Presentation and UI

| When changing | Read |
| --- | --- |
| Views, registrators, factories or presentation | [Entity bridges](.agents/rules/mono-entity-bridge.md) |
| Character or creature rigs and locomotion | [Character presentation](.agents/rules/character-presentation.md) and the [locomotion log](.agents/docs/locomotion-debug-log.md) before locomotion edits |
| Any pose or animation | [Animation principles](.agents/docs/animation-principles.md) and the [required review](.agents/rules/character-presentation.md#animation-principles-review) |
| Character or creature parts | [Art principles](.agents/docs/character-art-principles.md) and [voxel art workflow](.agents/skills/voxel-character-art/SKILL.md) |
| Combat poses, weapons, effects, camera or aim | [Combat presentation](.agents/rules/combat-presentation.md) |
| Menus, HUD, UI art or motion | [UI](.agents/rules/ui.md) and [UI principles](.agents/docs/ui-principles.md) |
| USS or UXML | [Styles and layouts](.agents/rules/uss-style.md) |

## Guidance by location

Keep user code and game assets under [Assets/_Project](Assets/_Project). Paths below start there unless marked with a leading `/`, which starts at the repository root. Each row includes subfolders. Match namespaces to the path from `Assets/`, including `_Project`.

| Path | Read |
| --- | --- |
| `Code` | [C# style](.agents/rules/code-style.md) and [assemblies](.agents/rules/project-setup.md#assemblies-and-assets) |
| `Code/Shared/EntitasCore`, `Code/Shared/Generated` | [Components](.agents/rules/entitas-components.md) and [systems](.agents/rules/entitas-systems.md). Never hand-edit generated files. |
| `Code/Shared/Gameplay/Features`, `Code/Server/Features`, `Code/Client/Features` | [Feature order](.agents/rules/entitas-features.md) and [systems](.agents/rules/entitas-systems.md). Put shared data, systems and composition in `Shared/Gameplay/Features/<Name>`. Register features in `GameplayBootstrap`. |
| `Code/Shared/Gameplay/PlayerSimulation`, `Code/Shared/Combat` | [Combat](.agents/rules/combat.md), [movement](.agents/rules/movement.md) and [content](.agents/rules/content-configs.md) |
| `Code/Shared/AI`, `Code/Shared/Navigation`, `Code/Editor/Mobs` | [Mob behavior](.agents/rules/mob-behaviour.md) and [navigation](.agents/rules/navigation.md) |
| `Code/Shared/Randomness` | [Systems](.agents/rules/entitas-systems.md) and [determinism](.agents/pitfalls/determinism.md) |
| `Code/*/Net`, `Code/EntryPoint/Session`, `Prefabs`, `/Tools/ReplicationGenerator` | [Networking](.agents/rules/net-layer.md) and [entity bridges](.agents/rules/mono-entity-bridge.md) |
| `Code/*/World`, `Code/Client/ChunkCache`, `Art/Shaders` | [Voxel world](.agents/rules/voxel-world.md) for terrain and [combat presentation](.agents/rules/combat-presentation.md) for character materials |
| `Code/Client/Presentation` | [Views](.agents/rules/mono-entity-bridge.md) and [presentation guides](#presentation-and-ui) |
| `Code/Shared/Characters`, `Code/Editor/Characters`, `Code/Editor/Creatures`, `Code/Editor/Poses`, `Art/Parts`, `Art/Rigs`, `/ArtSource/Characters`, `/Tools/Blender`, `/Tools/Vox` | [Rigs and poses](.agents/rules/character-presentation.md), [art pitfalls](.agents/pitfalls/character-art.md) and [weapon models](.agents/rules/combat-presentation.md) where applicable |
| `Code/Client/Features/Input`, `Code/Client/Meta`, `Code/Client/UI`, `UI` | [UI](.agents/rules/ui.md), [USS and UXML](.agents/rules/uss-style.md) and [network input](.agents/rules/net-layer.md) |
| `Code/EntryPoint`, `Scenes`, `Resources` | [Dependency injection](.agents/rules/di-zenject.md), [setup](.agents/rules/project-setup.md) and [features](.agents/rules/entitas-features.md) |
| `Settings`, `Code/Editor/Content`, `Code/Shared/Infrastructure`, `/Assets/AddressableAssetsData` | [Content configuration](.agents/rules/content-configs.md) and the guide for the affected feature |
| `Code/Editor`, `Code/Tests` | [Editor pitfalls](.agents/pitfalls/unity-editor.md), [tests](.agents/rules/code-style.md#tests) and the guide for the affected feature |
| `/Packages`, `/ProjectSettings`, `/Assets/Plugins`, `/Jenny`, `/Jenny.properties`, `/Jenny-Gen.bat` | [Setup](.agents/rules/project-setup.md) and [generation](.agents/rules/entitas-components.md) for Jenny |
| `/AGENTS.md`, `/README.md`, `/.agents`, `/Tools/Documentation` | [Documentation](.agents/rules/documentation.md) |

## Documentation

Keep project instructions in this file and [.agents](.agents/README.md). Use one guide per topic. Link it from both guidance tables where applicable. Add location rows here instead of nested instruction files.

| Location | Purpose |
| --- | --- |
| [Rules](.agents/rules) | Constraints and conventions |
| [Pitfalls](.agents/pitfalls/README.md) | Symptoms, causes, fixes and checks |
| [Skills](.agents/skills/README.md) | Reusable workflows |
| [Agents](.agents/agents/README.md) | Optional roles for focused work |
| [Docs](.agents/docs) | Design, implementation references, plans and accepted results |
| [Decisions](.agents/decisions.md) | Technical choices, reasons and review conditions |
