---
paths: ["AGENTS.md", "README.md", ".agents/**", "Tools/Documentation/**"]
---

# Documentation

Write concise technical English. Keep code names and paths exact. Use the user's language in conversation.

## Where to write

- [AGENTS.md](../../AGENTS.md) holds shared constraints, workflow and navigation. Add concrete task triggers and matching locations there. Give each rule repository-relative `paths`.
- Keep one source for each fact. Use the [guide index](../README.md) to choose the right file. Update links when moving a topic. Preserve incoming anchors or update all callers.
- Keep [README.md](../../README.md) focused on the game, its architecture and the reasoning behind key choices. Keep milestone status in the [plan](../docs/plan.md). Delete closed debts and record accepted results in the [milestone summary](../docs/milestones-done.md).
- Update affected guides in the same change as architecture, ECS order, network contracts, world generation or presentation. Check behavior against code, prefabs and settings. Link to configuration for values it owns.
- For networking, distinguish server authority, owner prediction and presentation. Identify what travels through `EntityReplicator`, transform updates, prediction and reconciliation, the `NetworkId` SyncVar and one-time events.
- Use [pitfalls](../pitfalls/README.md) for reproducible failures, [decisions](../decisions.md) for choices and trade-offs, and [skills](../skills/README.md) for reusable procedures. Keep history only when it explains a current constraint.
- When a topic needs a new guide, agree on its purpose, location and paths with the user first. Link it where readers need it.
- Date test results by the actual run. Keep reports, snapshots, measurements and temporary scripts in `Logs/YYYY-MM-DD/`. Reserve `Builds/` for game builds.

## Checks from the project root

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Documentation/check-agent-docs.ps1
git diff --check
```

The [checker](../../Tools/Documentation/check-agent-docs.ps1) checks local links, Markdown anchors, rule registration and path declarations. After a rename, search for old names in prose, commands and scripts. Review the meaning and behavior separately.
