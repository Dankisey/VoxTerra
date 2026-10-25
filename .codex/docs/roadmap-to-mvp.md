<a id="дорожная-карта-до-mvp"></a>

# Roadmap to MVP

Scope, order, and milestone criteria. Create a step-by-step plan before implementation; delete it after acceptance and keep results in `milestones-done.md`. Open work and questions belong in `debts.md`.

Concept: `concept.md` (takes priority in a conflict). Technical constraints: `AGENTS.md`. Decision reasons: `decisions.md`. Milestones were renumbered after the concept and name changed from Jeboshim → CubePG on 2026-08-24. Older numbers in git history are not directly comparable.

## MVP

Combat slice with a character editor:

| Area | Scope |
|---|---|
| Content | One class, two weapons with distinct movesets, one large monster, loot, death and checkpoint respawn, a couple of POIs in one biome |
| Combat | Committed attacks with tick phases, stamina dodge with invulnerability frames, free aim; stamina only for dodging |
| Character | Appearance editor, voxel parts, shared rig without Humanoid/Animator, procedural locomotion and combat poses |
| World | Infinite streaming, caves and water from M3 |
| Co-op | 2–4 players on a listen-server |

Excluded: gates and barriers, tiered regions, world edits and saving, second class. **Island/instance timing is not agreed:** this roadmap puts M17 after MVP; root instructions require instances before MVP. No deferral is confirmed. See `debts.md`.

**MVP acceptance:** friends create characters, join a host, find and kill a large monster together. Combat feels weighty and stays in sync. First test the main risk: whether committed combat with prediction feels good. The editor uses the parts pipeline already needed by the game.

**Open boundary:** MVP needs a checkpoint and POIs, but their generation is at M15. Scope before M11 still needs agreement; see the “Combat and progression” section in `debts.md`. Milestone order is unchanged.

<a id="порядок-и-состояние"></a>

## Order and status

| Milestone | Result / area | Status |
|---|---|---|
| M0. Foundation | Stack, assemblies, Jenny | Done |
| M1. Vertical slice | Local ECS pipeline | Done |
| M2. First network build | Two players, movement, sync | Done |
| M3. Voxel world | Chunks, generation, meshing, collisions, streaming | Accepted 2026-08-25 |
| M4. Character and prediction | Configs, mirror, replay, appearance, procedural locomotion | Accepted 2026-08-27 |
| M5. Combat | Movesets, abilities, health, lag compensation | Fully accepted 2026-09-25 |
| M6. Creature bodies | Shared avatar-free path, rigs, gaits | Accepted 2026-09-29 |
| M7. Mobs and AI | Navigation, behavior, packs, camps, three types | Fully accepted 2026-10-08 |
| M8. Large monster | Telegraphs, area attacks, health phases | Accepted 2026-10-21, [results](milestones-done.md#m8-крупный-монстр) |
| M9. Session and menus | Session lifecycle, menus, joining, character editor, races, HUD, party/PvP, settings, cheats | In progress |
| M10. Loot and inventory | Drops, pickup, equipment, weapon swapping, related windows | Not started |
| M11. Progression | Levels, points, ranks, two specializations, ability window | Not started |
| **MVP** | **Co-op slice acceptance** | |
| M12. Persistence | Character and world, loading, format versions | Not started |
| M13. Editable world | Destruction, deltas, client cache | Not started |
| M14. Regions and biomes | Voronoi, cell biome and tier | Not started |
| M15. Points of interest | Structures, chests, obelisks | Not started |
| M16. Gates and barriers | Gate bosses and capability items | Not started |
| M17. Pocket worlds | Personal island, departure portal, teleport | Not started |
| M18. Content pass | Biomes, mobs, boss, equipment, sound | Not started |
| M19. Polish | Balance, load, settings, builds | Not started |

M16 requires M13: one barrier type uses breakable blocks. M17 waits for a playable base: moving from one world to a registry changes movement, collisions, and the chunk pipeline.

Accepted M0–M7 results, measurements, and historical checks are in `milestones-done.md`; do not repeat them here.

<a id="m7-мобы-и-ии"></a>

## M7. Mobs and AI

**Fully accepted 2026-10-08.** Navigation, behavior, packs, camps, swimming/glider, and three mob types were accepted with goblin and ledge-shooter fixes. Verified budget: 40 alive / 12 aggressive at 30 Hz. Results, measurements, and restored normal values: [milestones-done.md](milestones-done.md#m7-мобы-и-ии). Closed plans were deleted. M8 was accepted on 2026-10-21; M9 is next.

<a id="m8-крупный-монстр"></a>

## M8. Large monster

**Closed by the user on 2026-10-21.** Troll leader, goblin gang/spearman, melee moveset, goblin throw, roar, and health phases accepted. Checks and normal balance: [accepted results](milestones-done.md#m8-крупный-монстр). M9 is next.

A 3–6 block monster with telegraphs, area attacks, and health phases. Hitbox is a list of analytical shapes. Bodies already have torso/head boxes; the monster can add zones and multipliers.

Decision 2026-09-25: test long windups and committed combat on a boss; regular camps should clear without excess tension. Thus M8 is separate from M7.

**Risk:** the client must see the telegraph before damage. If normal sync and windup are insufficient, announce “attack N starts at tick T” early enough for network delay.

<a id="m9-сессия-и-меню"></a>

## M9. Session and menus

An explicit session lifecycle (R03 in the [rework plan](plan-code-rework.md)): connect → compatibility check, including replication schema fingerprint → play → leave. Leaving waits for jobs and releases the world, mirrors, and caches before allowing a new session. Add main menu, session creation, address-based joining, character editor, pause and leave; health, stamina, and cooldown HUD.

Inventory and ability windows are excluded; they arrive with their systems in M10 and M11. The UI stack chosen here serves all windows.

**Acceptance:** launch and play with two people without console use or Editor scene edits. Returning to menu and rejoining the same server, joining a different-seed server, and host start/stop/start leave no prior-session state or native memory.

Decision 2026-10-10: split the former “Meta and UI” milestone and put sessions before loot. Each later milestone can then be tested through real menus and rejoining, without placeholder windows for missing systems.

**Plan agreed on 2026-10-24:** [plan-m9.md](plan-m9.md), ten steps with separate acceptance, starting with rework stage D (R07–R09). IP only for M9; Relay stays open in `debts.md`.

<a id="m10-лут-и-инвентарь"></a>

## M10. Loot and inventory

Drop tables, items, drops and pickup, inventory and equipment, stats, rarities. A weapon item changes the moveset. Inventory and equipment windows. Inventory syncs only to the owner.

**Acceptance:** a monster drops a weapon; the player picks it up and equips it through the window; moveset and stats change; another player sees the new appearance.

The server performs every operation from client intent.

<a id="m11-прогрессия"></a>

## M11. Progression

XP and levels, one ability point per level, ranks (damage/radius/cooldown), two specializations at a fixed level, growth curve. Ability window: slot assignment, point spending, specialization choice.

**Acceptance:** power growth and investments are clear; two players of one class with different investments play noticeably differently.

Numbers and point/specialization respec remain open in `debts.md`.

<a id="m12-персистентность"></a>

## M12. Persistence

Character save: position, stats, abilities, inventory, appearance. World save: progression, checkpoints, chests, chunk deltas. Load on join; version the format.

A character belongs to its server and does not transfer between worlds: character and world form one save. The world save stores each player by profile GUID; the server appearance storage (`IAppearanceStorage`, RAM since M9) moves there.

**Acceptance:** restart restores everything; adding a field does not break older saves. Files/process/database is undecided.

<a id="m13-изменяемый-мир"></a>

## M13. Editable world

Shared-world blocks can only be destroyed: trees, veins, overgrowth. Store edits as deltas; the server saves and sends them when a chunk loads; the client caches them on disk. Compare the base chunk hash and request a full chunk on mismatch.

Block placement arrives only on M17 islands. Free shared-world building would make saves unbounded and bypass geometric barriers.

**Required:** deltas are idempotent, as host server and client share one world. Edit key is chunk coordinate plus local 32³ index; do not assume Y fits in a byte.

**Acceptance:** a second player sees a broken block; the hole survives restart. Client generation and cache render beyond server delivery range.

**Risk:** generation nondeterminism; hash checks are mandatory.

<a id="m14-регионы-и-биомы"></a>

## M14. Regions and biomes

Deterministic seeded Voronoi cells; biome and tier per cell; noise-blended borders; biome terrain, palette, vegetation, and decor; spawn tables by biome/tier.

**Guarantees:** starting biome at spawn; each tier's biome within reach; region map usable by UI.

**Acceptance:** biomes transition without straight seams, the seed repeats the map, terrain communicates danger.

Terrain dependency changes require a new generator version and golden hash. Cell size and map UI contents are undecided.

<a id="m15-точки-интереса"></a>

## M15. Points of interest

Structure templates, terrain fitting, seeded generation: ruins, camp, tower, small dungeon, obelisk checkpoint; server-tracked chest opening and mini-bosses.

A structure may cross chunks. Each chunk must include structures from neighboring cells regardless of load order; the method is undecided.

**Acceptance:** structures match on server/client without breaks at chunk borders; a chest opens once; an activated checkpoint supports respawn.

<a id="m16-гейты-и-барьеры"></a>

## M16. Gates and barriers

World progression flags and replication, gate bosses, capability items. Three barrier types:

| Type | Mechanic / dependency |
|---|---|
| Dangerous environment | Biome effect and protective item |
| Mobility | Hook, glider, underwater breathing; predicted movement changes |
| Blocks | Overgrowth/stone requiring a special tool; needs M13 |

**Acceptance:** the player understands the missing capability, kills the boss, gets the item, and passes. Another player sees the removed barrier.

**Risk:** a normal cliff can be bypassed in open 3D. Mobility barriers need suitable islands, spires, or deep bottoms.

<a id="m17-карманные-миры"></a>

## M17. Pocket worlds

- World registry: entities hold world membership; block queries and collisions use that world.
- `WorldService` pipeline registry with a **shared** frame budget.
- Personal island generation; block placement only here.
- Teleport from anywhere with restrictions; the restriction list is open.
- Departure portal for guests; when the owner leaves, guests return to their own entry points.
- Island delta saves; buildings are never erased.

**Acceptance:** owner and guest build on an island; owner leaving returns the guest. Both worlds run together on the host; transitions do not grow memory use.

The server does not mesh islands; the client renders one world. A 128 × 128 × 64 block island uses about 0,5 MB. Building block sources are undecided.

<a id="m18-контентный-проход"></a>

## M18. Content pass

2–3 presentable biomes with terrain, vegetation, decor, and POIs; mob models and procedural poses, a boss with an arena, equipment across all levels, biome sound and music.

**Acceptance:** the world feels intentional rather than a test scene.

<a id="m19-полировка"></a>

## M19. Polish

Combat/progression balance, server load, profiling and optimization, graphics/control settings, distributable builds, basic error telemetry.

**Acceptance:** a friend gets a build and plays without developer help. Build distribution is undecided.

<a id="сквозные-работы"></a>

## Ongoing work

- Add a rule for a new code category after its first verified example. Record nontrivial debugging in the relevant `pitfalls/` file.
- When architecture, ECS, networking, assembly boundaries, world, or presentation change, update both rule/doc sets and `Documentation/` in the same task. Site check: `Tools/Documentation/check-html-docs.ps1`. Workflow: `rules/documentation.md`.
- New concept decisions update `concept.md`; reasons for changes go in `decisions.md`; open questions go in `debts.md`.
- Scene-free simulation edit-mode tests: generation determinism first, then combat phases/math, then inventory.
- From M3 onward, regularly measure server tick and client frame time.

<a id="вне-дорожной-карты"></a>

## Outside the roadmap

Plan **mounts** separately after MVP (decision 2026-09-25): acceleration/third speed and suitable rigs. Swimming moved to M7 (decision 2026-10-04).

Excluded even from later milestones: pets, glider as a separate vehicle (glider mechanic is M7 step 6б; access item is M16), crafting, trading, clans, achievements, shop, monetization, production dedicated server. Revisit after a working MVP.
