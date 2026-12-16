# UI principles for VoxTerra

Read for every interface task, alongside the [UI rule](../rules/ui.md). The three reference frameworks ask different questions: is the interface usable (Nielsen), does motion explain its behavior (UX in Motion), and does it respect the player's perception, attention, and motivation (Hodent). These are design guides; user decisions take priority.

VoxTerra targets Windows desktop. Examples below describe intended design, not implemented screens. The UI stack is UI Toolkit with fractional scale ([decision](../decisions/presentation.md#ui-stack-и-масштаб)).

## PixelArt and actual pixels

VoxTerra UI uses PixelArt. **One drawn pixel is one actual pixel of the image.** Work at the intended image resolution; do not fake the style by making every pixel a 3x3 block or another enlarged square. Do not default to a tiny source image enlarged several times, or pixelate an otherwise full-size image as a substitute for pixel drawing.

- Use deliberate silhouettes, crisp contours, controlled colors, and readable pixel typography. PixelArt does not require coarse pixels.
- A 1 px image detail occupies one image pixel. Larger flat shapes and thicker borders are valid when the design needs them; a 3 px border is not a reason to turn the whole image into a 3x3 grid.
- Treat image resolution and final UI display size separately. These rules govern drawing the source image; the display scales the whole UI to the screen with a fractional factor, as agreed for M9.
- Preserve exact pixel edges through image import, sampling, placement, and motion. Avoid blur from filtering or repeated resizing. Check the final display, not only a zoomed asset preview.
- Readability takes priority over decorative texture. Check text, currency symbols, borders, selection, and disabled states at their real intended size.
- Easing can control timing while visible pixel positions remain crisp. Prefer position, opacity, color, and state changes over arbitrary scaling that makes pixel sizes uneven. Do not delay input or server results for a decorative transition.

The accepted style and review boundary are recorded in [presentation decisions](../decisions/presentation.md#pixelart-ui).

## Nielsen: 10 usability heuristics

These are general usability heuristics, not a required screen layout.

| Heuristic | Meaning | In VoxTerra |
|---|---|---|
| Visibility of system status | Show what is happening | A press responds immediately; joining, world loading, cooldowns, and connection failure have visible states. Unknown data is not shown as a real zero. |
| Match with the real world | Use familiar words, icons, and order | Use clear RPG terms for health, stamina, equipment, and abilities. Show the actual currency with a price. |
| User control and freedom | Make a wrong step easy to leave | Windows have an obvious close/back action. Leaving a session shows its consequences and does not trap the player in a transition. |
| Consistency and standards | The same thing looks and works the same | Shared button/state patterns, stable typography, and consistent input prompts across menus and HUD. |
| Error prevention | Prevent avoidable mistakes | Validate an address before joining; explain unavailable actions; confirm destructive or costly actions when needed. |
| Recognition rather than recall | Show options instead of requiring memory | Show the selected character, equipped items, ability bindings, costs, and current state where the decision is made. |
| Flexibility and efficiency | Support practiced use | Keyboard shortcuts accompany visible controls. Prompts follow the actual bindings; do not assume an input device or implement unsupported devices implicitly. |
| Aesthetic and minimalist design | Extra elements compete for attention | Keep the action HUD focused on the current fight; move detailed management to the relevant windows. |
| Recognize, diagnose, recover from errors | Explain the problem and next step | Distinguish an unreachable server, incompatible build, and lost connection; offer an appropriate retry or return action. |
| Help and documentation | Keep help short and contextual | Explain a control or unfamiliar mechanic near its first relevant use, without covering combat with a manual. |

## UX in Motion: 12 principles of interface motion

Motion should explain relationships, continuity, hierarchy, or state. It is optional when it adds no information. The examples are options to evaluate against the user's reference, not a mandate to add every effect.

| Principle | Meaning | In VoxTerra |
|---|---|---|
| Easing | Control acceleration and braking | Opening/closing can ease while rendering crisp pixel positions. Progress tied directly to a real value does not need decorative easing. |
| Offset and delay | Sequence elements to show hierarchy | Reveal related menu items in a short sequence only if it helps reading; never make the player wait to act. |
| Parenting | Related elements move together | A panel's title, content, and controls follow the panel without separate drifting. Preserve pixel sizes when choosing the transition. |
| Transformation | Show one state becoming another | A connect button changes to its pending/result state in place rather than creating an unrelated popup. |
| Value change | Make a changed value perceptible | Health, stamina, and costs update truthfully; any visual tail must not obscure the current authoritative value. |
| Masking | Reveal or hide within a boundary | Clip a bar or panel reveal cleanly, without leaking pixels across its frame. |
| Overlay | Show a layer above another | A pause/settings panel has a clear relationship to the menu beneath it; input belongs to the intended layer. |
| Cloning | Show an object's source or destination | A later pickup indicator can connect a received item to its inventory destination, without implying an unconfirmed server result. |
| Obscuration | Reduce attention behind a focused layer | A modal can dim the background while retaining enough context to know where the player is. |
| Parallax | Different layer speeds communicate depth | Use only if it improves hierarchy and stays consistent with the PixelArt reference; static decoration is acceptable. |
| Dimensionality | Give transitions a clear direction or origin | An opened subsection has a readable relationship to the control or screen it came from. |
| Dolly and zoom | Move between levels of detail | A detail transition can preserve context. Do not enlarge individual pixels by default to achieve the effect. |

For UI motion, also check the applicable ideas in the [animation principles](animation-principles.md): staging, anticipation, timing, continuity, and secondary motion. Character rig restrictions are not instructions to build a UI animation system.

## Hodent: game UX

Usability asks whether the player can perceive, understand, and operate the game. Engage-ability asks whether the experience supports motivation, emotion, and flow. Clear interfaces support the game without demanding attention needed for combat.

The source notes verified the first three usability headings against the book's contents. The remaining headings below are practical summaries, not a verified verbatim taxonomy from chapter 11.

| Usability question | Meaning | In VoxTerra |
|---|---|---|
| Signs and feedback | Explain state, invite action, and acknowledge input | Hover, focus, press, pending, success, and failure are distinguishable. Sound and motion support feedback where useful; neither is the only signal. |
| Clarity | Make information easy to perceive | Readable pixel text, sufficient contrast, clear icons, and no essential text lost against the voxel world. |
| Form follows function | Appearance suggests use | Buttons look interactive; progress bars show progress; decoration does not imitate a control. |
| Consistency | Reuse learned meanings | One meaning for each state color, symbol, and control pattern across screens. |
| Minimum workload | Respect memory and attention | Short labels, grouped choices, clear comparison values, and little reading during active combat. |
| Error prevention and recovery | Make mistakes difficult and recovery clear | Preserve useful input after a failed join, explain rejected actions, and keep a route back. |
| Flexibility | Accommodate different player needs | Plan readable UI sizing, sound controls, and configurable bindings with the relevant settings work. Do not sacrifice pixel clarity by accident. |

Engage-ability can be reviewed through three questions:

- **Motivation:** are the goal, progress, available choices, and consequences clear?
- **Emotion:** does feedback communicate success, danger, discovery, or loss without misleading the player?
- **Flow:** does the interface teach and support the current task without interruptions or needless work?

## Review checklist

- The user supplied a screenshot or a named in-game example before layout design; the chosen design follows that reference.
- PixelArt uses real image pixels, with no unnecessary 3x3 or similar enlarged-pixel grid. Check native image size and actual display size separately.
- Typography, state colors, icon meanings, and control patterns are consistent across the project. Use one font family per window with a small, deliberate set of weights; a new font requires agreement.
- Essential text and focus/disabled states read over both light and dark game backgrounds. Status is not conveyed by color or sound alone.
- Input receives immediate feedback; pending data and connection states are explicit. Displayed progress and values remain truthful.
- Close/back is clear, focus belongs to the intended panel, and hidden overlays do not intercept gameplay input.
- Buttons have inner margin from visible window edges; purchase controls show the real currency and price.
- Motion has a purpose, preserves crisp pixels, handles interruption, and does not delay the action's result.
- Relevant co-op/server confirmation and session transitions are considered. UI never becomes an alternate owner of simulation state.
- In the handoff, name the principles that affected the design and list readability, pixel clarity, and feel as user visual checks.

## Reference sources

These source links are carried from the shared template notes; this transfer did not recheck the literature or introduce a new UI library.

- [10 Usability Heuristics — Nielsen Norman Group](https://www.nngroup.com/articles/ten-usability-heuristics/).
- [Creating Usability with Motion: The UX in Motion Manifesto — UX Magazine](https://uxmag.com/articles/creating-usability-with-motion-the-ux-in-motion-manifesto), Issara Willenskomer; [Adobe's overview](https://blog.adobe.com/en/publish/2016/11/08/redesigning-the-12-principles-of-animation-for-motion-design).
- [The Gamer's Brain — Celia Hodent](https://thegamersbrain.com/); [Hodent's GDC talk on engagement](https://celiahodent.com/gamers-brain-part-3-ux-engagement-immersion-retention-gdc17-talk/).
