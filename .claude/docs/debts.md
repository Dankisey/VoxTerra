<a id="долги-и-открытые-решения"></a>

# Debts and open decisions

Read before a new task. This file holds unfinished work, deferred decisions, and unconfirmed acceptance. Implementation order is in `roadmap-to-mvp.md` and the current milestone plan.

- **To do**: remaining work, with a return condition and closure check.
- **Decide**: ask the user when a task reaches this question.
- **Visual**: needs user checking; tests do not replace it.

Delete closed entries. Accepted results belong in `milestones-done.md`; decision reasons in `decisions.md`.

<a id="сеть-и-репликация"></a>

## Networking and replication

<a id="сделать"></a>

### To do

- **Parry window start.** Statuses already replicate `AppliedAtTick`, but predicted cosmetics in `ParryWindowRules.IsStrikeParried` check only the end. A strike before opening can look parried while the server applies damage. Read both status boundaries and test a strike before opening.
- **Predicted child projectile.** A projectile emitted by another projectile's hit on the owner's ability-start tick may share its prediction key. No such content exists; when added, split keys and test confirmation.
- **Event visuals.** Clients do not receive hit/land events for other actors' actions. Add a one-time network fact with event and action instance when first needed, following `CombatParryMessage`.
- **IL2CPP and fixed buffers.** Generated replication code copies buffers in a pointer block; verified in Editor and Mono builds. On the first IL2CPP build, run `ReplicationRecordedBytes` baselines and mirror smoke checks.
- **Velocity traffic.** Moving combatant changes use reliable RPC every tick. If traffic grows, measure an unreliable channel and a change threshold.
- **Debug team, PvP, and ability changes.** `CombatDebugAuthority` accepts requests from any client and registers on every server, including dedicated servers. In release, players could change their own team/loadout. Close this with the team/ability selection window, no later than release: remove it with the window or guard it with `UNITY_EDITOR || DEVELOPMENT_BUILD`, like `MobDebugSpawner`. Scheduled in [M9 step 10](plan-m9.md#отладка-и-читы): the operator cheat menu replaces it.
- **Live appearance change gate.** The Esc menu Appearance button and the server live-change path work only in `UNITY_EDITOR || DEVELOPMENT_BUILD`; any dev-build client may change its own look. In [M9 step 10](plan-m9.md#отладка-и-читы) move the button into the cheat menu and accept changes only from operators.

<a id="не-воспроизведено"></a>

### Not reproduced

**Client arrows, 2026-09-30:** the host could not see them; on the client they passed through an already hit target. In the next session, with no code changes, emission, broadcast, confirmation, and cancellation worked. Initial logs were overwritten; cause unknown.

If it returns, apply `.claude/tools/diagnostics/arrow-diag.patch` (`git apply`), build, and repeat. `[ArrowDiag]` logs emission decisions, creation, spawn/cancel broadcast, receipt, and prediction. Copy `Builds/host.log` and `Builds/client.log` **before the next run**, then remove the patch.

**Host Transform errors, 2026-10-05:** one live-host run (Play, host, F2, leave Play) filled the console with `MissingReferenceException` from `WriteEntityStateToTransformSystem`: the network registry retained a destroyed `Transform`. No mob appeared in that run; F2 likely arrived before player spawn. Three later runs were clean. If repeated, identify which object was destroyed without `NetworkObjectRegistry.Unregister` and the tick/scene shutdown order.

<a id="решить"></a>

### Decide

- M9 uses IP only, with Radmin VPN for internet play (2026-10-24). Before release: is matchmaking/NAT traversal needed, and Steam Relay or Unity Relay?
- **Solo host pause.** M9 has no pause ([reason](../decisions/architecture.md#сессия-и-подключение)). Decide after playtests; a real pause needs a game tick counter separate from FishNet `TimeManager.Tick`.
- **Login with password.** Identity is a client GUID plus a changeable nickname. Add password confirmation with M12 disk storage; later link the GUID to Steam.
- **Unique nicknames.** Duplicates online are allowed while play is among friends. Decide before public servers.

<a id="глазами"></a>

### Visual

- **Combat history cleanup on entity destruction.** Since 2026-10-04, `CombatHistoryCleaner` removes accepted actions from `CombatHistory` on `OnEntityWillBeDestroyed`. Tested, not checked live. Kill a mob (body removal) and leave as a player on host/client; the server console must stay error-free.

<a id="ecs-и-мобы"></a>

## ECS and mobs

<a id="не-воспроизведено-1"></a>

### Not reproduced

**Troll, 2026-10-17 (M8 step 1 manual check):** it briefly shook side to side on a couple of turns. Synthetic cornering/circling-target tests (`MobSteeringTests.Troll_*`) and presentation-stand rotation did not reproduce it. If repeated, capture host Ctrl+F2 labels/path (state, path response) and F3 coordinates. Water trapping was found and fixed ([voxel-world.md](../pitfalls/voxel-world.md#неплавающий-моб-застрял-на-дне)).

<a id="сделать-1"></a>

### To do

- **Path costs: enemy proximity and hazardous blocks.** Water/edge surcharges exist. There are no hazardous blocks yet; hostile mob proximity needs behavior data. Add with step 7 behavior or the first hazardous block.
- **Connectivity graph remainder.** The server radius's outer ring has no graph because it needs 26 neighbors; search runs without it there. Width/height within regions are unchecked; water restrictions are absent. The reference body swims (M7 step 6а), so the graph may incorrectly claim a nonswimmer can cross deep water. Detailed search rejects it but spends its cell budget. With M13 block edits, rebuild the chunk graph and neighbors together with cell regions.
- **Mob breath.** Only players have breath/drowning (`BreathComponent`, M7 step 6а). Nonswimmers walk deep-water bottoms without damage; swimmers do not dive. Add for the first species needing drowning, using the same `UpdateBreathSystem` and species-shape eye position.
- **Camp memory before M12.** Stable location keys, fixed chunk bounds, and a shared timer live in ECS: 27000 ticks (15 minutes), reset on each kill, paused by a player in the area plus one chunk XYZ. Host restart resets clears. In M12, save keys, bounds, and remaining time on the server; memory is currently RAM-only.

<a id="персонаж-камера-и-отображение"></a>

## Character, camera, and presentation

<a id="сделать-2"></a>

### To do

- **Weapon grip query separation.** Deferred: revisit extracting grip queries from `WeaponAssembly` when the weapon system expands. Queries currently depend on the same live weapon parts as placement, so splitting now adds coupling. Close by reviewing the need with that expansion; if extracted, preserve one owner of placement/lifetime and avoid duplicate state.
- **Zoom sensitivity.** `MouseLook` divides wheel input by `WHEEL_NOTCH = 120`; `FreeZoomStep`/`CombatZoomStep = 30`. A fine wheel (~3°) gives smooth zoom; a normal wheel (120 per notch) jumps across the 3–12 m range. Decision 2026-09-03: address with settings UI, user sensitivity, and at most one notch per frame (`math.clamp(scroll / WHEEL_NOTCH, -1f, 1f)`). Show raw `mouse.scroll.ReadValue().y` for measurement. Scheduled in [M9 step 9](plan-m9.md#настройки).
- **Crawl breathing turn.** The crawl head looks forward-down and never turns to breathe (user agreed to defer 2026-11-03). Add a head turn toward the recovering arm every 2–3 strokes as a separate clock when swimming gets polish; check the head stays outside the hands (`HandGripTests`).
- **Hair swing.** Ponytail and long hair are rigid on `Head` (user choice 2026-10-26). Give them a bone and motion like `TailMotion` when the rigid look bothers on the stand or in play, and check with the [animation principles](animation-principles.md).
- **Werewolf paw slide at the trot→bound switch.** The wolf passes 3 m/s, but the switch waits for the first leg's lift and happens near 4.5 m/s; there a planted hind paw can slide up to 0.08 m per frame for about three frames, because creature strides use the reach almost fully and a landing is aimed for the speed before the acceleration. The user accepted the look on 2026-11-07. If it shows: put acceleration into `BodyPathPredictor` so paws land further ahead while speeding up (also changes bipeds while they accelerate), or start the switch just below the threshold.
- **Orc loincloth.** User decision 2026-11-08: every race except the human wears its own loincloth instead of underwear. The orc already in production still has the underwear torso; redo its torso bottom with an orc loincloth (sketches, user choice) after the wolf.
- **Wolf hands ahead of the wolf transfer.** User choice 2026-11-08: the accepted wolf hands are already in production through a hands-only manifest (`character_study_import.py wolf`, `VoxTerra > Characters > Build Wolf Hands`, which only sets the hands of `WolfBeastfolk.asset`); the rest of the wolf still comes from `character_wolf.py`. The hand fur uses the old wolf skin ramp step 0 and the pale palm is baked until the wolf palettes are redone. At the full wolf transfer, extend the `wolf` entry into the whole race and rename the menu to Build Wolf Content. If a feral ever holds an item (for example a magic staff), keep the claws of that hand in: today claws come out for any visible action on both hands (user 2026-11-08).
- **Shared tail rest pose and the wolf tail chain.** User decisions 2026-11-08: every tail rests in one gentle S pose, lizardfolk included: Tail -25 deg, TailMiddle -25 deg, TailTip +30 deg in pitch (negative is down; chosen on the sketch stand, not yet in code); a short tail on the Tail bone alone only looks slightly down. The wolf `Flame` tail is three rigid sections on Tail/TailMiddle/TailTip ([plan-m9](plan-m9.md)); the wolf tail row becomes Flame and Short. To do with the wolf transfer: the rest pose in the shared tail settings for chains, wolf content on three bones, and ground clearance checks for lizardfolk and wolf standing, seated, and running.
- **Race detail upgrade path.** Human and orc use `character_study_import.py` + `RaceContentBuilder` (orc 2026-11-05: own boots, human finger hands). Wolf and lizardfolk still use the older gray generators (`character_<race>.py`, which draw from `character_human.py` shapes) and `LizardContentBuilder`; their eyes, palettes (flat ramps), and the shared hands/feet (IDs 3–6) stay old. Each race moves to the study import when it is redone; remove `LizardContentBuilder`, the old generators, and the shared hand/foot parts once no race uses them.
- **Goblin head at the new detail level.** User idea 2026-11-05: orc sketch C (accepted human skull with an orc lower jaw, wide nose, stern eyes, heavy brows) may become the base for future goblin heads. Kept in `Logs/Codex/2026-11-05/GoblinHeadIdea/` (MaleHead.vox, Ears.vox, pivot (20, 0, 11) in x, up, depth; render column C of `OrcHeadSketches-labeled.png`). Its chin has a checker step under the jaw to fix. Revisit when goblins get their detail upgrade.
- **Human part IDs.** After all races are upgraded, renumber human parts to the start of the ID range (user wish 2026-11-01): new hands/feet are 99–102 and brows 97–98. Saved appearances store row indexes, not part IDs, so renumbering is safe, but the catalog, race assets, manifest, and tests must change together.
- **Color space.** The project is linear, yet vertex, block, and ramp colors reach shaders raw, so everything looks lighter than in MagicaVoxel. Kept on purpose to match the accepted renders (2026-11-01). Fixing it means converting world, character, and UI swatch colors together and re-approving the look.
- **Human blush and eye variants.** Blush was removed with the detail upgrade; redraw it at 1/32 m if wanted. Each gender has one face; decide how eye options change before adding more faces.
- **Troll fall pose.** The troll has the `Fall` layer with an empty track (user 2026-11-04: all humanoids reuse one fall pose, troll later). Give `TrollBodyAnimationSettings.FallPose` the shared track or a heavier copy, then check the club hand, belly, and loincloth in the pose ([Fall](../rules/character-presentation.md#падение)).
- **Taller body proportions (user decision 2026-11-02):** in progress; agreed values, order, and checks: [plan-m9.md](plan-m9.md).

<a id="глазами-1"></a>

### Visual


- **Menu polish.** Main menu background is a flat color: replace it with a Minecraft-like panorama (a prepared picture, not a live world). Pause dims the world: add a URP blur pass when the menu is open, checked on Vulkan.
- **Server status in the list.** The saved server list shows no ping, player count, or description: that needs a small status query answered before `JoinGate`.
- **Normal ground wing folding:** 70° lowering, 150° forearm bend. Tested; bat Stagger has a separate wing-support pose. Check normal landing with the first creature that both walks and flies.
- **Remaining Vulkan checks.** User accepted it as the main API on 2026-10-09. Check world, water, shadows, outlines, combat effects, and host/client smoothness. Mass combat, moving with chunk loading, and other target GPUs remain unchecked. Compare the same build with `-force-d3d11` or `-force-d3d12`; completed measurement conditions/results: [architecture.md](../decisions/architecture.md#графический-api-windows).
- **Bow aim camera and bow tilt (2026-10-08).** CameraSettings: 1.5 m behind eyes, (0.8, 0.35) m toward shoulder, 6 ticks. BowDraw: torso leans back −6°; bow tilt unchanged. Before/after frames: `.claude/otherFiles/aim-preview`. In-game check: transition feel, looking up/down and near walls, torso lean seen by others (player/goblin).
- **Arrows in bodies (2026-10-08).** Minecraft-like placement through BodyRestLook, following chest/head bone after the frame pose, owner arrow stopping near the body for 0.3 s. Check player, goblin, werewolf, and bat: tip does not protrude, shaft does not float, arrow follows without jitter, owner shot neither passes through nor snaps back. Player torso box has not been tested against the mesh. If tips protrude, increase TipInset or adjust `MovementSettings.PlayerHitbox`.
- **Provocation and line of fire (2026-10-08).** In a mixed crowd, goblins do not shoot through wolves/bats near the player: they step aside and lower the bow if blocked at release. A stray arrow wounds a wolf; its pack retaliates against the goblin. Hitting a packmate starts a duel; others stay out. Without a target, release aim is 16 m forward; check for pose snaps.
- **Parry blade roll:** `_bladeRollDegrees = 0`; the blade may face the wrong way flat-side first. Check and adjust `Settings/Combat/Animations/Parry.asset` if needed.

<a id="бой-и-прогрессия"></a>

## Combat and progression

- **Held weapon, M10.** `EquippedWeaponId` currently selects two starter weapons by key. On 2026-10-15, the user deferred the full Weapons/player modes contract until M10 loot/equipment. R24 currently agrees only on a repeated visible-action lookup through the existing resolver. In M10 planning, decide separate Weapon IDs and mode, multiple weapon instances, selection from step state for Switch+Primary on one tick/replay, active action/DefinitionId source, and presentation. These are future planning questions, not an approved implementation.
- **Zone order tie-break.** `ZoneFiringOrder` sorts by `ExpiresAtTick`, then position. Two zones with equal expiry and position have no further key (zones have no `NetworkId`), so damage request order can follow group order (constraint 10). Add a stable key or prove the case cannot happen; check with two same-tick zones at one point.
- **Katana test defaults drift.** `CombatWeaponDefaults` copies `KatanaStrike*` asset values, but `CombatCatalogAssetTests` checks only a nonzero hash. Compare the defaults with the assets in a test.

<a id="решить-1"></a>

### Decide

- Full class/weapon/ability set; MVP is one class and two weapons.
- Level count, ability ranks, and branch level.
- Initial passive-effect conditions and their tick evaluation order.
- Players in one fight and boss health scaling by group size.
- Point/specialization respec: allowed, free, or resource-based?
- Instance timing: [CLAUDE.md](../../CLAUDE.md) requires them before MVP; [concept.md](concept.md) and [roadmap-to-mvp.md](roadmap-to-mvp.md) place personal islands in M17 after MVP. No explicit deferral was found. Agree the MVP boundary rather than choose from conflicting entries.
- How to meet MVP's couple of POIs and checkpoint respawn before M11 when structures/obelisks are in M15. Respawn is temporarily at spawn; milestone order is unchanged.

<a id="мир-и-сохранение"></a>

## World and saves

<a id="сделать-3"></a>

### To do

- **Generated updrafts.** `Updraft` blocks (M7 step 6б) exist only in a debug-course column. Add them with biomes/structures (M14–M15): near cliffs, drops, and above POIs.
- **Terrain changes and saves.** Changed `TerrainSettings` alter the world on the next server start; saved deltas do not protect against this. With M12 saves, store/check terrain parameters and generator version with the world.
- **World debug course.** `TerrainSettings.asset` enables `TestCourse` near spawn for M7 climbing/swimming/glider/navigation checks. Disable when real ledges, block edits, or structures arrive, no later than release.
- **LOD and greedy meshing:** unnecessary by the M3 measurement. With increased radius or structures, remeasure frame time, drawn chunks, and mesh memory before choosing LOD settings. Accepted visual radius: 8 chunks.
- **Chunk edits, deltas, and saving:** M13. Required safety fallback is not implemented: server sends the base chunk hash, client compares and requests a full chunk on mismatch. Full chunks are allowed only as a network fallback; disk stores deltas. Biome map is M14; currently one terrain type per world.
- **Mounts:** outside MVP; separate planning afterward (decision 2026-09-25). A mount adds a third speed and acceleration; some rigs must support a rider. Mounts may swim and boost swim speed: water speed is the `SwimSpeedShare` stat (M7 step 6а); mounts change the stat, not its formula. Swimming moved to M7 step 6а (2026-10-04).

<a id="решить-2"></a>

### Decide

- POI structure generation across chunk borders without load-order dependence.
- Region size in chunks and world-map UI contents.
- Persistence: server files, separate process, or database.
- Personal-island building block source.
- Full teleport restriction list.

<a id="контент-и-выпуск"></a>

## Content and release

<a id="сделать-4"></a>

### To do

- **Debug path arrays.** Lower-priority allocation source from the post-static audit; measure with `AllocationCounter` before changing.
- **Live code-documentation hooks.** Payload tests passed, but live Codex/Claude hook loading and firing remain unverified; Codex trust review is pending. Check both hosts in a live session and record the observed reminder before closing.
- **Cloud config delivery.** Local Addressables need no cloud; CDN URL is unset. After choosing hosting, configure Remote.BuildPath/Remote.LoadPath and remote catalog; publish initial bundles and an update while retaining content state. Close with a build check: first load, cached restart, updated balance before a session, compatible host/client combat hash.
- Finished weapon art and user-facing UI are missing; stages are in the roadmap.
- **Combat content inspector.** User feedback on 2026-10-05: ability settings (`ReferencePicker` fields in SaintsField) have too much visual clutter. After the behavior-brick picker drawer (M7 step 7.1), show whether it fits combat assets and ask what specifically gets in the way.

<a id="решить-3"></a>

### Decide

- Build distribution method. Windows desktop is already the accepted target; base frame/memory budgets on it.
