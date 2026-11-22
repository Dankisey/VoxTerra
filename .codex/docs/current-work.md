<a id="текущая-работа"></a>

# Current work

Details and agreed answers for the current milestone, M9 session and menus. Order and status: [plan.md](plan.md). Rework items keep their details in [plan-code-rework.md](plan-code-rework.md). Implemented session, handshake, and profile contracts: [net-layer.md](../rules/net-layer.md), [di-zenject.md](../rules/di-zenject.md), [ui.md](../rules/ui.md); reasons: [architecture](../decisions/architecture.md#сессия-и-подключение), [presentation](../decisions/presentation.md#ui-stack-и-масштаб).

<a id="цель-и-итоговая-приёмка"></a>

## Goal and final acceptance

Two people start, join, play, leave, and rejoin through menus only: no console, no Editor scene edits, no H/J keys.

Final acceptance runs on a host plus a separate client and on a dedicated server with two clients. The dedicated server here checks session cleanliness only; a production dedicated server is outside the plan.

- Return to menu and rejoin the same server: the editor is skipped and the saved appearance is used.
- Join a server with a different seed after leaving one: no prior world, mirrors, caches, or entities remain.
- Host start → stop → start in one process: no leftover native allocations or prior-session state.
- A client with a different build, replication schema, or combat content hash is rejected before spawn with a message naming the mismatch.
- Disconnect during the handshake and during the editor: both sides return to a clean state.
- Not yet checked by the agent: a disconnect after the transport connects but before the handshake answer; a fresh build with appearance checked between two players.

<a id="hud"></a>

## HUD

- References: Risk of Rain 2 skill panel layout; pixel-art density of the user's MagicGame HUD (`Dankisey/MagicGame`, `Assets/Sprites/HUD/`: animated wizard portrait, element icons).
- Health, stamina, ability cooldowns and charges, breath, active status icons.
- Nicknames above players (with a PvP mark), on world-space UI Toolkit panels.
- Party panel: nickname and health of each member.
- Menus draw above the HUD: the gameplay menu document has the highest sort order. Until the HUD moves to UI Toolkit, the IMGUI health bar hides while a menu is open, because IMGUI always draws above UI Toolkit.
- Mob health bar: shown while the mob is damaged or attacking any player; fades a few seconds after the last damage.
- Boss bar at the top of the screen with name and phase marks: shown while a boss is within a radius, even before aggression. A species data flag marks bosses.
- Acceptance: user visual check; mob bars and boss bar follow the show/fade rules and the boss radius.

<a id="группа-и-pvp"></a>

## Party and PvP

- A **team** is a party joined by invitation. The member limit lives in a ScriptableObject ([concept](concept.md#pvp-и-смерть)). The leader invites and removes; when the leader leaves, the earliest remaining member leads. A player outside a party is a team of one.
- Invite UI: player list on Tab with Invite; the invited player sees Accept/Decline for a limited time (a ScriptableObject value).
- Leaving the game means leaving the party; after rejoining the player is invited again.
- PvP toggle in the Esc menu. Enabling works at once; disabling takes effect after a delay without PvP damage (a ScriptableObject value). Damage needs both players to have PvP on and to be in different teams.
- Acceptance: invite, accept, remove, and leader leave; PvP rule matrix tested; delayed disable. For two-window tests widen the invite time and shorten the disable delay, report “normal → test”.

<a id="настройки"></a>

## Settings

- Reference: Risk of Rain 2 settings (tabs on top, description panel on the right, Revert/Back at the bottom).
- Resolution, window/fullscreen, VSync/FPS limit, mouse and zoom sensitivity, invert Y, UI scale, view distance, and **key rebinding** through Input System rebinding. No volume: the game has no sound yet.
- Zoom: `MouseLook` divides the wheel by `WHEEL_UNITS_PER_NOTCH`, so a normal wheel jumps across the zoom range while a fine wheel zooms smoothly. Add user sensitivity and at most one notch per frame (decision 2026-09-03); show the raw `mouse.scroll.ReadValue().y` for measurement.
- Stored locally next to the profile. The saved window mode replaces the launch default in `DisplayModeStarter` ([project-setup](../rules/project-setup.md)). The main menu Settings button becomes available.
- Acceptance: values persist after restart; rebinding conflicts handled.

<a id="отладка-и-читы"></a>

## Debug and cheats

- Remove H/J: menus replace them.
- The general debug overlay (FPS, coordinates, chunk, ping) is available to every client, also in release, like F3 in Minecraft.
- **Allow cheats** is a session flag (host setup; dedicated server argument). **Operators** are a GUID list; the host is an operator by default; a dedicated server reads the list from a config file. RAM only until M12.
- With cheats allowed, operators get a cheat menu: mob spawn (replaces debug spawn keys), team/loadout changes (replaces `CombatDebugAuthority` for clients), live appearance change (moves here from the Esc menu Appearance button). The server rejects these requests from non-operators.
- Mob AI debug (Ctrl+F2 labels and paths) is shown only to operators.
- Today `CombatDebugAuthority` accepts team and loadout requests from any client on every server, including dedicated servers, and the Esc menu Appearance button with its server path works in any `UNITY_EDITOR || DEVELOPMENT_BUILD` client. This step closes both.
- Acceptance: non-operator requests rejected on the server; a release build has no debug spawn path.
