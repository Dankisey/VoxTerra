---
paths: ["Documentation/**", "Tools/Documentation/**", "AGENTS.md", "CLAUDE.md", ".codex/**/*.md", ".claude/**/*.md"]
---

<a id="документация"></a>

# Documentation

- The HTML site (`Documentation/`) is written only in Russian; code names stay as in code. All other project text, including agent docs and code comments, is in simple, concise English. Use common words and standard technical terms. Preserve meaning and facts; omit filler. Chat replies and task discussions use the user's language.

- The HTML site explains the implementation to people: role → data → flow → classes. Agent instructions, hooks, and workflows belong in agent rules.
- Update shared requirements, decisions, plans, and pitfalls in both mirrors. Adapt paths, rule loading, and tools to each agent.
- Describe each fact in detail in one place. Elsewhere, give a short scope statement and a link. When moving content, remove the old text.
- Changes to architecture, ECS order, network contracts, the world pipeline, or presentation require an update to the relevant HTML pages in the same task. The site describes how the code works, not milestone status; status lives only in [plan.md](../docs/plan.md).
- Check claims against code, prefabs, and settings. Plans, history, and old comments do not prove current behavior.
- Keep server state, owner prediction, and presentation distinct. Network docs must name components sent through EntityReplicator, Transform, prediction/reconcile, the `NetworkId` SyncVar, and one-time events separately.
- Add new HTML pages to assets/site.js and add cross-links. Preserve old incoming anchors or update every link to them.
- Change the site date after checking the affected pages. Give test results a run date; doc edits do not count as a new run. Save check reports, snapshots, measurements, and temporary diagnostic scripts in `Logs/Codex/YYYY-MM-DD/`. Keep `Builds/` for game builds.
- Root instructions hold constraints and reading routes. Details belong in rules/decisions/pitfalls/docs. Add each new rule to both root tables and give it paths.
- Keep agent files (root instructions, rules, decisions, pitfalls, docs) concise: a requirement, number, and reason in one or two sentences, without history or repetition. Shorten long items when editing them instead of adding more text.
- The code-docs reminder reads current rule paths and exact class/file mentions to select sections; otherwise it links the rule file. It never blocks edits or writes docs. Computed paths and arbitrary helper scripts may be missed; agents still own doc maintenance.
- If a topic does not fit an existing section, or a section grows too large, propose a new section or file to the user: purpose, location, and paths. Do not create it without discussion.

<a id="проверка-из-корня-проекта"></a>

## Checks from the project root

    powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Documentation/check-agent-docs.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Documentation/check-html-docs.ps1
    git diff --check

These checks cover mirrors, indexes, files, anchors, and navigation. Review meaning and actual behavior separately. After renaming, search all docs for old names.
