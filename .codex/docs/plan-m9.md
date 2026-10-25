<a id="план-m9"></a>

# M9 plan: session and menus

Agreed with the user on 2026-10-24. Status: **in progress:** step 1 (R07–R09) accepted by the user on 2026-10-24; step 2 (R03 + R29 stage 3) accepted by the user on 2026-10-25 ([results](#шаг-2-результаты)); step 3 screens done on 2026-10-25, not verified by the user ([results](#шаг-3-результаты)); the MVVM move is next ([task](#шаг-3-mvvm)). One milestone with a separate user acceptance after each step. Do not start a step before the previous one is accepted. Roadmap entry: [roadmap-to-mvp.md](roadmap-to-mvp.md#m9-сессия-и-меню). Decision reasons: [architecture](../decisions/architecture.md#сессия-и-подключение), [presentation](../decisions/presentation.md#ui-stack-и-масштаб). Rework items: [R03, R07–R09](plan-code-rework.md).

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
- The server keeps only **appearance** per GUID, in RAM, until the process stops. Full character state arrives with M12 saves.

<a id="ui"></a>

### UI

- Stack: **UI Toolkit** (UXML + USS) for menus, HUD, and windows; world-space panels for labels above characters. Shared USS theme for fonts and control states (hover/focus, pressed, unavailable, pending).
- Scale: fractional, like Scale With Screen Size. Point or bilinear texture filtering is chosen by eye on the first screen.
- Art: references are Cube World, Trove, and Terraria. The agent writes prompts for an image generator; the user runs them, iterates by comments, and draws final assets in Aseprite at true pixel resolution. Generated images are concepts only. Build screens first with flat USS placeholder styling; final assets replace it without layout changes.
- Font: an existing pixel font with Latin glyphs; draw missing Cyrillic glyphs if needed. Record source and license.

<a id="персонаж"></a>

### Character

- **Races:** human, orc, beastfolk, lizardfolk, frogfolk. A race changes appearance only: its own part sets and palettes on the shared rig. Capsule, `BodyHitbox`, eye height, and camera are the same for all. Tails and similar parts are attachments without their own animation.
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

**Step 3 details agreed on 2026-10-25:**

- **Layout:** main menu follows Minecraft: title, two wide buttons Play and Join, a row of Settings (unavailable until step 9) and Quit with a small profile button (nickname dialog), build version at the bottom left. Pause, buttons, and states follow Risk of Rain 2: a centered column (Resume / Invite friends (host only) / Quit to Menu / Quit to Desktop); dark plate with a light frame, focus and hover use a light fill with a white frame. Only the top screen is visible. Quit to Menu as a host with other players asks first. Join shows a saved server list (name, address, port; Add/Edit/Remove; Direct connect) stored next to the profile, without server status. While connecting, a Connecting screen with Cancel. A session end with a reason shows its own screen with Reconnect when the session was a join.
- **Fonts:** monogram-extended-ua (CC0, Latin + Russian + Ukrainian) for all text; Minogram 6x10 (CC0, Latin only) for titles, built into a TextCore `FontAsset` by an Editor importer from its PNG + XML.
- **Input:** one screen stack per scene owns visible screens and focus; `CursorLock` captures the cursor only with an empty stack and is the only reader of `Cursor.lockState`; gameplay input reads it. Esc closes the top screen or, with an empty stack in Gameplay, opens the Esc menu. Every screen has a default focus and works with arrows, Tab, Enter, and Esc; gamepad later uses the same path.
- **Background:** flat theme color; a Minecraft-like panorama later. Pause dims the world; blur later.

<a id="шаг-2-результаты"></a>

**Step 2 results, 2026-10-25 [auto]:** compilation clean; EditMode 2772/2772; generator checks pass (fingerprint changes on field type, field order, and index shift). Editor host: menu → host → leave → host with another seed in one Play session; 0 Console errors/warnings; no native leak report on Stop Play. Editor host + Windows Player client: join accepted (2 players); same profile again → `AlreadyConnected` on both sides; host leave → client menu reason `HostClosed`; host with a changed build version → client rejected with both versions in the log. **Stale connection:** a killed client stays online for 61 s (FishNet remote client timeout 60 s, all builds); a rejoin before that gets "Already connected". Dedicated server (`-seed 777 -port 7790 -maxplayers 2`): listens on 0.0.0.0; Editor client joined (seed 777), left, and rejoined the restarted server with a text seed (new seed, fresh world); Editor + Windows client joined, a third client got `ServerFull`. Join to a port with no server returns to the menu with `NoAnswer` after 10 s. Not checked: a disconnect after the transport connects but before the handshake answer.

<a id="шаг-3-mvvm"></a>

**Step 3, remaining work: MVVM on R3 (agreed 2026-10-25, [decision](../decisions/presentation.md#ui-stack-и-масштаб)).** Do it in a fresh chat, before the user accepts step 3. Move all current screens to View + ViewModel; behavior and layout stay the same.

- Screens: main menu, Play, server list, server edit, Direct connect, nickname, session end (Menu scene); pause, Invite friends, session loading (Gameplay). Shared parts stay as they are: `MenuScreenStack`, `MenuScreen`, `ConfirmDialog`, `PendingButtonMarker`, `GameplayMenusDocument`.
- Per screen two classes in its `Client/UI/<Screen>/` folder, for example `ServerListView` and `ServerListViewModel`. The ViewModel does not use `UnityEngine.UIElements`: state as R3 `ReactiveProperty<T>` (selected server, whether Join is available, error text), actions as methods (`Select(index)`, `Join()`), services through the constructor. The View finds elements, binds them to the ViewModel in code (text, classes, `SetEnabled`), calls ViewModel methods on clicks, and owns navigation. Subscriptions go into one disposable owned by the View and are released with the scene.
- R3 stays in UI and meta code only.
- Acceptance: compilation clean; full EditMode passes, with new ViewModel tests for the server list (select, double click joins, Join/Edit/Remove need a selection), nickname, server edit, and Invite friends (open toggle, limit bounds); the menu and pause flows from the step 3 results still work in the Editor and in a Windows Player with an Editor host; the UI rule and HTML page `architecture.html#menus` describe the pattern.

<a id="шаг-3-результаты"></a>

**Step 3 results, 2026-10-25 [auto]:** compilation clean; full EditMode 2802/2802 (new: address parser, screen stack, bitmap font cutter, closed session and live limit, process key). Editor: main menu, server list (add saved to `servers-editor.json`), Play → closed host world (own client accepted through `ProcessKey`), pause dims the world (closes the dim debt), Invite friends shows Radmin VPN and Wi-Fi addresses and changes the limit, Quit to Menu, join cancel → menu, dead port → "The server did not answer" with Reconnect; 0 Console errors. Windows Player client + Editor host: closed world → `SessionNotOpen` on both sides; opened → joined; host Quit to Menu asks "1 player will be disconnected", client gets `HostClosed`. Two hosts on one machine: the second listens on 7771. Command-line `-host` starts open (test shortcut for `-connect`). **Fixes after the first look (2026-10-25):** version `0.9.3a` in the menu without the git hash; text 48 px, headings 60 px, title 100 px; spacing between column buttons; button text lifted by two font pixels; a click selects a server, a double click joins, nothing is selected when the list opens; one thin scroll bar without track or arrows, no horizontal bar; an opaque loading screen covers the empty scene until the own character exists. Closing the last menu captures the cursor again, so keyboard input works without a click; the IMGUI health bar hides under open menus; dialog text no longer wraps early. **Needs your check [visual]:** font readability and pixel crispness at 1080p and other sizes, button states, keyboard navigation (arrows, Tab, Enter, Esc), pause dim, layout against the references.

For manual two-window tests, shorten long waits and widen short windows (for example the PvP disable delay, the invite timeout), report “normal → test”, and restore normal values before commit.
