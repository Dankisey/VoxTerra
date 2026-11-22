---
paths: ["**/*.cs"]
---

<a id="стиль-c"></a>

# C# style

New and changed code follows the user's agreed style. Cube-out is the main reference. Accepted examples and migration boundaries are in the [style log](../docs/code-style-rewrite.md).

`Shared/Generated/` is Jenny output; never edit it by hand.

<a id="читаемость"></a>

## Readability

- Use small classes with one responsibility clear from the name: `MouseLook`, `PressedInputBuffer`. Split classes with several roles.
- Give intermediate calculations and complex conditions named local variables, even for one use. Move an `&&` chain out of an `if` into a `bool`.
- One question, one function: before checking “alive”, “invulnerable”, or “allies”, look for an existing function. Similar code answering different questions need not be merged.
- One method performs one logical action. Do not join separate actions with `And` in a method name; separate responsibilities instead. Returning a result of the same action does not create a second responsibility.
- Put repeated support for an open family of types (validation, hash, execution, metadata) in handlers grouped by role. Passive data classes must not gain behavior. Game mechanics run through components/typed requests and ECS systems.
- Before adding a type list, use an existing capability contract such as `TryGetStrikeVolume`. Local `is`/`as` checks and enum switches are allowed for narrow reads, closed state, and math. Do not build a universal type registry. Agree on new handler roles and remaining migrations separately ([decision](../decisions/architecture.md#сборки-и-ecs)).
- A method longer than one screen or nesting deeper than three levels is a reason to check for mixed responsibilities.
- Default to no code comments, including XML summaries that repeat names or behavior. Wanting a comment is a reason to consider a clearer name or a simpler, smaller method first. Keep only a brief, essential reason that code cannot express. Refactoring still requires the agreed task scope.
- Keep broader contracts and explanations concise in the relevant agent documentation. Update that section when its code contract changes. Do not copy comments into docs when names or existing text already explain the fact.
- The [code-docs reminder](../hooks/code-docs-reminder.py) points to this rule and matching documentation before recognized source edits. Keep rule paths current so it can find the right sections.
- No dates, milestone numbers, plan links, or history (“previously”, “we tried”, “the user decided”) in code. They become stale and belong in agent docs. Comments explain why the code works this way now.
- Do not copy numbers from code or settings into comments: values change and comments become wrong. Reference the constant or field (`<see cref="..."/>`) or explain without a value.
- A basic creation call takes only data needed to build the object. Extra settings use named `With<PropertyName>` methods, not overload chains. Group parameters always needed together into a context. Update tests with the API.

```csharp
abilityCreator.Create(KICK_ABILITY_ID, targeting, effects)
    .WithCooldownTicks(KICK_COOLDOWN_TICKS)
    .WithMaxCharges(KICK_CHARGES);
```

- One input `Validate...` system checks request shape. Read target state again at the point of use: the target may die between systems in the same tick.
- Use a rejection-reason enum if debug tools show the reason. Otherwise use an early return with a named condition.
- Give numbers names through `const` or fields. Literal `0` is allowed when its meaning is clear, such as an empty collection.
- Strings the code depends on (serialized field paths, shader and property names, asset paths, bone and object names, reflection member names) use a named constant. For own fields, declare it in the owning class through `nameof`, so a rename updates it. Human-facing text (`Tooltip`, `Header`, `MenuItem`, log and error messages) stays inline; extract only text repeated in several places. Tests reach content through `Tests/Infrastructure/TestContentFinder` (`GameplayAssets` references, species and actions by id) or `AssetDatabase.FindAssets("t:Type")`; only an asset no reference reaches gets a constant in `TestAssetPaths`.
- Game code (Shared, Client, Server, EntryPoint) does not use reflection: no member lookup by name (`GetMethod`, `GetField`, `GetProperty`), `Invoke`, `Activator`, attribute or assembly scanning. Call members directly and register types explicitly. A type may serve as a label: `typeof`/`GetType()` as a registry key, in comparisons, or in an order list; these do not allocate and are allowed every tick. `Type.Name`, `Enum.GetValues`, and `Enum.IsDefined` allocate: use them only in setup, validation, and diagnostics. Editor tools and tests may use reflection only to reach Unity or third-party internals; for project code make the member `internal` and call it.
- Code that runs every tick or frame does not `foreach` over a collection typed as an interface (`IReadOnlyList<T>`, `IEnumerable<T>`): the enumerator is boxed and allocates on every loop. Use an index loop or the concrete collection type.
- Do not use `?.`, `??`, or `??=` on `UnityEngine.Object` types (assets, components, materials): they skip Unity's overloaded `==` and treat a destroyed object as alive. Compare with `!= null` through a named `bool`.
- Mark struct methods and properties that do not change fields `readonly`. When a struct is read through a readonly reference (`in` parameter, `readonly` field, `ref readonly` return), calling a member without `readonly` makes the compiler copy the struct first and call the copy.
- Number-to-text formatting passes `CultureInfo.InvariantCulture` and a named format constant: with the system culture the decimal separator depends on the player's locale.
- Extract repeated blocks into methods. Give calculations before `Debug.Log` and string interpolation a local variable.
- Variable, parameter, field, method, and type names use simple, common English words: `Animation`, not `cue`. Widely used algorithm, animation, and game-design terms are allowed (`Path`, `Cooldown`, `Hitbox`). Replace rare or narrow terms with common words. Inspector text and XML comments use simple English.

<a id="структура-и-имена"></a>

## Structure and names

- Namespaces follow paths from `Assets/`: `_Project.Code.Shared.Gameplay.Features.Movement.Systems`.
- Class members: fields → constructor → properties → methods. Within each block: `public` → `protected` → `private`; events first among fields, `readonly` fields before mutable fields.
- Write access modifiers explicitly, except on interface members.
- When a project type has the same name as a type from an imported Unity namespace (`PlayerSettings` and `UnityEditor.PlayerSettings` in Editor and Tests), import it with a `using` alias instead of a namespace `using`.

| Item | Name |
|---|---|
| Local variables, parameters | `camelCase` |
| Private fields, including `readonly` and `static readonly` | `_camelCase` |
| Public/protected fields, properties, methods, types, namespaces | `PascalCase` |
| `const` at any access level | `UPPER_SNAKE_CASE` |
| Bool methods and properties | `IsX` / `CanX` / `HasX` |
| Method that may not succeed | `bool TryX(...)` |
| Event / handler | Past-tense event: `Killed`; handler: `OnKilled`, with `On` optional |
| Collection | Plural |

- Classes, fields, and properties are nouns; methods are verbs. An active class names the actor: `SpawnPointFinder`, not `Finding`.
- Use precise names without abbreviations, repetition, or vague `Manager` / `Helper` / `Controller`.
- Use `Index` / `Indexes` in new or renamed identifiers. Do not rename unrelated existing identifiers as part of a local change.
- Member names must not repeat context already clear from the owning type or object: use `character.Health`, not `character.CharacterHealth`. Keep qualifiers only when they distinguish meanings.
- Do not add a universal event bus, service locator, base `Controller`, one factory for all combatants with dozens of flags, or a managed Strategy inside Burst. Do not generalize two matching lines (small type drawers, species geometry recipes) into a shared abstraction.
- `readonly` and `static readonly` are fields, not constants.
- Default to instance classes and methods, including stateless calculators, validators, and factories. Use `static` only for a concrete benefit or a required language/framework contract; absence of state, convenience, shared callers, or "it does not hurt" is not sufficient. Pass collaborators through constructors; do not add an interface or a global singleton merely to replace `static`.
- For each static exception, identify the affected member and why an instance would not meet the requirement or what measured cost it avoids. Examples to assess: required Unity/FishNet callbacks, serializers, and Burst function pointers. Burst/Jobs do not require every helper to be static: unmanaged structs can have instance methods. Multithreading alone is not a reason; static access provides no thread safety.
- Constants may stay `const`. Generated and third-party code follow their own contracts; change project-owned generators rather than generated output. Extensions, factory methods, static caches, and `static readonly` objects are not blanket exceptions. Keep game state in components and give infrastructure an explicit owner and lifetime ([entitas-systems.md](entitas-systems.md)). Record non-obvious static benefits in the relevant architecture decision, without comments that repeat the code.

<a id="имена-как-контракт"></a>

## Names as contracts

Readers follow names, so every name is a promise, from types to local variables.

- `TryX` always returns `bool`: `true` means done, `false` means not done. Return data through `out`.
- An action name (`Spawn`, `Apply`, `Start`, `Release`) promises that the action happens.
- If an action can be skipped in normal gameplay: use `bool TryX` if the caller needs the result; otherwise put the condition in the name: `MoveIfFree`, `EmitFaceIfVisible`. Idempotent release (`Release`, `Remove` on a missing item) and iteration over a possibly empty set do not break this contract.
- An exit reachable only on error: invalid content (unknown id, empty list, zero duration) uses `Debug.LogError` and skips, without crashing the server. A code invariant violation (index outside a buffer, fixed-buffer overflow) throws an exception.
- `IsX` / `CanX` / `HasX` only answer a question; they change nothing.
- A name describes current behavior. Rename it when behavior changes.
- Remove comments that repeat the name. If context (class, signature, nearby code) is not enough, expand the name.

<a id="форматирование"></a>

## Formatting

- Inspector fields: `[SerializeField] private`.
- Explicit types, no `var`. Test false with `if (x == false)`, not `!x`.
- At most one blank line in a row. Use a blank line between methods, logical blocks, and `case` branches.
- Separate `if` / `switch` / `for` / `while` blocks from nearby code with a blank line.
- For multiline calls, constructors, and signatures, put the closing parenthesis on its own line at the indent where the expression starts.

```csharp
return new InputCommand(
    tick,
    moveAxis,
    cameraPosition: _combatCamera.Position
);
```

<a id="асинхронность"></a>

## Async code

`async`/`await` are allowed. Unity Jobs/Burst with `JobHandle` is allowed for parallel computation.

- Async C# methods return `UniTask` / `UniTask<T>` / `UniTaskVoid`. `Task` / `Task<T>` are forbidden.
- Every such method, including private and interface methods, has an `Async` suffix.
- Use `UniTaskVoid` only for fire-and-forget when `await` is impossible.
- `async void` is forbidden. Exception: a C# event / UnityEvent that requires a `void` signature; wrap the entire body in `try/catch`.
- `CancellationToken cancellationToken` is the last parameter, after optional ones. Pass it to all nested `*Async` calls.

<a id="тесты"></a>

## Tests

- Test names state the rule: `SmokeInvulnerability_BlocksKatanaHit`.
- For a found bug, first write a test that proves the cause, then fix it.
- Refactoring preserves tested behavior. Update call forms with the code.
- Count allocations with `Tests/Infrastructure/AllocationCounter` (`Recorder("GC.Alloc")`) after warmup calls. `GC.GetAllocatedBytesForCurrentThread` always returns 0 in the Unity Editor ([pitfall](../pitfalls/unity-editor.md#счётчик-аллокаций-потока-всегда-ноль)).
- Create test objects in a `PreviewScene` through `Tests/Infrastructure/PreviewObjectCreator` and check open scenes with `OpenScenesSnapshot`; do not copy the target-scene reflection.
