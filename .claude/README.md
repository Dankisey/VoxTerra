<a id="документация-проекта-для-codex"></a>
<a id="документация-проекта-для-claude-code"></a>

# Project documentation for Claude Code

Start at [CLAUDE.md](../CLAUDE.md). Claude Code loads rules through frontmatter paths. For discussions and tasks that do not open a matching file, read the rules explicitly through the area table.

For technical decision discussions, follow [Workflow](../CLAUDE.md#рабочий-процесс). The project uses `.codex` and `.claude`; the user's `.agents` skills folder is outside the project.

<a id="где-хранить-факт"></a>

## Where facts belong

| File / directory | Contents |
|---|---|
| AGENTS.md / CLAUDE.md | Shared constraints, project map, and reading route |
| rules/ | Area requirements; frontmatter paths cover code, assets, and tools |
| decisions.md / decisions/ | Decision index and topics: choice, reason, constraints, review conditions |
| pitfalls/ | Symptom → cause → fix → check |
| docs/debts.md | Open work, checks, and decisions by topic |
| docs/concept.md | Game concept |
| docs/roadmap-to-mvp.md / plan-*.md | Work sequence, status, and acceptance criteria |
| docs/milestones-done.md | Accepted results; closed plans are available in git |
| docs/locomotion-debug-log.md | Locomotion regressions and measurements |
| docs/code-style-rewrite.md | Style rewrite results and remaining work |
| [M8 accepted results](docs/milestones-done.md#m8-крупный-монстр) | Closed troll/gang milestone; checks and normal balance |
| [docs/animation-principles.md](docs/animation-principles.md) | 12 animation principles for games and VoxTerra procedural poses |
| [docs/character-art-principles.md](docs/character-art-principles.md) | Character and creature voxel art: silhouette, shape language, voxel craft, face and gender cues, hair, color, review checklist; read via [rules/character-presentation.md](rules/character-presentation.md) |
| [docs/ui-principles.md](docs/ui-principles.md) | UI usability, motion, game UX, and actual-pixel PixelArt; read via [rules/ui.md](rules/ui.md) |
| [docs/plan-m9.md](docs/plan-m9.md) | M9 session and menus: agreed behavior, steps, acceptance |
| [docs/character-study-workflow.md](docs/character-study-workflow.md) | Human detail upgrade: how the study files, renders and Codex history are used |
| [docs/plan-code-rework.md](docs/plan-code-rework.md) | Proposed rework plan: audit findings, options, and checks |
| [Comment translation and refactor](docs/milestones-done.md#post-translation-refactor) | Accepted cleanup, translation, refactor, and verification results |
| [Pose and animation system](docs/milestones-done.md#система-поз-и-анимаций) | Accepted Э1–Э10; current contracts: [character-presentation.md](rules/character-presentation.md) |

Describe each fact in detail in one place. Elsewhere, give a short scope statement and a link. Do not add history to root instructions. Remove fixed debts instead of collecting “done” notes. Keep useful regressions in the log or pitfalls.

<a id="зеркала-и-проверка"></a>

## Mirrors and checks

Shared Markdown files are mirrored to .codex; adapt paths and client instructions. Settings and hooks belong to their own agent. Codex environments are managed by the app and are not mirrored.

After editing, run from the root:

    powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Documentation/check-agent-docs.ps1
    git diff --check

The [checker](../Tools/Documentation/check-agent-docs.ps1) compares mirrors, paths, rule indexes, and local Markdown links. It normalizes only paths, root filenames, and explicit client loading/reminder differences. Review meaning separately. Hooks and settings are not compared. Having paths does not prove that the client loads them.

The HTML site explains code to people; see [documentation.md](rules/documentation.md) for maintenance. Site and mirror checks are separate from checking implementation behavior.
