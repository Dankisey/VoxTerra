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
- UI Toolkit, fractional scale, art pipeline, and font source are agreed ([decision](../decisions/presentation.md#ui-stack-и-масштаб)); scope is in the [M9 plan](../docs/plan-m9.md#ui). Screen layouts still need a reference and user acceptance; no new dependency is approved.
- UI reads input and displays state; the server owns gameplay decisions. Show pending/confirmed/rejected results clearly. R3 is limited to UI/meta/services; async work uses UniTask. Follow existing bridges rather than adding simulation to a view.
- Before handoff, check the [review checklist](../docs/ui-principles.md#review-checklist), state which principles affected the design, and leave pixel clarity, readability, and control feel for user visual acceptance.
