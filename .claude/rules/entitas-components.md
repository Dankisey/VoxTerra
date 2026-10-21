---
paths: ["**/*Components.cs", "**/*Component.cs", "**/ReplicatedAttribute.cs", "**/TypeDrawers/**", "**/Generated/**", "Jenny/**", "Jenny.properties", "Jenny-Gen.bat"]
---

<a id="компоненты-и-jenny"></a>

# Components and Jenny

Pitfalls: `.claude/pitfalls/entitas-codegen.md`, `.claude/pitfalls/third-party.md`. Decisions: `.claude/decisions/architecture.md`.

<a id="данные"></a>

## Data

- Declare components only in `_Project.Shared`: Jenny scans this assembly.
- Shared components go in `EntitasCore/Common/CommonComponents.cs`, only for data used by many features (`NetworkId`, `Position`, `Rotation`, `Player`). Feature data goes in `Gameplay/Features/<Name>/<Name>FeatureComponents.cs`, so a mechanic can be read in one or two files.
- Order within a feature file: state → flags → requests → events. Move old declarations when editing them; do not reorganize all files at once.
- Component class names must be unique across the project: `IgnoreNamespaces = true` removes namespaces from the generated API.
- Data only: no methods, constructors, properties with logic, Unity object references, dictionaries, or collections of references. All state must support capture and restore.
- Use `Unity.Mathematics` for vectors and rotations: `float3`, `float2`, `quaternion`.
- Store game time as integer ticks (`ReadyAtTick`, `DurationTicks`). Use `SimulationTime.SecondsToTicks` at authoring time.
- Name a single value `Value`; name multiple fields by `code-style.md`.
- Store game state in components, not static fields or service singletons. The only exception is the native voxel cache `ChunkStore`; do not put `NativeArray` in a component (`voxel-world.md`).

<a id="атрибуты"></a>

## Attributes

| Attribute / form | Contract |
|---|---|
| `[Game]` | The `Game` context |
| `[Game, Unique]` | One instance per context; context API. Timeline and counters, not per-entity state |
| `[PrimaryEntityIndex]` on a field | Lookup by value; duplicate values throw an exception |
| No fields | A flag, such as `entity.isGrounded` |
| `[Event(EventTarget.Self)]` | Notify the view of a change; see `mono-entity-bridge.md` |
| `[Replicated]` | Data for observers; see `net-layer.md` |

`[Replicated]` supports numbers, bools, enums, and structs made of them. A source generator writes the codec; an invalid field causes a compile error with its path. See `net-layer.md` for all supported types and `partial` for private fields.

A new `Unity.Mathematics` type in a component needs a drawer in `Code/Editor/TypeDrawers/`, based on existing drawers. Without it, swizzle properties cause recursion in the Entitas inspector.

<a id="генерация"></a>

## Generation

- Generator: `Jenny/` at the root. Config: `Jenny.properties`. Commands from the root: `./Jenny-Gen.bat gen`, `doctor`, `dump`.
- Output: `Assets/_Project/Code/Shared/Generated/`. Never edit it by hand; the directory is cleared before generation.
- Reflection providers read `Library/ScriptAssemblies/_Project.Shared`, not source files.
- Order: compile changed components → verify that `Library/ScriptAssemblies/_Project.Shared.dll` is fresh and contains the new components → `gen` → compile again in Unity. `recompile_status: completed` alone does not prove the DLL was updated; see `pitfalls/unity-editor.md` for the check.
- Add a new context to `Entitas.CodeGeneration.Plugins.Contexts`; only `Game` is used now.
- Do not enable the Roslyn provider (.NET 6 / Roslyn 4.3) with the installed .NET 10 SDK unless the .NET 6 SDK is also installed.
- `Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json` has `"rollForward": "LatestMajor"` to run on .NET 10. Preserve this setting after updating Jenny.
