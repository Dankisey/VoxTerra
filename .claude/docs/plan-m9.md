<a id="план-m9"></a>

# M9 plan: session and menus

Agreed with the user on 2026-10-24. Status: **in progress:** step 1 (R07–R09) accepted by the user on 2026-10-24; step 2 (R03 + R29 stage 3) accepted by the user on 2026-10-25 ([results](#шаг-2-результаты)); step 3 (UI foundation, menus, MVVM) accepted by the user on 2026-10-25 ([results](#шаг-3-результаты), [MVVM](#шаг-3-mvvm)); step 4 (editor mechanism, palette submenu) accepted by the user on 2026-10-26 ([details](#шаг-4-детали), [results](#шаг-4-результаты)); step 5 is in progress: the human race was accepted as a whole on 2026-10-26 and orc on 2026-10-27; wolf beastfolk accepted on 2026-10-27; lizardfolk accepted on 2026-10-28; frogfolk is next. One milestone with a separate user acceptance after each step. Do not start a step before the previous one is accepted. Roadmap entry: [roadmap-to-mvp.md](roadmap-to-mvp.md#m9-сессия-и-меню). Decision reasons: [architecture](../decisions/architecture.md#сессия-и-подключение), [presentation](../decisions/presentation.md#ui-stack-и-масштаб). Rework items: [R03, R07–R09](plan-code-rework.md).

<a id="цель-и-итоговая-приёмка"></a>

## Goal and final acceptance

Two people start, join, play, leave, and rejoin through menus only: no console, no Editor scene edits, no H/J keys.

Final acceptance, on a host plus a separate client and on a dedicated server with two clients:

- Return to menu and rejoin the same server: the editor is skipped and the saved appearance is used.
- Join a server with a different seed after leaving one: no prior world, mirrors, caches, or entities remain.
- Host start → stop → start in one process: no leftover native allocations or prior-session state.
- A client with a different build, replication schema, or combat content hash is rejected before spawn with a message naming the mismatch.
- Disconnect during the handshake and during the editor: both sides return to a clean state.

<a id="согласованное-поведение"></a>

## Agreed behavior

<a id="подключение-и-сессия"></a>

### Connection and session

- **Transport:** IP and port only. Internet play uses a virtual LAN such as Radmin VPN, which removes NAT problems. Check that Tugboat listens on all interfaces, not only localhost. Relay/NAT traversal stays in debts.
- **Scenes:** Bootstrap → Menu → Gameplay. Bootstrap keeps NetworkManager, profile, settings, and the session coordinator. Gameplay is loaded for one session and unloaded on exit; its SceneContext owns ECS, world, mirrors, and caches.
- **Handshake:** a FishNet `Authenticator` runs before any spawn. The client sends build version, replication schema fingerprint (R29 stage 3), combat content hash, profile GUID, and nickname. Any mismatch is rejected. Build version is stamped automatically at build time from `Application.version` and the short git hash.
- **Join flow:** client loads Gameplay (DI only; the world waits for the seed) → connects → `Authenticator` checks; a rejection unloads Gameplay and the menu shows the reason. Host, client, and dedicated server all load Gameplay before networking starts, so the handshake reuses the session's combat modules (agreed 2026-10-25). Accepted → client generates the world in the background → if the server has no appearance for this GUID, the character editor opens on a separate preview stage → client sends appearance → server validates and spawns. With a known GUID the editor is skipped. The player has no entity while in the editor.
- **Host setup:** Play asks only for the seed (random, or number/text). The session listens from the start on port 7770, or the next free port, but stays **closed**: `JoinGate` rejects other players with `SessionNotOpen` and always accepts the host's own client. Esc → Invite friends opens it, shows local IPv4 addresses with adapter names and the actual port, and changes the player limit (default 8, maximum 32; applies to new joins only). Closing again keeps present players. A dedicated server is always open and takes seed, port, and limit from command-line arguments (agreed 2026-10-25).
- **No pause.** Esc opens a menu and blocks gameplay input; the world keeps running, also for a solo host. Pause is a debt: game time is FishNet `TimeManager.Tick`, which advances on unscaled time.
- **Host leaving** ends the session. With other players present the host first sees “N players will be disconnected”.
- **Client end of session** returns to the menu with a reason: Host closed the session, Connection lost, Version mismatch (with both versions), Already connected, Server full. No automatic reconnect; a Reconnect button fills the last address.
- **Stale connection:** after a dropped link the server keeps the GUID until the transport timeout, so a quick rejoin gets “Already connected”. Measure the timeout during step 2 and report the number.

<a id="профиль-игрока"></a>

### Player profile

- Created on the client at first launch: a random **GUID** (the account and source of truth; later linked to a Steam account) and a **nickname**. One profile serves all servers; the host uses it too.
- `-profile N` selects a separate profile file, so two windows on one machine are two players. The Editor uses its own default profile.
- Nickname: Latin and Cyrillic letters, digits, `_`, 3–16 characters. It can be changed between sessions without losing the character. Duplicate nicknames online are allowed for now.
- A second connection with a GUID that is already online is rejected.
- The server keeps only **appearance** per GUID, in RAM, for the session (world) lifetime. Full character state arrives with M12 saves.

<a id="ui"></a>

### UI

- Stack: **UI Toolkit** (UXML + USS) for menus, HUD, and windows; world-space panels for labels above characters. Shared USS theme for fonts and control states (hover/focus, pressed, unavailable, pending).
- Scale: fractional, like Scale With Screen Size. Point or bilinear texture filtering is chosen by eye on the first screen.
- Art: references are Cube World, Trove, and Terraria. The agent writes prompts for an image generator; the user runs them, iterates by comments, and draws final assets in Aseprite at true pixel resolution. Generated images are concepts only. Build screens first with flat USS placeholder styling; final assets replace it without layout changes.
- Font: an existing pixel font with Latin glyphs; draw missing Cyrillic glyphs if needed. Record source and license.

<a id="персонаж"></a>

### Character

- **Races:** human, orc, beastfolk, lizardfolk, frogfolk. A race changes appearance only: its own part sets and palettes on the shared rig. Capsule, `BodyHitbox`, eye height, and camera are the same for all. Tails move through the shared `TailMotion` used by the werewolf ([step 5](#шаг-5-детали)).
- **Colors:** race palettes for three groups: skin (head, hands, feet), hair, eyes. Clothing color for the torso uses a shared palette. Network data stores palette indices, not RGBA. This also closes the hair/eye tint debt.
- **Torso** is the base body with starting clothing. M10 armor covers slots at display time and does not change the appearance data.
- **Models** come from the Tools/Vox generators; the user accepts each race on the stand.
- **Editor reference:** Cube World character creation: character on a stand in the world, a corner panel with ◀ ▶ selectors per option and a palette grid.
- **Live appearance change:** implemented now (server accepts a new appearance, others see it), entered only from the cheat menu. Later it attaches to a game mechanic; M10 armor display reuses the same path.

<a id="hud"></a>

### HUD

- References: Risk of Rain 2 skill panel layout; pixel-art density of the user's MagicGame HUD (`Dankisey/MagicGame`, `Assets/Sprites/HUD/`: animated wizard portrait, element icons).
- Health, stamina, ability cooldowns and charges, breath, active status icons.
- Nicknames above players (with a PvP mark).
- Party panel: nickname and health of each member.
- Menus draw above the HUD: the gameplay menu document has the highest sort order. Until the HUD moves to UI Toolkit, the IMGUI health bar hides while a menu is open, because IMGUI always draws above UI Toolkit.
- Mob health bar: shown while the mob is damaged or attacking any player; fades a few seconds after the last damage.
- Boss bar at the top of the screen with name and phase marks: shown while a boss is within a radius, even before aggression. A species data flag marks bosses.

<a id="группа-и-pvp"></a>

### Party and PvP

- A **team** is a party joined by invitation. Up to 4 members (number in a ScriptableObject). The leader invites and removes; when the leader leaves, the earliest remaining member leads. A player outside a party is a team of one.
- Invite UI: player list on Tab with Invite; the invited player sees Accept/Decline for 30 s.
- Leaving the game means leaving the party; after rejoining the player is invited again.
- PvP toggle in the Esc menu. Enabling works at once; disabling takes effect after N ticks without PvP damage (about 10 s, in a ScriptableObject). Damage needs both players to have PvP on and to be in different teams.

<a id="настройки"></a>

### Settings

Reference: Risk of Rain 2 settings (tabs on top, description panel on the right, Revert/Back at the bottom). Resolution, window/fullscreen, VSync/FPS limit, mouse and zoom sensitivity (closes the wheel debt), invert Y, UI scale, view distance, and **key rebinding** through Input System rebinding. Stored locally next to the profile. No volume: the game has no sound yet.

<a id="отладка-и-читы"></a>

### Debug and cheats

- Remove H/J: menus replace them.
- The general debug overlay (FPS, coordinates, chunk, ping) is available to every client, also in release, like F3 in Minecraft.
- **Allow cheats** is a session flag (host setup; dedicated server argument). **Operators** are a GUID list; the host is an operator by default; a dedicated server reads the list from a config file. RAM only until M12.
- With cheats allowed, operators get a cheat menu: mob spawn (replaces debug spawn keys), team/loadout changes (replaces `CombatDebugAuthority` for clients), live appearance change. The server rejects these requests from non-operators.
- Mob AI debug (Ctrl+F2 labels and paths) is shown only to operators.

<a id="шаги"></a>

## Steps

| # | Step | Acceptance |
|---|---|---|
| 1 | **Rework stage D:** R07 → R08 → R09, each by its plan entry | R07–R09 acceptance in [plan-code-rework.md](plan-code-rework.md); appearance read from components through one reader |
| 2 | **R03 + R29 stage 3:** scenes Bootstrap/Menu/Gameplay, session coordinator, `Authenticator`, profile GUID+nickname, clean exit, dedicated server arguments (seed, port, player limit); a temporary minimal menu replaces H/J | Final acceptance items above; leak check; measured stale-connection timeout |
| 3 | **UI foundation:** Panel Settings, USS theme, font, cursor/modal/input ownership, main menu, host and join, Esc menu, end-of-session messages | Two players join through menus only; user visual check |
| 4 | **Editor mechanism:** appearance format (race, palette indices), server validation, preview stage, one race | Invalid appearance rejected; host/client/remote see the same result; live change works |
| 5 | **Content of five races** through generators | User accepts each race on the stand |
| 6 | **HUD:** vitals, cooldowns, breath, statuses, nicknames above players | User visual check |
| 7 | **Party and PvP**, party panel | Invite/accept/remove/leader leave; PvP rule matrix tested; delayed disable |
| 8 | **Mob bars and boss bar** | Show/fade rules; boss radius |
| 9 | **Settings and key rebinding** | Values persist after restart; rebinding conflicts handled |
| 10 | **Cheats, operators, spawn menu**; debug limited as above | Non-operator requests rejected on server; release build has no debug spawn path |

**Step 2 details agreed on 2026-10-25:** work order is scenes and coordinator with clean exit → profile → `Authenticator` with schema fingerprint → temporary menu → dedicated server arguments. The temporary menu is unstyled UI Toolkit UXML, so step 3 adds the theme to the same screens instead of replacing them. `-host` and `-connect` stay as a test shortcut that calls the same session coordinator as the menu; acceptance uses the menu only. `WorldSettings` loses its seed: the seed comes only from host setup or `-seed`, random when missing. The debug seed is `12345` (the former asset value), passed as `-seed 12345`.

<a id="шаг-4-детали"></a>

**Step 4 details agreed on 2026-10-26:**

- **Format:** `AppearanceSet` holds race, gender, hairstyle, face, feature, and skin/hair/eye/clothing color, all as indexes into a `CharacterRace` asset (its heads, torsos, hands, feet, hairstyles, faces, features, and palettes). Gender selects the head and torso; hairstyle, face, and feature lists are shared by both genders of a race. RGBA tints and the attachment list leave the network data. Validation is index < list length. Reordering race lists changes saved looks; M12 saves need stable ids.
- **Editor rows:** Race, Gender, Hairstyle, Face, Feature, plus palettes Skin, Hair, Eyes, Clothing, a Random button, and Done. User choice on 2026-10-26: each palette row shows the current color and opens a palette submenu (grid for 32 colors, scrolling beyond); the stage tries on the focused color, a pick commits, Esc restores. A race names its own rows; an empty list hides its row.
- **Color:** the part generator writes a color group per vertex (none, skin, hair, eyes, clothing) into a UV channel; `CharacterVertexColor` takes four colors through a MaterialPropertyBlock and tints only grouped voxels. Eye whites, belt, and soles keep their drawn color. Closes the hair/eye color debt.
- **Server:** appearance per profile GUID through `IAppearanceStorage`, kept for the session (world) lifetime; M12 writes it into the world save. Unknown GUID → the server asks the client to open the editor; known GUID → spawn at once. An invalid appearance gets a rejection answer and a log line; the editor stays open with a message.
- **Client:** a `CharacterStage` prefab inside Gameplay, far from the world: small voxel podium, own camera, own light, idle pose through the shared frame assembler, mouse-drag orbit, wheel zoom. The panel is on the **left**, MVVM like step 3 screens. Done sends the appearance and stays pending until the answer. A disconnect during the editor returns to the menu with the reason. The profile file keeps the last appearance and fills the editor with it on a new world.
- **Live change:** an Esc menu button Appearance opens the same stage and editor (one preview path, user choice on 2026-10-26); the world keeps running behind it. The button and the server receiver exist only in `UNITY_EDITOR || DEVELOPMENT_BUILD`; step 10 moves it into the cheat menu behind the operator check.
- **One race:** human. The female head and torso are temporary copies of the male parts; real models come in step 5.

<a id="шаг-5-детали"></a>

**Step 5 details agreed on 2026-10-26:**

- **Order:** tail first, then a real human female → orc → wolf beastfolk → lizardfolk → frogfolk. The user accepts each race on the stand before the next.
- **Tail:** shared `TailMotion` and the common Tail layer. Wolf/werewolf keep one bone; the later accepted lizardfolk workflow uses three rigid parts and two optional child bones (see integration below). Ground clearance, joints, lag and return are checked on the stand; appearance stays outside simulation.
- **Features and faces per gender:** the feature and face lists live in `CharacterGender` for every race; hairstyles stay shared. Races with one set repeat it in both genders. A gender change in the editor keeps an index the new list has and resets an out-of-range one to the first entry; the server checks the index against the chosen gender's list. Faces are eye sets: user choice on 2026-10-26, one face row per gender, so gender details that sit on the eyes (female lashes) belong to the eye part and fit every eye shape. Keep the same face count in every gender.
- **Rows** (about 3–4 options each; each race has its own male and female head and torso):

| Race | Hairstyle (hair palette) | Face | Feature | Skin |
|---|---|---|---|---|
| Human | short (neat), long, ponytail, bald, top bun, bob, messy | Eyes: 3 per gender | male: beard none, stubble, full; female: blush none, on | natural tones |
| Orc | mohawk, topknot, bald | 3 | tusks small, large, broken | greens, grays |
| Wolf beastfolk | mane 3 + smooth | 3 fur patterns x Calm/Stern | tail 2 shapes | fur colors |
| Lizardfolk | row hidden | Eyes: 2 per gender | horns, frill, webbed crest; one fixed three-part tail | scale colors |
| Frogfolk | row hidden | 3 (eyes, mouth) | back pattern none, spots, stripes | greens, yellows, poison colors |

- **Lizardfolk art accepted, 2026-10-27 to 2026-10-28:** male broad head and original temple horns retained; female V-tapered head/crown and slim horns accepted. Two eye shapes per gender: B Neutral and C Open; A excluded. Three mutually exclusive Extra options: dark horns, 14-body-voxel triceratops frill, and A2 webbed crest with its separate horn pair one voxel inward. The frill/crest width is an accepted art exception; collision shapes stay shared. Accepted source records: `Logs/Codex/2026-10-27/lizard-female-head-accepted.txt`, `lizard-male-horns-accepted.txt`; `Logs/Codex/2026-10-28/lizard-fourteen-frill-accepted.txt`, `lizard-webbed-crest-accepted.txt`. Earlier/rejected studies are preserved.

- **Lizardfolk tail/body accepted, 2026-10-28:** one B tail, three rigid parts (67/39/8 voxels) with odd widths and a centered crest; the restored lower strip at the base/middle join is two voxels long and three wide. Accepted copies/pivots/hashes: `Logs/Codex/2026-10-28/lizard-tail-three-parts-accepted.txt`. Male/female torso silhouettes use the accepted shared starting clothes, a scale-colored throat and tail contact patch; hand color matches the scales. Exact torso records: `lizard-body-accepted.json`. The user's rigid-part workflow is recorded in [character art principles](character-art-principles.md#воксельное-ремесло).

- **Lizardfolk eye-rim correction, accepted by the user on 2026-10-28:** the outer lower eye ledge now keeps only the nearest half-voxel cell. Three cells per eye on the male head move to the inner lower edge beside the nose; the female ledge was shorter, so one cell per eye moves. Applied to Neutral/Open heads, mirrored on both sides. Eye/pupil cells and pivots are unchanged. A follow-up removed the Neutral variant's leftover lower ledge columns (16 male / 12 female half-voxel cells); Open and all other parts stay unchanged. Cleanup report: Logs/Codex/2026-10-28/lizard-neutral-cleanup.json. [auto] seven lizard generator checks pass, including connectivity and mirrored colors; the exact edit report is Logs/Codex/2026-10-28/lizard-eye-wall-changes.json. Previous source and before/after Unity views are kept in the same folder. [visual] revised eye ledges and the Neutral cleanup accepted by the user on 2026-10-28.

- **Lizardfolk palettes accepted, 2026-10-28:** 32 scale colors (Light/Base/Dark for Moss, Olive, Sand, Jade, Slate, Clay, Purple, Red, Yellow, Blue; White and Grey only for the neutral pair). White Light is excluded; White `(232, 234, 226)`, Grey `(153, 163, 166)`. Horns derive a darker scale hue; no independent horn selector. Six independent eye colors: Gold, Amber, Lime, Ice, Ruby, Violet. Exact values: `Logs/Codex/2026-10-28/lizard-scale-palettes-accepted.json`, `lizard-eye-palettes-accepted.json`. All accepted shapes are preserved by the production source data.

- **Lizardfolk integration, accepted by the user on 2026-10-28:** race id 4, 17 parts (80–96), two genders, two full-head eye variants per gender, three Extras, three permanent tail parts, 32 scale and six eye colors. No hairstyle or tail selection row. Standalone `Tools/Vox/character_lizard.py` and its authored RLE data have no dependency on study logs; `LizardContentBuilder` imports detail/pivots/color groups and registers the race in the shared catalog and configs bundle. `BodyAttachments` reuse existing part IDs without changing appearance/network fields. Appended SkinLight/SkinDark/SkinHorn groups derive skin ramps; the same ramp is used by shattered-body particles. Shared rig adds TailMiddle/TailTip, driven by the existing Tail layer with lagged child turns. The chain follows the composed torso axis in glide and extends rearward at 10° during seating, with a 0.125 m root slide along the back; the original single-tail 85° setting is unchanged. [auto] 19/19 Python character-generator tests; EditMode **2878/2878**, no failures/skips; 2304 valid lizard looks and invalid face/feature/color indexes checked; child tail joint positions remain fixed through seating. 23 humanoid/goblin reference scenarios gained only the two tail bones, with **zero** change to existing recorded transforms. Walking/turning: 180 frames, minimum tail vertex height 0.406616 m; the old seated prototype cleared the ground but folded into the torso and was replaced after user feedback. All eight new glide, seated, and transition regressions pass. [visual] tail alignment in glide and rearward seated placement accepted by the user on 2026-10-28. Reports and previews: `Logs/Codex/2026-10-28/lizard-final-editmode.json`, `lizard-reference-extension-checks.json`, `goblin-reference-extension-checks.json`, `lizard-tail-motion-checks.json`, `lizard-production-sheet.png`, `lizard-tail-motion.gif`. [visual] the user accepted the integrated lizardfolk race on 2026-10-28, including the tail flight/seated correction. A fresh build/co-op appearance smoke check remains open; step 5 remains open for frogfolk.

- **Wolf head shape accepted, 2026-10-27:** the user accepted `SmallBevel` (right column of `Logs/Codex/2026-10-27/wolf-smaller-bevel-comparison.png`). Long muzzle between short A/B; narrow/lower skull; calm eyes default, stern optional; eyes/muzzle lowered together; continuous lip; broad ears tapered in depth; deeper jaw near the face at its original width, lowest added row removed; rear skull corners rounded; small forehead bevel; whole head 0.0625 m backward. Accepted VOX: `wolf-SmallBevel.vox`, pivot `(10, 0, 13)` in half voxels. Exact hash and source are in `wolf-head-accepted.txt` in the same log folder. [auto] 5828 connected voxels, mirrored shape/colors, five Unity views, Console clean. [visual] head shape accepted. Production preserves this geometry/pivot in `Tools/Vox/character_wolf.py`.

- **Wolf manes accepted, 2026-10-27:** smooth, compact crest 1B (`CloseCrestB`), side sweep 2B (`MarkupFringe`), and short tousled mane 3 (`Tousled`, accepted after `wolf-tousled-comparison.png`, right column). Exact hashes/pivots: `Logs/Codex/2026-10-27/wolf-crest-accepted.txt`, `wolf-side-sweep-accepted.txt`, and `wolf-tousled-accepted.txt`. 2B has 66 ordinary hair voxels; third has 36. [auto] connected geometry, five Unity views, Console clean. [visual] all hairstyles accepted. Production content is registered; see integration results below. The user chose six ready combinations in the existing Face row: three fur patterns times calm/stern eyes; calm first. No new appearance field or network change.

- **Wolf faces accepted, 2026-10-27:** all three patterns and their Calm/Stern combinations accepted by the user after `Logs/Codex/2026-10-27/wolf-natural-fur-options.png`. A original light muzzle; B broad dark crown/rear skull tapering down; C pale cheeks/muzzle rising toward inner eye corners with darker forehead. Six ready options in the existing Face row; Calm first/default. Exact accepted hashes/pivot: `wolf-faces-accepted.txt` in the same log folder. [auto] head geometry/pivot preserved, mirrored flush eyes, five Unity views, Console clean. [visual] face content accepted. Production preserves these six faces per gender.

- **Wolf tail shapes A/B accepted, 2026-10-27:** short A (`TailShortTopTip`, 45 voxels) and bushy B (`TailBushyTopTip`, 111 voxels), both with terminal rows 1/3/3/1 top-down. Original geometry retained; tip extended down, sideways on middle rows, and with one centered voxel on top. Exact hashes/pivots in `Logs/Codex/2026-10-27/wolf-tails-accepted.txt`; accepted preview `wolf-tail-top-tips.png`. Source `build_wolf_tail_tips.py`; shared Tail bone. [auto] connected/symmetric, ordinary voxels, five Unity views, above ground standing, Console clean. [visual] A/B shapes accepted. User limited the race to these two tails; long C excluded. Standing/running/turning clearance passed; seated clearance now has a regression check (see integration below). References: Texas Wolfdog Project Tail and Movement and NPS Denali photos in the same log folder.

- **Wolf female accepted, 2026-10-27:** shared accepted head, mirrored lashes in each of six face options, and accepted female human torso silhouette; manes/tails shared across genders. Accepted previews: `Logs/Codex/2026-10-27/wolf-gender-comparison.png` and `wolf-female-six-faces.png`; exact hashes/pivot in `wolf-female-accepted.txt`. Source `build_wolf_female.py`. [auto] common head/pivot retained, four added lash cells per face, connected/symmetric, flush eyes; five Unity views per sample, Console clean. [visual] female content accepted. Production uses this accepted gender difference.

- **Generator:** shared helpers (skull, hands, feet, color groups) plus one module per race in `Tools/Vox`.
- **Wolf palettes accepted, 2026-10-27:** 16 fur, 16 mane, 16 eye colors and all 48 fur-pattern/tint combinations accepted by the user. Exact RGBs: `Logs/Codex/2026-10-27/wolf-palette-study.json`; hash in `wolf-palettes-accepted.txt`. Combined reference `wolf-pattern-palette-all-48.png`. Grays: main fur 196, pale 255, dark cap 145, transition 177, pale edge 226. [auto] exact geometry/pivot, symmetric markings, 48 Unity renders; Console clean. [visual] palette combinations accepted. The user approved full-head Face replacement; implemented through the existing Face index without new network fields.

- **Wolf accepted, 2026-10-27:** the user accepted the whole race. race id 3, 19 production parts, both genders, four manes, six faces per gender, two tails, and 16 fur/mane/eye colors are registered. One standalone generator: `Tools/Vox/character_wolf.py`; temporary studies are not dependencies. Face Head options replace the body head; human/orc eye attachments keep their existing path. [auto] compilation passed; pre-tail full EditMode 2853/2853, six generator tests, catalog 0 errors, 96 valid appearances accepted and 672 invalid requests rejected (`wolf-editmode.json`, `wolf-production-checks.json` under `Logs/Codex/2026-10-27/`). The post-tail full run passed 2854/2857; the three failures were expected Tail rotations, updated without changing any other recorded values. Final tuning: SeatedLiftDegrees = 85; the user accepted the seated look and the bushy tail ground overlap of 0.01357 m. Short tail remains above ground. Regression checks allow 0.014 m overlap only for Bushy, plus the existing 0.001 m numerical tolerance; no extra tail translation. Reports: `wolf-tail-85-tests.json`, `wolf-tail-85-checks.json`; final checks pass: 4/4 tail transition cases and 23/23 pose references (`wolf-tail-85-accepted-tests.json`, `wolf-tail-85-accepted-reference-tests.json`). Standing/running/turning samples are unchanged. [visual] the whole race is accepted by the user, including the 85-degree tail and small bushy-tail ground overlap. No new build/co-op check was run; a fresh build and shared appearance checks remain part of step 5. Art principles: triangular muzzle/ears preserve the silhouette, manes keep compact masses, palettes preserve short value ramps.

- **Palettes:** 16–24 colors per group, picked by the agent and tuned by the user on the stand.
- **Checks:** [auto] compilation, EditMode, catalog validation (color groups on every part, indexes in range), server rejection of a feature outside the chosen gender's list. [visual] each race, and the tail at rest, running, and turning.
- **Human head style (user, 2026-10-26):** Animal Crossing faces moved to voxels at half grain (1/32 m). One head shape for both genders (jaw corners cut in two steps), one skin tone over the whole head (light alone shades it), a round skin-colored nose two half voxels out, a 4-wide mouth on the head. Gender changes the body, brows (on the head), and lashes (on the eyes: the outer lid corner drops one row). Eye sets have no mouth or brows. Blush is a female feature.
- **Progress:** shared tail done (commit `Share tail motion with humanoids`). Human: head, eyes Calm/Bright/Stern per gender, blush accepted on the stand. Torsos (user choice on 2026-10-26 from stand candidates): male sloped shoulders, three layers one voxel wider under a top layer of normal width; female hourglass (narrow shoulders, belt, and waist; full chest and hips) with a bust one voxel deep, rows 7, 7, 5 wide from the bottom up, over a shaded waist layer just as wide (its front corners filled), and hips one voxel fuller front and back from the hem up to the belt; the flared hem is gone. Torso pivot is custom, under the belt middle, so the bust and hips do not shift the body. Accepted on the stand by the user on 2026-10-26. [auto] 2026-10-26: EditMode 2835/2835. The user accepted the whole human race on 2026-10-26, including both genders, hairstyles, eyes, features, colors, stubble, and full beard. Orc follows below. Full EditMode after the art/camera changes passed with the orc check below; a fresh build is still pending.
- **Orc accepted, 2026-10-27:** the user accepted the whole race with the original sideways ears restored on Mohawk/Topknot/Bald. Final parts keep the human-like proportions and compact head A, projected lower jaw, Small/Large/Broken tusks seated behind the lower lip, centered mirrored eyes flush with the whites, both genders, and 16 skin/hair/eye colors. None is absent from the tusk lists; indexes are Small/Large/Broken at 0/1/2. Ears remain skin-colored parts of every hairstyle. One production path: `Tools/Vox/character_orc.py`; no alternate study generator remains. [auto] 2026-10-27: six generator tests pass, covering all 54 face-connected combinations, eye/tusk symmetry, centered pupils, lip contact without overlapping head/tusk cells, and the lower-jaw boundary. Catalog lookup accepts 108 valid sets and rejects 432 invalid sets with 0 catalog/color-group errors. Eye-plane checks pass for all 12 human/orc eye parts, the shared goblin head, and troll head. Latest full EditMode remains 2838/2838 on 2026-10-26 (`Logs/Codex/2026-10-26/orc-editmode.json`); no new build or live-game check. Final restored-ear race sheet: `Logs/Codex/2026-10-27/appearance-Orc.png`. Wolf beastfolk is also accepted; lizardfolk follows.
- **Hair and beards (user, 2026-10-26):** hair masses and the full beard at body voxels (1/16 m); half voxels only for stubble and small tips. Style reference: Animal Crossing hairstyles (user images); beards follow the [art principles](character-art-principles.md#волосы-и-бороды). Short becomes neat and smooth, since messy is its own style. All hair is rigid on `Head`; swing is a debt. Order: ponytail with a fringe → long → short → top bun → bob → messy → stubble → beard; 2–3 stand candidates each, the user picks. Ponytail accepted on the stand 2026-10-26 (user reference: high ponytail): low hairline just above the brows with rounded temple corners, domed top, center part, locks straight down to the jaw in front of the ears, tie high on the crown, tail hugging the head down to the shoulders; this cap is the base for the next styles. Long accepted 2026-10-26: the same cap and face locks, ears showing, side hair only behind the ears stepping longer toward the back (cascade), back in clumps with a fuller middle and a flat V bottom. Short accepted 2026-10-26 (user reference: Cube World elf): sides above the ears, short nape step, side part, one big fringe falling diagonally across the forehead to a point at the far temple, locks to the cheeks; it replaces the planned neat short. Top bun accepted 2026-10-26 (part `HairBun`, id 34, appended to the human hairstyle list after Bald): curtain fringe parted in the middle and swept out to the temples into cheek locks, a round bun high on the back of the head over a dark tie.

- **Bob accepted, 2026-10-26:** candidate B (`HairBob`, id 35): uneven bangs in pairs, longer front corners, shorter back, tips turned under. [auto] The generator matches the candidate's voxels, shades, and pivot exactly; imported and rendered for both genders. Messy accepted, 2026-10-26: candidate C (`HairMessy`, id 36), with a low uneven crown and broken fringe; appended after Bob. [auto] Generator voxels, shades, and pivot match C exactly; imported and rendered for both genders. The user removed braid from the human hairstyle scope on 2026-10-26; no braid part was registered.

- **Stubble accepted in game, 2026-10-26:** B4b (`BeardStubble`, existing male Feature Stubble): half-voxel skin-contact layer, joined moustache, uneven front cheek edge, lower side growth rising toward the ear, no hanging side geometry. Reference: [Braun profile photo](https://sg.braun.com/en/male-grooming/facial-hair-styles/moustache-styles-for-men). [auto] Underside correction after the user screenshot, 2026-10-26: the generator omitted downward faces. All 178 accepted voxels and shades are retained; 124 skin-contact underside cells were added (302 total), with pivot updated to (11, 1, -1). Regression check before/after: 124 missing → 0 across 152 exposed underside cells; floating voxels 0. Installed mesh rebuilt and rendered from below in `Logs/Codex/2026-10-26/stubble-underside-fixed.png`. [visual] Underside correction checked in game and accepted by the user on 2026-10-26.

- **Full beard accepted with the human race, 2026-10-26:** variant 1, natural short full beard, installed as existing `BeardFull` (male Feature Full, index 2). The shape follows the jaw surface, with fuller rounded volume under the chin, a joined moustache, open mouth, and no horizontal shade bands. [auto] Production generator, 82 body voxels, color groups, pivot (6, 2, 0.5), VOX bytes, and installed catalog render match the selected preview exactly. [visual] Included in the user's whole-human acceptance on 2026-10-26. Human art choices are complete; M9 step 5 remains open for the other four races.

- **Editor zoom correction, 2026-10-26:** user approved a full-body to face transition on zoom. Implemented with `StageCameraFraming`; focus rises from 1 m to 1.65 m, side offset scales with distance. Closest distance 2 → 1.2 m; wheel step 0.5 → 0.25 m. [auto] Compilation clean, camera framing tests 3/3, character catalog tests 17/17. [visual] Editor zoom accepted by the user on 2026-10-26, explicitly clarified as editor acceptance only; stubble remains unreviewed. Runtime framing check: horizontal viewport position stays 0.63 from 6 m to 1.2 m, with full-body and face focus at viewport height 0.50.

- **Editor camera correction, 2026-10-28 — done, visual check pending:** CharacterEditor and PalettePicker use one CharacterStageInput binding on their stage areas for drag rotation and wheel zoom. Panel scrolling does not zoom the camera; opening/closing the palette keeps the current view. Full-body focus height changed from 1.0 to 1.6 m; face close-up stays at 1.65 m. [auto] both actual UXML trees delivered one zoom step over the stage and none over the panel; disposal removed callbacks. StageCameraFramingTests 3/3. Report: Logs/Codex/2026-10-28/editor-palette-camera-check.json. [visual] check zoom/turn with the palette open and the raised starting camera in game.

<a id="шаг-4-результаты"></a>

**Step 4 results, 2026-10-26 [auto]:** accepted by the user on 2026-10-26, including the palette submenu (color square + Select, grid for 32 colors, try-on with Esc restore). Compilation clean; full EditMode 2831/2831 (new: picker, race validation, color groups on every part, editor rows, profile appearance; the `Appearance` recorded-bytes row changed on purpose to nine bytes). Editor host (seed 12345): the editor opened on the stage before spawn; Done spawned the player with the chosen gender, hair, and clothing; a request with race 200 got a rejection answer and a server warning; a live change from the editor replaced the server `Appearance` (skin, hairstyle). Console: 0 errors. Windows Player and Dedicated Server rebuilt. Known limit: answers carry no request id, so two requests in flight at once can be matched to the wrong answer; the editor sends one at a time. Not checked by the agent: a separate client and a dedicated server, rejoin skipping the editor, disconnect during the editor.

**Step 3 details agreed on 2026-10-25:**

- **Layout:** main menu follows Minecraft: title, two wide buttons Play and Join, a row of Settings (unavailable until step 9) and Quit with a small profile button (nickname dialog), build version at the bottom left. Pause, buttons, and states follow Risk of Rain 2: a centered column (Resume / Invite friends (host only) / Quit to Menu / Quit to Desktop); dark plate with a light frame, focus and hover use a light fill with a white frame. Only the top screen is visible. Quit to Menu as a host with other players asks first. Join shows a saved server list (name, address, port; Add/Edit/Remove; Direct connect) stored next to the profile, without server status. While connecting, a Connecting screen with Cancel. A session end with a reason shows its own screen with Reconnect when the session was a join.
- **Fonts:** monogram-extended-ua (CC0, Latin + Russian + Ukrainian) for all text; Minogram 6x10 (CC0, Latin only) for titles, built into a TextCore `FontAsset` by an Editor importer from its PNG + XML.
- **Input:** one screen stack per scene owns visible screens and focus; `CursorLock` captures the cursor only with an empty stack and is the only reader of `Cursor.lockState`; gameplay input reads it. Esc closes the top screen or, with an empty stack in Gameplay, opens the Esc menu. Every screen has a default focus and works with arrows, Tab, Enter, and Esc; gamepad later uses the same path.
- **Background:** flat theme color; a Minecraft-like panorama later. Pause dims the world; blur later.

<a id="шаг-2-результаты"></a>

**Step 2 results, 2026-10-25 [auto]:** compilation clean; EditMode 2772/2772; generator checks pass (fingerprint changes on field type, field order, and index shift). Editor host: menu → host → leave → host with another seed in one Play session; 0 Console errors/warnings; no native leak report on Stop Play. Editor host + Windows Player client: join accepted (2 players); same profile again → `AlreadyConnected` on both sides; host leave → client menu reason `HostClosed`; host with a changed build version → client rejected with both versions in the log. **Stale connection:** a killed client stays online for 61 s (FishNet remote client timeout 60 s, all builds); a rejoin before that gets "Already connected". Dedicated server (`-seed 777 -port 7790 -maxplayers 2`): listens on 0.0.0.0; Editor client joined (seed 777), left, and rejoined the restarted server with a text seed (new seed, fresh world); Editor + Windows client joined, a third client got `ServerFull`. Join to a port with no server returns to the menu with `NoAnswer` after 10 s. Not checked: a disconnect after the transport connects but before the handshake answer.

<a id="шаг-3-mvvm"></a>

**Step 3 MVVM move, 2026-10-25 [auto]:** accepted by the user on 2026-10-25. Every screen is a View + ViewModel in `Client/UI/<Area>/<Screen>/` with its UXML template in `UI/<Area>/<Screen>/` ([rule](../rules/ui.md), [decision](../decisions/presentation.md#ui-stack-и-масштаб)); `PlayerProfileStore.Nickname` is reactive and `SavedServerStore.Changed` publishes list changes, so screens pass no callbacks. Compilation clean; full EditMode 2824/2824 (22 new ViewModel tests: server list, server edit, nickname, Invite friends). Editor: server add (bad address shows the error, the list rebuilds), Join/Edit/Remove need a selection, remove through confirm, nickname rename and rejection, Play → closed host → loading → Esc pause → Invite friends (open toggle, limit 8 → 10) → Quit to Menu; 0 Console errors/warnings. Windows Player client + Editor host: closed → `SessionNotOpen`; opened → joined; host Quit to Menu asked "1 player will be disconnected", the client ended with `HostClosed`. Fixes from the user's look: the main menu row and the Join and Play button rows align with the column and list edges (the theme reset lost to `.unity-button` side margins); Invite friends shows the adapter name as a second, muted label (a `
` inside one label broke its height); hovering a button focuses it and only focus is highlighted, so the mouse and the keyboard never highlight two buttons.

<a id="шаг-3-результаты"></a>

**Step 3 results, 2026-10-25 [auto]:** compilation clean; full EditMode 2802/2802 (new: address parser, screen stack, bitmap font cutter, closed session and live limit, process key). Editor: main menu, server list (add saved to `servers-editor.json`), Play → closed host world (own client accepted through `ProcessKey`), pause dims the world (closes the dim debt), Invite friends shows Radmin VPN and Wi-Fi addresses and changes the limit, Quit to Menu, join cancel → menu, dead port → "The server did not answer" with Reconnect; 0 Console errors. Windows Player client + Editor host: closed world → `SessionNotOpen` on both sides; opened → joined; host Quit to Menu asks "1 player will be disconnected", client gets `HostClosed`. Two hosts on one machine: the second listens on 7771. Command-line `-host` starts open (test shortcut for `-connect`). **Fixes after the first look (2026-10-25):** version `0.9.3a` in the menu without the git hash; text 48 px, headings 60 px, title 100 px; spacing between column buttons; button text lifted by two font pixels; a click selects a server, a double click joins, nothing is selected when the list opens; one thin scroll bar without track or arrows, no horizontal bar; an opaque loading screen covers the empty scene until the own character exists. Closing the last menu captures the cursor again, so keyboard input works without a click; the IMGUI health bar hides under open menus; dialog text no longer wraps early. **Accepted by the user [visual]:** font readability and pixel crispness at 1080p and other sizes, button states, keyboard navigation (arrows, Tab, Enter, Esc), pause dim, layout against the references.

For manual two-window tests, shorten long waits and widen short windows (for example the PvP disable delay, the invite timeout), report “normal → test”, and restore normal values before commit.
