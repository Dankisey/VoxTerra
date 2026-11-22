<a id="план"></a>

# Plan

The only status source in the project: what we do and in which order. Steps run strictly in order. A step `<milestone>.<step>` that executes a rework item ends with `R<n>` ([rework plan](plan-code-rework.md)). Details of the current item: [current-work.md](current-work.md). Unscheduled work: [debts.md](debts.md). Accepted results: [milestones-done.md](milestones-done.md). Game design: [concept.md](concept.md).

<a id="состояние"></a>

## Status

- **Current:** 9.7R30, discussion before implementation.
- **Next:** 9.8R32.
- A bullet of [R67](plan-code-rework.md#r67-малые-локальные-правки) runs with the step its text names.

<a id="mvp"></a>

## MVP

- **Scope:** one class, two weapons with distinct movesets, one large monster, loot, death and checkpoint respawn, a couple of POIs in one biome; character editor with races; infinite streamed world with caves and water; co-op on a listen server.
- **Players:** MVP is designed for 2–4 players; the session limit defaults to 8. About 100 players overall and tens per session is the post-MVP target.
- **Acceptance:** friends create characters, join a host, find and kill a large monster together; combat feels weighty and stays in sync.
- **Outside MVP:** gates and barriers, tiered regions, world edits, saves, personal islands, a second class.

<a id="закрытые-вехи"></a>

## Closed milestones

M0 Foundation · M1 Vertical slice · M2 First network build · M3 Voxel world · M4 Character and prediction · M5 Combat · M6 Creature bodies · M7 Mobs and AI · M8 Large monster. Results: [milestones-done.md](milestones-done.md).

<a id="m9-сессия-и-меню"></a>

## M9. Session and menus

- 9.1–9.5: rework R07–R09, session lifecycle, UI foundation, character editor, race content: accepted ([results](milestones-done.md#m9-сессия-и-меню)).
- 9.6 Planning docs restructure (R63, R66, R64 stale facts): accepted.
- 9.7R30 Server sanitizes the input command.
- 9.8R32 A tick survives an exception.
- 9.9R35 Atomic profile write.
- 9.10R33 Client request intake and handshake.
- 9.11R34 Explicit session state machine.
- 9.12R31 Server deadlines on the player's time axis.
- 9.13R64 Rules: requirements apart from reference.
- 9.14R65 Documentation checks, mirrors, hooks.
- 9.15R53 Part id registry, stable appearance keys, race data.
- 9.16R57 UI navigation; HUD on UI Toolkit planned.
- 9.17 HUD: vitals, cooldowns, breath, statuses, nicknames ([details](current-work.md#hud)).
- 9.18 Party and PvP, party panel ([details](current-work.md#группа-и-pvp)).
- 9.19 Mob bars and boss bar ([details](current-work.md#hud)).
- 9.20R56 Input through actions.
- 9.21 Settings and key rebinding ([details](current-work.md#настройки)).
- 9.22 Cheats, operators, spawn menu ([details](current-work.md#отладка-и-читы)).
- 9.23 M9 final acceptance ([list](current-work.md#цель-и-итоговая-приёмка)).

<a id="m10-лут-и-инвентарь"></a>

## M10. Loot and inventory

Drops, pickup, inventory and equipment, stats, rarities; a weapon item changes the moveset; inventory and equipment windows. Acceptance: a monster drops a weapon, the player equips it, others see it.

- 10.1 Race combat: race limits class; wolf beastfolk fight without weapons. Design is discussed when the step starts.
- 10.2R41 Dependency composition.
- 10.3R36 Request order and server-issued ids.
- 10.4R37 Death and respawn as events.
- 10.5R38 Checked tick order.
- 10.6R39 One melee volume hit path.
- 10.7R40 One action schedule.
- 10.8R52 Weapons and slots as data.
- 10.9 Loot, inventory, equipment, windows.

<a id="m11-прогрессия"></a>

## M11. Progression

XP and levels, ability ranks, two specializations, ability window. Acceptance: two players of one class with different investments play differently.

**MVP acceptance follows M11.**

<a id="после-mvp"></a>

## After MVP

- **M12. Persistence:** character save (position, stats, abilities, inventory, appearance), load on join, versioned format. Later milestones save their own data.
- **M13. Editable world:** shared-world destruction, deltas, client cache, base chunk hash check. Before it: 13.1R42 chunk store without false stone, 13.2R43 chunk record and job snapshot, 13.3R44 loaded-world edge, 13.4R46 world instance object.
- **M14. Regions and biomes:** seeded Voronoi cells, biome and tier per cell. 14.1R45 generation seed and one height path.
- **M15. Points of interest:** structures, chests, obelisk checkpoints, mini-bosses. Before the mob work: 15.1R47, 15.2R48, 15.3R49, 15.4R50, 15.5R51, 15.6R54, 15.7R55, 15.8R59.
- **M16. Gates and barriers:** gate bosses and capability items; needs M13.
- **M17. Pocket worlds:** personal island, building, departure portal, teleport.
- **M18. Content pass:** biomes, mobs, boss, equipment, sound.
- **M19. Polish:** balance, server load, settings, builds. Before it: 19.1R58 interest management, 19.2R60, 19.3R61, 19.4R62.
- **M20. Classes:** the class set built on 10.1; sacrifice as a mechanic and beastfolk transformation are designed here.

<a id="вне-плана"></a>

## Outside the plan

Mounts are planned separately after MVP. Excluded: pets, crafting, trading, clans, achievements, shop, monetization, production dedicated server (hosting, admin).
