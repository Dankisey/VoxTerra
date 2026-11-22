---
paths:
  - "Assets/_Project/**/UI/**"
  - "Assets/_Project/Code/Client/Meta/**"
  - "Assets/_Project/Code/Client/Features/Input/**"
  - "Assets/_Project/**/*.uxml"
  - "Assets/_Project/**/*.uss"
  - ".claude/docs/ui-principles.md"
---

# Interface

Before UI work, read the [UI principles](../docs/ui-principles.md). For UI motion, also check the applicable [animation principles](../docs/animation-principles.md). Runtime boundaries: [Unity-ECS bridge](mono-entity-bridge.md), [network layer](net-layer.md), [code style](code-style.md), and [USS style](uss-style.md).

## Design and pixel clarity

- Ask the user for a screenshot or a named in-game reference before designing a screen. A request to transfer these notes does not approve a layout.
- UI uses PixelArt. One drawn pixel is one real pixel of the image; do not make every pixel a 3x3 or similarly enlarged block without a specific need. See the [pixel contract](../docs/ui-principles.md#pixelart-and-actual-pixels).
- Keep typography and control/state patterns consistent across the project and within each window. Follow the agreed reference; a new font is a design decision. All game text is English.
- Keep buttons away from visible window edges. Purchase buttons show the actual currency and price. Visible controls communicate hover/focus, press, unavailable, and pending states as applicable.
- Check assets at native image size and intended screen size. Import, sampling, positioning, and animation must preserve crisp pixel edges; avoid accidental blur or uneven pixel enlargement.
- A UI transition must handle interruption and preserve immediate feedback. Do not use decoration to delay input or hide the current result. Keep modal focus, close/back, cursor, and gameplay input ownership explicit.

## Project boundary

- Target Windows desktop. Do not import Roblox APIs, mobile-first layouts, Robux rules, or touch-only assumptions from the source notes.
- UI Toolkit, fractional scale, art pipeline, and font source are agreed ([decision](../decisions/presentation.md#ui-stack-и-масштаб)); remaining M9 UI scope is in [current-work.md](../docs/current-work.md). Screen layouts still need a reference and user acceptance; no new dependency is approved.
- Each scene has one `MenuScreenStack`: only the top `MenuScreen` is visible and has a default focus; Back (Esc) runs its back action; an empty Gameplay stack means play. `CursorLock` is the only reader of `Cursor.lockState` and captures only with an empty stack; gameplay input asks its `IsCaptured`. New windows join this stack, and every screen must work with arrows, Tab, Enter, and Esc, so gamepad support reuses the same navigation. Hovering an enabled button focuses it (`MenuScreen`), and buttons are styled only by `:focus`, so the mouse and the keyboard never highlight two buttons.
- Every screen is a View + ViewModel pair in `Client/UI/<Area>/<Screen>/`; its UXML (and own USS) lives in `UI/<Area>/<Screen>/`, and the scene document inserts each screen template as a `game-screen__slot` instance. The ViewModel does not use `UnityEngine.UIElements`: state as R3 `ReactiveProperty`, actions as methods, services through the constructor. Screens learn about changes from meta services that publish them (`PlayerProfileStore.Nickname`, `SavedServerStore.Changed`), not from callbacks passed between screens. The View finds elements, binds them through its own `ElementBinder` (text, fields, enabled, shown, pending), calls ViewModel methods, owns navigation, and disposes the binder with the scene. Values that change every tick may be read each frame by the View. ViewModel tests need no panel; stores are created in `Tests/UI/Screens/TemporaryProfileFolder`.
- The character editor (`CharacterEditor` screen) shows the `CharacterStage` behind a left panel: ◀ ▶ rows from `AppearanceChoices`, a square of the current color and a Select button per palette, Random, Done. Select opens the `PalettePicker` screen: a grid laid out for 32 colors (4 rows of 8, scrolling beyond); the stage tries on the focused color, a pick commits it, Esc/Back restores the previous one. Both screens share `UI/Common/SidePanel.uss` and CharacterStageInput for stage drag/zoom; the palette panel keeps its own scroll input. Opening the palette preserves camera framing. Done sends the request and stays pending until the server answers; the first-appearance editor cannot be closed, so its Back opens the Esc menu.
- Text uses the shared theme fonts: `Monogram.asset` for text, `Minogram.asset` for titles, both raster with point filtering, rebuilt by `VoxTerra > UI > Build Pixel Fonts`. Use font sizes that are multiples of the source size (16 px and 10 px) at the reference resolution: text 48 px, headings 60 px, title 100 px.
- UI reads input and displays state; the server owns gameplay decisions. Show pending/confirmed/rejected results clearly. R3 is limited to UI/meta/services; async work uses UniTask. Follow existing bridges rather than adding simulation to a view.
- Before handoff, check the [review checklist](../docs/ui-principles.md#review-checklist), state which principles affected the design, and leave pixel clarity, readability, and control feel for user visual acceptance.
