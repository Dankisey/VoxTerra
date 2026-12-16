---
paths:
  - "Assets/_Project/**/*.uss"
  - "Assets/_Project/**/*.uxml"
---

<a id="стиль-uss"></a>

# USS style

USS follows common CSS conventions: Prettier formatting, BEM names as recommended by Unity's USS best practices, and properties grouped by role. Design rules are in [ui.md](ui.md); C# that touches UI follows [code-style.md](code-style.md).

<a id="формат"></a>

## Formatting

- Indent with 2 spaces. One declaration per line, with a space after the colon and a semicolon after every declaration, including the last.
- Put the opening brace on the selector line after one space and the closing brace on its own line. Separate rules with one blank line.
- In a selector list, put each selector on its own line.
- Write property names, values, and hex colors in lowercase. Use a leading zero (`0.5`). Strings use double quotes.
- Every length has an explicit unit, `px` or `%`, zero included: `0px`. USS reads a bare number as `px`, which hides the intent.
- Comments use `/* */` and follow the C# comment policy: none by default, only a short reason the code cannot express.

```css
.game-menu-button {
  flex-direction: row;
  align-items: center;
  height: 24px;
  padding: 0px 8px;
  border-width: 1px;
  border-color: var(--game-color-frame);
  background-color: var(--game-color-panel);
  color: var(--game-color-text);
  -unity-font-definition: var(--game-font-main);
}

.game-menu-button:hover,
.game-menu-button:focus {
  background-color: var(--game-color-panel-hover);
}
```

<a id="имена"></a>

## Names

- Classes use BEM with the `game-` prefix: `game-block`, `game-block__element`, `game-block--modifier`, `game-block__element--modifier`. Words inside each part are kebab-case: `game-main-menu__join-button`. The prefix keeps project classes apart from Unity's `unity-` classes.
- A block is one screen or one reusable control. An element belongs to its block and is not styled outside it.
- Use built-in pseudo-classes for states Unity provides: `:hover`, `:active`, `:focus`, `:checked`, `:disabled`. States without one, such as pending, use a modifier toggled from C#: `game-menu-button--pending`.
- Custom properties use the same prefix and name the role, not the value: `--game-color-text`, `--game-space-small`, not `--game-white` or `--game-8`.
- The UXML `name` attribute is for C# lookup only; style through classes, not `#name`. Class and element names used from C# are named constants, as for other strings the code depends on.

<a id="селекторы"></a>

## Selectors

- Style with one class plus an optional pseudo-class. Unity matches simple selectors faster, and flat selectors do not override each other by accident.
- Descendant and child selectors are only for parts of built-in controls the project cannot class directly, such as `.game-volume-slider .unity-base-slider__dragger`.
- Do not use the universal selector `*`. Type selectors (`Button`, `Label`) appear only in the theme, to reset built-in controls.
- Styling lives only in USS. UXML has no inline `style` attributes: each one costs memory per element and hides styling from the USS files.
- C# changes appearance by toggling classes, not by setting `style` properties. The exception is a value computed at runtime, such as a bar fill or the position of a label above a character.

<a id="порядок-свойств"></a>

## Property order

Group declarations in this order and keep each group together:

1. Position: `position`, `top`, `right`, `bottom`, `left`.
2. Flex layout: `display`, `flex-*`, `align-*`, `justify-content`.
3. Size and spacing: `width`, `height`, `min-*`, `max-*`, `margin`, `padding`.
4. Border: `border-*`.
5. Background: `background-*`, `-unity-background-*`, `-unity-slice-*`.
6. Text: `color`, `font-size`, `-unity-font*`, `-unity-text-*`, `white-space`, `letter-spacing`, `text-*`.
7. Other: `opacity`, `visibility`, `overflow`, `cursor`, `translate`, `rotate`, `scale`, `transition*`.

<a id="файлы-и-тема"></a>

## Files and theme

- One block per USS file, named after the block in PascalCase without the prefix: `MainMenu.uss` holds `.game-main-menu`.
- The shared theme holds `:root` custom properties (colors, fonts, spacing) and the built-in control resets. Built-in controls carry Unity classes that outrank a type selector (`.unity-button` has side margins), so a reset targets the Unity class. Screen files use only variables for colors, fonts, and repeated sizes; no literal colors outside the theme.
- `px` sizes are set at the reference resolution. Panel Settings scales the whole panel with the screen, so the UI stays readable at any resolution ([decision](../decisions/presentation.md#ui-stack-и-масштаб)). Use `%` for layout that must follow its parent, such as a bar fill or a column split.
