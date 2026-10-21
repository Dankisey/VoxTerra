<a id="мобы-навигация-и-ии"></a>

# Mobs, navigation, and AI

Decisions from 2026-09-25, with refinements below. M7 was accepted on 2026-10-08; results are in [milestones-done.md](../docs/milestones-done.md#m7-мобы-и-ии). This file records design choices and reasons.

The user accepted the M7 budget on 2026-10-08: **40 alive / 12 aggressive mobs at 30 Hz**. A live Editor host gave mean ticks of 1.36–1.66 ms, p99 3.0–3.7 ms, without a spike when all mobs lost their target. No reason to change frequency. Windows build timing was not measured; repeat when mob count or world/AI cost grows.

A regular beast is light cleanup, not a duel: short bites and quick recovery. Long committed windups belong to the large M8 monster.

<a id="общая-машина-действий"></a>

## Shared action state machine

CombatActionStateMachine serves player/mob actions, phases, and timing. Input, buffer, stamina, combos, charges, and mode belong to PlayerCombatActions.

A separate mob state machine would duplicate bugs; using InputCommand for PlayerSimulationStep would limit bites/tail attacks to human combos. Cost: changes to player prediction, checked by preserving behavior.

The pure player step uses the reconcile struct and transfers it into components. A mob's CombatActionState.Value is a normal component without a prediction snapshot.

<a id="навигация"></a>

## Navigation

Detailed A* reads the same VoxelBox.IsBlocked/IsSupported as movement. The upper level uses subchunk connectivity. A mask for each agent size would need memory/recalculation after destruction.

The hierarchy is needed for **nonexistent paths**: radius 64 blocks, ~1.5 million reads, estimated ~16 ms against a 33 ms tick. These were selection estimates, not a profile of finished navigation. Normal routes use hundreds of nodes; several full mob searches would exceed budget.

Implementation on 2026-10-04: Burst search jobs; a tick's requests run in parallel. Managed cost was ~3.5 μs per cell; Burst ~0.7. A pack with one target computes one full leader path; followers take short paths to its trail. The user accepted suboptimal follower paths as natural for beasts. Cell answers are cached only within one search. Neighbors asked about one cell up to eight times; nearby water required two dozen block reads. Without caching, search was 3.7 times slower (13 versus 3.5 μs per cell in the Editor). A permanent mask was rejected for the earlier reason. An unreachable target yields a path to the closest visited cell, so the creature approaches the foot of the obstacle instead of standing still.

Connectivity graph, user choices on 2026-10-04: 8³ sections, with passage width recorded on transitions (option A). Separate width-class graphs were rejected for memory/rebuild cost after destruction. The graph uses a reference body and longest moves, so it can only overestimate connectivity: “no path” is reliable; detailed search disproves extra “path exists” answers at a time cost. An area absent from the graph means “unknown”, avoiding false rejection near the loaded edge.

Cell cache, 2026-10-04: the user proposed permanent traversability caching; memory (~100 MB worst case) was considered minor. Both caches were built/measured. Cell-region cache stayed: graph search for an open route fell from 0.82 to 0.30 ms. Body-class traversability cache (space/support/water flags via volume sums) improved both wolf and 3×3 body by 10–15%, but cost three times more to build and used a dense 32 KB per chunk per body class; the user rejected it after memory measurements. Region cache stores only sections with support (1.1 MB instead of 16 MB for 200 chunks). Search time goes into node tracking/hash tables, not cell calculation. A dense local search grid instead of hashes is the next optimization. Removed version: commit 396979a.

A jump edge is shorter than a real jump; graph/substeps cannot match exactly. The user accepts a mob falling instead of calculating ballistics for every descent.

Pathfinding, user choice on 2026-10-16 (R16): one mode-agnostic A* core with unmanaged mode-rule structs. The job chooses the mode once; Burst compiles the core for each mode without virtual calls. Fixed-height flight was removed: a flyer without a species is invalid content. Bat flight uses sloped straight segments with changing height instead of “up → horizontal → down” between columns. The broken line remains for neighbor-step checks and fallback. Acceptance is “roughly similar”: cells, node count, and tie resolution may change. Cost: long straight segments are checked separately; 36 m flight rose from 0.046 to 0.094 ms. Contract: [navigation.md](../rules/navigation.md).

Flight refinement on 2026-10-06: free-air straight segments check the full box and current/target height range, without support or graph. This removes the need for ground within 8 m below the start. Budget allows a partial segment with continuation; an obstacle keeps ground fallback. Contract: [navigation.md](../rules/navigation.md). Since step 10, surface routing controls height; a bounded volume search runs near a live target. New requests continue partial paths. A full 3D graph would multiply nodes without helping long-distance flight.

User choice on 2026-10-15 (R12), implemented and accepted (“okay, commit”): `GroundMobPathFollower` and `FlyingMobPathFollower` return one result through `MobSteeringCalculator`, using readonly `MobSteeringInput`/`MobSteeringResult` values. Request/stuck policy, route state, and speed are shared. The goal is to separate following calculations without a second ECS write scheme. Cost: an explicit follower/result boundary. `SteerMobsAlongPathsSystem` remains the sole owner of Direction/MobArrived/MobSteering/Flight.TargetHeight and requests. Route state stays in components; current behavior is preserved.

Do not add combined routes or mode switching now. At the first such feature, movement capabilities and active mode must be separate. This is a future extension boundary, not new R12 modes. Search stays in separate R16. Order, check results, and acceptance: [R12 plan](../docs/plan-code-rework.md#r12-разрез-рулёжки-моба).

<a id="поведение"></a>

## Behavior

User choice on 2026-10-01, design on 2026-10-02:
- Graph: OOP state/condition classes with no mutable fields, one instance/species, an asset of SerializeReference blocks;
- Mob data: component with state, entry tick, target, patrol point, decision tick;
- Pure decision receives data, prepared perception/visibility/navigation, home/pack permission, and returns state/intent;
- Intent requests navigation/action state machine work; it does not write other components;
- Expensive path/voxel visibility calculations run outside decisions.

Refinement on 2026-10-05: each species graph is one `MobBehaviourDefinition` asset with a state list. Inspector chooses transition targets from the same asset's states and stores stable keys. The user chose this over one asset per state so species behavior is visible in one file.

A new class means new behavior, not a new species. One system/flag per state would scatter the graph and permit multiple states; a mutable mob object would hide data from debugging/replication/reproduction. A behavior tree was rejected as extra complexity for three species.

КП3 feedback on 2026-10-05: after losing a player around a corner, a mob “senses” the true location for ~3 s, then searches the last point. Chosen over long search or radius hearing: searching around a corner looks stupid; hearing prevents sneaking from behind. Werewolves jump onto ledges up to 2 blocks, like player pull-ups; a 3-block cliff remains shelter.

Vision/chase, user refinement on 2026-10-06: 16 m range and 120° cone apply to first detection. Keep current `MobTarget` through full rays to head, chest, and feet; one clear ray is enough, without a cone. Separate `ChaseDistance` is 96 blocks inclusive on XZ, ignoring height. Beyond it, chase stops regardless of memory source. Use the enemy's current position; an old nearby point cannot bypass the limit. Invisibility, death, ignore, and return-home checks remain; memory after lost visibility is unchanged.

Airborne heading, user choice on 2026-10-13: a ground mob keeps its takeoff heading until support returns. Slow air turning was rejected: switching sides of a path point would still turn a falling body. Server computes the rule, also for attack start, so visible heading matches the hit. Controlled flight, water, stepping, and climbing keep normal turns. Contract: [movement.md](../rules/movement.md).

Species attack table, M8 (2026-10-16): each row has action, distance, weight, cooldown. One attack block chooses a row using `DeterministicRandom`. One block per attack would bloat each species graph; the old single attack field cannot describe a large monster's move set. Row cooldowns are entity components; selection is a pure snapshot calculation.

<a id="случайность"></a>

## Randomness

DeterministicRandom hashes seed, NetworkId, stream, tick, and roll number: a stateless PRNG. Subsystem streams keep patrol from shifting attack rolls. NetworkId without seed would repeat “mob #5” across worlds. Server AI determinism supports bug reproduction, not owner replay.

<a id="стаи-и-спавн"></a>

## Packs and spawn

Camps use a seed/coordinate hash. Rare roamers do not spawn in view. Background density would turn a clearing into a farm instead of a trip toward a visible goal. Locations will serve M15 structures.

The full `(seed, chunkX, chunkZ, kind, slot)` key distinguishes occupancy from death records. Hash is only for randomness; pack ID does not define a camp. User decision on 2026-10-07: one timer per camp. Each kill resets the full duration; any player within its whole chunks plus one chunk along XYZ pauses it. Original location boundaries survive death/chase; a future castle may define the full range explicitly. On expiry, remove all records together and check all missing locations before spawning them together. The first whole group may exceed a small budget. This prevents guards respawning behind players during a long clear. Components store state, without a service registry or creationIndex; memory-only until M12.

Current position determines unloading; a pursuer retains its original slot/boundaries. Simulation area surrounds all server players: host ChunkStore also contains visual camera residents. Unload is not a kill, but unfinished camp memory also blocks unloaded members from returning.

User balance on 2026-10-07: camp reset after 15 minutes (27000 ticks). Since 2026-10-19 (M8 step 3), data defines camp population: weighted compositions with weighted species-slot rows and an optional leader. The world chooses a composition, not a species; a single-species camp is a one-row composition. Values: [content-configs.md](../rules/content-configs.md). Roamers have no home and spawn outside every player's view. A broad server cone instead of exact frustum is conservative: the server does not know client window format. Unknown chunks are not proven walls.

A pack is a server entity; a mob carries its ID. Decision on 2026-10-16, implemented on 2026-10-19 (step 3 of [M8 results](../docs/milestones-done.md#m8-крупный-монстр)): combat pack and path group are separate. **Camp:** a closed group. Spawn assigns the same ID to all members, including a different-body leader. Neighbors/distance do not change membership; roamers cannot join; the target is shared at any distance. This applies to all camps, not just the gang: one camp rule instead of two mechanisms (user choice on 2026-10-19). **Roamers:** dynamic grouping by relations and proximity only. Movement mode, typical box, and attack range are no longer checked; `TypicalBox` was removed because navigation handles body shape. Reason: the troll leader and goblins could not share a pack due to body differences. The old 2026-10-06 rule compared body classes for uniform packs; roaming packs no longer need uniformity.

Join at 16 m, leave at 24 m by full 3D distance; membership is connected neighborhoods. User refinement allows only mutually friendly/neutral pack members. Check every cross-group pair before merging to prevent hostility through a neutral intermediary. Greedy `NetworkId` order gives reproducible groups; relation changes split enemies next tick. One owner updates membership before alerts/queue. Transfer memory without extending `SeenAtTick`, only for a shared target hostile to every living member.

User refinement separates mob factions from player PvP teams: all players belong to shared `MobFaction.Players`. Species choose an enum faction. `MobSettings` stores symmetric relation pairs and a separate within-faction relation, Neutral by default. Spawn copies the row to replicated `MobFaction`; no mutable-diplomacy service. `FactionPackGroupRelations` exposes it to packs through narrow `IPackGroupRelations`. Vision, memory, late attack starts, and combat targeting use the same rules. Neutral is not selected as an enemy; manual effects and voluntary PvP retain earlier permissions. Contract: [mob-behaviour.md](../rules/mob-behaviour.md).

Refinement on 2026-10-06: server `PersonalSpace` defines desired spacing while keeping physical capsule size and passage width. A separate system after physical separation limits total per-tick body shift; walls and third capsules can compress spacing. Values/contract: [movement.md](../rules/movement.md).

Each pack has one ECS queue with the last granted `NetworkId`; a stable round gives everyone a turn. Slots cost the species price (troll 2, others 1). Limit is the camp budget, or the minimum setting among living roaming members: mixing species does not multiply attacks. The leader gets priority before the round and revokes permissions not yet started; while it waits, others get no new slots. User choice on 2026-10-19: gang 3 slots, troll 2, so one goblin pressures beside an attacking troll and telegraphs stay readable. “Troll takes all” left the gang idle; “troll costs 1” made combat chaotic. A cost above the limit is granted when the queue is empty, otherwise a troll in a roaming pack with limit 1 would never attack. During merges, started attacks finish; new ones wait for capacity. Permission lasts through approach and the whole action. A member that fails to approach releases it on timeout; the same owner records late starts in Cleanup. Others retreat to waiting range. Ring slots were rejected in favor of physical capsules and soft personal spacing. Return home/ignore retain priority. Owners, memory, values: [mob-behaviour.md](../rules/mob-behaviour.md).

Only camp mobs have a home (2026-10-05); roamers have no tether. Camp is a spawn condition, not a species: one species can do both. Beyond its limit, a camp mob drops its target and runs home deaf/invulnerable, then fully heals. Otherwise players could finish it from behind, or attacks restoring aggression would make it oscillate at the boundary. The user accepted this cost for fair retreat/co-op distraction. The limit allows about ten blocks of retreat, not dragging a mob across half the map.

<a id="провокация-и-свой-огонь"></a>

## Provocation and friendly fire

M7 load run (2026-10-08): goblins shot players through allies and silently finished wolves/bats at their feet. To the victim, the archer was an ally, so it did not retaliate. User decisions on 2026-10-08:

- **Line of fire.** An archer does not shoot through a non-enemy. It tries other body points; if all are blocked, it steps aside. If the line is blocked at release, it does not fire. Ally-speed margin prevents shots into a melee crowd near the target.
- **Stray hits cause damage, like Minecraft.** Neutral damage is allowed; without it, physical bodies would be dishonest (a player hides behind mobs, and a body stops an arrow).
- **Provocation.** A neutral or enemy that hits a creature becomes its enemy. User refinement on 2026-10-08: nearest visible attacker that ever hit it > nearest valid remembered attacker > nearest visible normal enemy. Direct-damage memory stays on a loaded mob until full healing, regardless of last-seen timeout. The whole pack retaliates against an outsider; player attacks on neutral creatures work the same way. A packmate causes a one-on-one duel. Membership ignores provocation, or packs would split and the victim's branch would start an internal faction massacre.

Rejected: mob projectiles passing through allies (a strike through a mob is a system bug), and damage without provocation (death without retaliation). Contract: [mob-behaviour.md](../rules/mob-behaviour.md#провокация).

<a id="здоровье"></a>

## Health

A regular mob's health bar fades a set number of ticks after a hit, showing whether another strike will finish it. Hidden health is considered for bosses. Shared fighter services already handle bars and body state.

<a id="отмена-удара-по-досягаемости"></a>

## Canceling strikes by reach

User choice on 2026-10-17 (“start + cancel before lock”): the troll swung at an enemy it could never hit (below a ledge or gone during windup). An `IsReachChecked` attack row starts only if the enemy is inside the strike volume with a small margin, and cancels windup before heading lock if the enemy leaves a larger margin. After lock, finish the strike so players can dodge it. Orient the volume toward the enemy (windup still turns); margin is horizontal only. Height is the actual judged strike height. This is a row flag, not a global rule: wolf/bat/goblin keep distance-based starts (a lunging bite reaches beyond its volume). The same mob-phase system cancels it, keeping one action-state owner. Contract: [mob-behaviour.md](../rules/mob-behaviour.md).

<a id="упреждение-замаха"></a>

## Windup lead

User choice on 2026-10-17: troll aim uses slight lead, “like goblin archers”, configurable share 0.7. As with archers, aim intelligence belongs to the creature: adjust the AI look point; strike/volume stay unchanged. Lead time runs until active-phase start; a tick cap keeps early long-windup aim near the enemy. No vertical lead: the strike needs only heading. Values live in the attack row; zero for other species. Contract: [mob-behaviour.md](../rules/mob-behaviour.md).

<a id="тяжёлый-монстр-прерывание-толчок-свои-под-ударом"></a>

## Heavy monster: interruption, knockback, allies in the strike

Agreed on 2026-10-17 (M8 step 2). Troll interruption only works in windows. A species flag adds a component; the single interruption system ignores external requests outside interruptible action phases. In a window, it uses the species' long duration instead of the effect duration. Self-stun (long tornado ending) is distinguished by source==target, so stun requests carry a source; no separate self-stun path. Unparryable is an action flag: the parry filter reads the attacker's current action and does not consume the window. Heavy-target knockback uses a target strength share instead of editing every effect. A separate instruction in the same wave scatters allies using “own faction” targeting (knockback/interruption without damage), independent of gang ID. Tornado movement/spin are action fields read by the attack block (chase-speed share) and rotation system (rotation beyond species turn limit). Contracts: [combat.md](../rules/combat.md), [mob-behaviour.md](../rules/mob-behaviour.md), [movement.md](../rules/movement.md).

<a id="прыжок-действия"></a>

## Action leap

User choice on 2026-10-18 (“jump up to 4 m”): troll belly flop is a real leap toward the marker, not an in-place pose hop. Leap is action data (`LeapDistance`/`LeapHeight`), executed through requests. The leap system requests self-knockback (`KnockbackRequest` with source=target). Existing systems still own velocity/impulse; species knockback share does not reduce self-impulse. Distance is fixed: clients derive the marker from replicated state/heading without a new network field. “To the target, but no farther” would require replicated distance. In flight, the body is held by “left ground during leap windup”, not a new resolver dependency on gravity. Contract: [combat.md](../rules/combat.md).

<a id="рывок-с-разбега"></a>

## Running charge

Agreed on 2026-10-19 (M8 step 3б): a spearman winds up cartoonishly in place while aiming, then runs straight until enemy contact or range limit. Miss → skid; wall → slap and stun. Straight movement is a flag on existing action movement (user choice “A”: one movement mechanism, no separate dash field). During movement phases, the body runs on locked heading. Steering executes “run straight” immediately at full share without path/avoidance; otherwise a wall would steer the charge aside and acceleration would consume it. A hit ends the charge by starting a separate recoil action, not shortening the phase. Instruction timing comes from the definition timeline, so a cut phase would emit a recovery hit. A new launch also gives clients the outcome through replicated definition ID without a “hit” event (absent; see debts). Recoil is real: self-knockback backward from heading (`AgainstAim`), not just a pose. An instruction-free action has no purpose and fails catalog validation. Wall impact requests self-sourced stun, like long tornado ending. Contracts: [combat.md](../rules/combat.md), [mob-behaviour.md](../rules/mob-behaviour.md).

<a id="бросок-своего"></a>

## Throwing an ally

Agreed on 2026-10-19 (M8 step 4): troll throws a gang goblin in a 45° arc. It is an attack-table row conditioned on “someone within grab reach”, not another graph state (option A: graph does not grow). To allow the 7–18 m row, troll combat entry and gang-queue approach use 18 m; tornado ranges shrink to 9.75 m so they do not occur farther than before. The interruption window covers the whole 1.5 s windup, including grab. A partial-phase window would need another action field (user choice). If the goblin dies in hand, troll looks confused at the empty hand: a new separate action launch, like spearman recoil, without a player reward. Refined on 2026-10-20 (user choice): the chosen goblin freezes until thrown, or it could run away and leave the hand empty. If nobody is found, windup ends silently; confusion is only for death in hand. A thrown body remains a mob flying through its own impulse. Do not add projectile components: projectile code destroys its entity and would become a second position owner.

<a id="начатый-дальний-выстрел"></a>

## A ranged shot already started

User refinement on 2026-10-08: once an archer starts drawing, enemy approach does not cancel it. Before release it may stop or retreat facing the enemy while continuing to draw. User choice on 2026-10-16 separates “back away” from “run away”. While drawing, or when caught within 2 m (then firing to defend itself), it backs away facing the enemy at share 0.5, like a player with a charged bow. If not drawing and the enemy is 2–6 m away, it turns and runs at full speed. One speed source: MoveSpeed stat with bonuses; an action sets only a share. The 2 m threshold is needed because the player is faster (6 versus 5 m/s); otherwise a chased archer would never fire. A separate draw branch preserves the started action and temporarily delays approach/sidestep. Active aim maps to the existing turn permission through its owner. No component/serialization expansion. Contracts: [mob-behaviour.md](../rules/mob-behaviour.md), [combat.md](../rules/combat.md).

<a id="рёв-и-фаза-здоровья"></a>

## Roar and health phase

Agreed on 2026-10-21: at half HP, after its current action, troll performs one uninterruptible roar. The graph selects a required row; replicated `MobCombatPhase` stores the phase. No separate phase system. Return home resets it after actual full healing. There is no inter-action pause to shorten, so new second-phase row cooldowns drop by 25%; windups and punish windows stay unchanged. Buffing the living gang is a normal status through shared pack-member targeting; the client catalog defines visuals read from replication.

Manual-review refinements (option A): during roar preparation, troll stands and turns toward the enemy within the species limit. Heading locks from active phase; active/recovery root through `RootedPhases`. Four seconds cover the whole action: short preparation with a clear backward lean, wave, held forward lean/head sway, then a fast return. This lets players read intent, roar, and ending. Health, full roar length, and buff duration were accepted as normal balance; do not restore earlier values after acceptance.

To reduce the open mouth entering the torso corner while swaying, a small forward head offset was agreed; normal intersections are allowed. Use `PosePart.Head.Point` from shared `TrackTorsoPlacer`. Rest-head offset in the placed neck uses body axes and does not rotate sideways with the head. Values and acceptance are in [M8 results](../docs/milestones-done.md#m8-крупный-монстр); current contracts are in rules.
