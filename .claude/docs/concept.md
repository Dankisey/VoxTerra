<a id="концепция-cubepg"></a>
<a id="концепция-voxterra"></a>

# VoxTerra concept

Concept approved on 2026-08-24; later decisions are dated below. Current implementation and acceptance: `milestones-done.md`. Order: `roadmap-to-mvp.md`. Technical rules: `CLAUDE.md` and `.claude/rules/`.

<a id="игра-и-основной-цикл"></a>

## Game and core loop

A cooperative action RPG in an infinite voxel world: exploration → point of interest → combat and loot → class progression → boss → capability item → next tier.

| Reference | Borrowed idea |
|---|---|
| Terraria | Content tiers, gate bosses, gradual world access |
| Twilight Forest | A boss item removes the next area's barrier |
| Monster Hunter | Committed attacks, telegraphs, dodging, large enemies; without the original's depth |
| Cube World | Character editor, voxel style, two class specializations |
| Trove | Limited building, light tone |

Digging for resources is outside the core loop. Players head for a visible tower or camp rather than farm power in one clearing. Ruins, camps, towers, and small dungeons provide loot and progress through mobs, chests, and mini-bosses.

A personal island allows building without a permanent main-world location. Teleport is available anywhere unless game conditions block it.

<a id="мир-и-прогресс-исследования"></a>

## World and exploration progress

<a id="бесконечный-мир-и-регионы"></a>

### Infinite world and regions

The world has no horizontal bounds. Generation must provide exploration goals, biomes, and a difficulty gradient.

Regions are deterministic Voronoi cells with one biome and tier per cell and noise-blended borders. Target width is 1–2 km; exact chunk size is undecided.

Guarantees: a starting biome at spawn, every tier's biome within reach, and regions usable on a map. Straight borders are forbidden.

Structures come from the seed and cross chunk borders independently of load order. The server tracks opened chests. Structure generation is undecided.

<a id="тиры-боссы-и-барьеры"></a>

### Tiers, bosses, and barriers

Tier belongs to the location: its biome and POI type. A boss item enables further travel through protection, mobility, or a tool, not a literal door key.

All three barrier types are used:

| Barrier | Capability |
|---|---|
| Dangerous environment: poison, blindness, fire | Protective item |
| Inaccessible location | Grappling hook, glider, underwater breathing |
| Overgrowth or special stone | Special tool |

**Climbing (decision 2026-10-02):** the player pulls up onto ledges up to 2 blocks and climbs walls while stamina lasts, about 9 blocks. Higher cliffs remain barriers for the hook and glider.

Block barriers require M13 destruction and deltas. Mobility affects predicted movement. A simple cliff can be walked around in 3D; a geometric barrier needs an island, spire, or deep bottom.

**Progress is server-wide:** killing a boss writes a world-save flag and removes the barrier for everyone. Late joiners skip cleared gates but remain limited by their own power.

<a id="разрушение-и-строительство"></a>

### Destruction and building

Main-world blocks can only be broken: trees, veins, overgrowth. Blocks can be placed only on a personal island. Free building in the shared world would make saves unbounded and bypass barriers with stairs.

Shared-world destruction may recover over time; player buildings are never erased. Worlds use different storage rules; only deltas are saved.

<a id="личный-остров"></a>

### Personal island

Each player has a separate pocket world:

- Teleport leaves a portal at the departure point.
- Guests enter through the owner's portal.
- When the owner leaves, guests return to their own entry points.
- Combat, boss fights, and other situations may block teleport; the full list is open.

Islands decouple building from a fixed location. Cost: a world registry, entity world membership, collision routing, and a shared `WorldService` pipeline budget. A separate budget per island would cause freezes with several players. The server does not mesh islands; the client renders one world. A 128 × 128 × 64 block island is about 30 nonempty chunks and 0,5 MB.

**Additive scenes are a separate user decision:** player, GUI, world. There is currently one `Gameplay.unity`; splitting is still pending. A scene organizes objects; it does not create a separate `ChunkStore` or replace the world registry.

<a id="персонаж-и-развитие"></a>

## Character and progression

<a id="принадлежность-серверу"></a>

### Server ownership

Level, abilities, inventory, and island belong to the server save. Characters do not transfer between server worlds: a new world means a new character; the character is unavailable while its host is offline. This keeps server authority and prevents imported progress.

<a id="класс-оружие-и-активные-способности"></a>

### Class, weapons, and active abilities

A class defines role and abilities; a weapon defines the base moveset: combo, phases, hit shapes, and cancel windows. Each class is planned to have 2–3 weapon types. Switching katana to bow does not change abilities.

**Race limits class choice** (direction, user 2026-11-08): each race has its own physical and magic class, sometimes also a ranged one; weapon choice inside a class stays. Example: wolf beastfolk hold no weapons, fight with claws that grow with progress, and have a shamanic magic class; orcs use heavy primitive and blunt weapons, simple ranged weapons (sling, slingshot, bow), or occult magic; humans likely plate, swords, crossbows, and ordinary magic. Race still does not change body shape, hitbox, or camera ([races](../decisions/presentation.md#расы)). Detailed class design comes with the classes work.

**Race lore and classes** (direction, user 2026-11-09): lizardfolk are swamp hunters and jungle temple builders. Orc and lizardfolk magic share one source, worship of gods from two pantheons: dark for orcs, light for lizardfolk. Both are worshipped through sacrifice and other grim rites, so dark and light do not mean evil and good. Lizardfolk classes: physical with polearms and dart throwers (spear-throwers) as its weapon types, and a priest of the light pantheon. One beastfolk ability path turns the character into a bigger, stronger, more animal form; its cost is in [debts](debts.md#решить-1). Every race gets racial bonuses later; they do not change body shape, hitbox, or camera.

The current class has **nine active abilities**, with **three selected combat slots** (decision 2026-09-01). Abilities unlock by level; points raise ranks. Empty slots are valid. Abilities may be swapped outside combat; a new ability arrives with no charges and keeps the running cooldown (decision 2026-09-30).

An active ability has phases, charges, and cooldown, with no separate resource. Cooldown returns one charge. The nine current abilities are listed in `milestones-done.md`, M5.

Ranged weapons are included (2026-08-26). **Bows have no ammunition:** arrows are infinite; drawing and commitment are the limits.

<a id="пассивные-способности"></a>

### Passive abilities

Decision 2026-09-01:

| Property | Active | Passive |
|---|---|---|
| Ownership | Class-specific | Any class |
| Acquisition | Levels | Bosses and POIs |
| Use | Action in one of three slots | Activation condition |
| Ranks | Mainly upgradeable | Upgradeable or fixed |

A passive is learned permanently. It may be enabled or disabled but cannot be taken away. It is a learned entry with an active flag, not equipment.

Config defines conditions: always, on hit, health below one third, grounded, and similar. A passive is not just a phased action or permanent status; condition evaluation needs a separate design. Rank is a field on abilities of any kind.

<a id="прокачка"></a>

### Leveling

Each level gives a point to raise an ability's rank: damage, radius, cooldown. At a fixed level, choose one of two specializations, as in early Cube World.

This is points invested in abilities, not Trove's automatic unlocks with a subclass. Level/rank/branch counts and respec are undecided. Balance includes ranks, weapons, and specializations.

<a id="бой"></a>

## Combat

<a id="коммит-и-напряжение"></a>

### Commitment and tension

An attack controls movement by phase. Katana restricts movement; bow allows a slow walk. Dodge cancels an action only in an allowed window. Combos have 2–3 strikes; time uses integer ticks. Current katana has windup, active, recovery, and hold; exact timing belongs in content.

**Two tension levels (2026-09-25):** regular camps should be pleasant clears without excess tension; bosses and large monsters use long telegraphs, commitment, and costly mistakes. M7 mobs and the M8 large monster are separate for this reason.

Dozens of mobs may live within range; roughly a dozen may fight at once. These are guidelines, not hard limits. A safety attacker cap is set per species and may be higher for flyers. Death from an invisible attack, missing windup, or a strike through another mob is a system bug. Entering a large crowd is the player's risk.

**Stamina is for dodging and climbing:** rolls, dashes, and wall climbing. Strikes are free; active abilities use charges and cooldown.

<a id="боевое-содержание--данные"></a>

### Combat content is data

An action contains phases, input rules, and instructions. An instruction selects targets and emits atomic effects on a trigger. A status holds lasting and periodic effects; projectiles and zones emit effects on hit, entry, and stay.

Configs do not execute themselves; shared systems implement behavior. Existing mechanics can form a new action through data; a new mechanic type needs code. The model was accepted on 2026-10-01 in M7. Result: [milestones-done.md](milestones-done.md#m7-мобы-и-ии). Rules: `.claude/rules/combat.md`.

<a id="крупные-противники"></a>

### Large enemies

Bosses are 3–6 blocks tall, with telegraphs, area attacks, and health phases. Hitboxes start as a list of analytical shapes from logical position. MVP uses one shape and uniform damage; later head, tail, and feet may have multipliers. A list lets data add zones without reworking lag compensation.

Navigation accounts for agents N blocks wide; one-column search does not fit large bodies.

<a id="камера-и-прицел"></a>

### Camera and aim

No hard lock-on.

- Free mode: independent camera, camera-relative movement, body and head follow movement.
- Attack, ability, dash, or damage temporarily enables a smooth right-shoulder camera; body follows view heading. It ends after **90 ticks** without combat actions.
- Damage does not enable this mode if the player is already fleeing the source. Fleeing does not end an active mode.

Shoulder aim creates parallax. Zoom and look are in the command; the server rebuilds the virtual ray and validates the target. Camera voxel collision uses shared DDA geometry. Rules: `.claude/rules/combat-presentation.md` and `net-layer.md`.

<a id="pvp-и-смерть"></a>

### PvP and death

PvP is opt-in and off by default. Players damage each other only if **both** enable PvP and belong to different teams; allies are protected from friendly fire. A team is a party of up to 4 joined by invitation; a player outside a party is a team of one (decision 2026-10-24, [M9 plan](plan-m9.md#группа-и-pvp)).

Death takes nothing away. Players respawn at their last activated obelisk checkpoint, another exploration goal. No penalty reduces tension. A small penalty may be discussed after playtests; none is approved now. Current respawn is temporarily at spawn.

<a id="внешность-и-анимация"></a>

## Appearance and animation

The player has a head, torso, two hands, and two feet; intermediate limb segments are not rendered. Parts follow bones rigidly without skinning. Attached face, hair, and hat parts specify a bone and offset. Appearance changes by swapping parts and tint. The current network set allows up to eight attachments. Five races (human, orc, beastfolk, lizardfolk, frogfolk) share one rig and body shape; besides appearance, race limits class choice and later gives racial bonuses ([class](#класс-оружие-и-активные-способности)) ([decision](../decisions/presentation.md#расы)).

The only seam is head/torso. The torso sits between `Hips` and `UpperChest`, rotates along the segment, and stretches on Y; strong compression flattens its voxels. Parts cost about 6–10 renderers rather than one.

**The rig is data; no Humanoid, Animator, or clips.** Locomotion and combat poses are procedural. Clips were rejected on 2026-09-03; the shared avatar-free creature path was accepted on 2026-09-29. A foot holds a world point until swing; hands and feet are placed directly, with limb-length limits. Gaits are tuned by numbers and checked by tests. Rules: `.claude/rules/character-presentation.md`.

<a id="первая-играбельная-версия"></a>

## First playable version

Combat slice and character editor: one class, two movesets, dodge, large monster, loot, death/checkpoint, a couple of POIs in one biome; race, parts, and color editor.

Gates, tiered regions, a second class, world edits, and saves follow MVP. **Island/instance timing is not agreed:** root instructions require instances before MVP, while the roadmap places islands at M17 after MVP. No decision to defer them is recorded. The issue is in `debts.md`. **Open:** how to provide MVP POIs and checkpoints before M11 when structure generation is in M15. No implementation is chosen; milestone order is unchanged.

Player and some mob swimming is in M7 (decision 2026-10-04): surface and diving; breath reserve is a stat, drowning damages in bursts; water speed is 0.8 of walk speed, also a stat. Strikes and bow work in water; dash does not; other actions use a flag. A projectile loses half its speed and damage and falls more steeply in water, except types marked to ignore water. Players may jump out of water as in Cube World. Nonswimming species only wade. Player flight uses a glider that gains height in updrafts, as in Trove; mechanics are in M7, access item in M16. Mounts get separate post-MVP planning (2026-09-25).

<a id="открытые-решения"></a>

## Open decisions

Full list: `debts.md`. Concept questions remain:

- Classes and the full weapon/ability set.
- Levels, ranks, branch level, respec.
- Initial passive activation conditions and tick evaluation.
- Structure generation across chunks.
- Island building blocks and teleport restrictions.
- Region size and map UI contents.
- Players per fight and boss health scaling.
