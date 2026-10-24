---
paths: ["**/*Components.cs", "**/Jenny.properties", "**/Generated/**"]
---

# Jenny

<a id="запуск-требует-net-6"></a>

## Startup requires .NET 6

Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json targets runtime 6.0.0. `"rollForward": "LatestMajor"` was added for the installed .NET 10. Restore it after updates.

<a id="roslyn-конфликт-microsoftcodeanalysis"></a>

## Roslyn Microsoft.CodeAnalysis conflict

Jenny uses Roslyn 4.3; MSBuild.Locator finds .NET 10/Roslyn 5.x. A manifest definition mismatch is not a reason to change project references. Use reflection providers. Do not enable Roslyn without the .NET 6 SDK. Decision: [architecture.md](../decisions/architecture.md).

## Could not load assembly Entitas

Jenny.SearchPaths must include Jenny plugins, Assets/Plugins/Entitas, and Library/ScriptAssemblies for _Project.Shared.dll.

<a id="doctor-сообщает-unusedmissing-key"></a>

## Doctor reports Unused/Missing key

Output/project keys are Jenny.Plugins.TargetDirectory and Jenny.Plugins.ProjectPath, not Entitas.CodeGeneration.Plugins. Check with `./Jenny-Gen.bat doctor`; use dump to list keys.

<a id="генерация-не-видит-компоненты"></a>

## Generation cannot see components

Providers read the DLL, not source files. Order: component → compile Shared → Jenny-Gen.bat gen → compile consumers. After gen, check Game/Components/Game<Name>Component.cs. Client/Server/EntryPoint/Tests errors do not block this if Shared was actually updated.

<a id="цикл-компиляция--генерация"></a>

## Compilation ↔ generation cycle

A new consumer needs a missing API, while removing a field/component breaks old Generated code. Change components and consumers in two passes:

1. Prepare compatible component source; do not call the new API yet. When removing data, temporarily keep the types/fields required by old output.
2. Confirm a fresh Shared.dll and run gen. Only then add consumers of the new API.
3. Remove temporary source compatibility. Compile/generate again if needed. Check final consumers and tests.

The old workaround of handwritten Generated stubs is historical and must not be used: it violates the root rule. Edit component source, not Jenny output. If a compatible first pass is impossible, agree on a way to break the cycle with the user.

`[DontGenerate]` alone still leaves an `IComponent` in `GameComponentsLookup`. For a compatible rename, first keep the old declaration with this attribute and generate the new API. Switch callers, temporarily remove `IComponent` from the old declaration (the remaining generated lookup only needs its type), compile, and generate again. Then remove the old declaration, compile, and verify a final generation is unchanged. Do not retain this compatibility declaration after the task.

Do not revert others' changes. Do not move MonoBehaviour/ScriptableObject files out of Assets: this breaks GUID references. Keep an exact copy of any source content changed temporarily.

<a id="перенос-типа-который-generated-называет-полным-именем"></a>

## Moving a type that Generated references by full name

A component or its field type changes namespace. Old Generated code refers to the old full name, Shared cannot compile, and Jenny reads only the compiled DLL. A compatible first pass is impossible: C# cannot make the old name refer to the type at its new location. Allowed method (user choice on 2026-10-16, R27): use a script to replace only the full names of moved types in Generated → compile → `gen`. The `gen` output is the result: moving a component changes `GameComponentsLookup` indexes, which are grouped by namespace. Then compile and run `gen` a second time; the Generated diff must be empty.

<a id="auto-import-требует-интерактивную-консоль"></a>

## Auto-import needs an interactive console

Reflection/Roslyn providers with matching names cause a prompt. Do not run auto-import from a script. The config is usually written before the prompt; check and edit it explicitly.

<a id="правка-строки-ломает-jennyproperties"></a>

## Editing one line breaks Jenny.properties

Lists may continue with a trailing \. Replacing only the first line leaves stale entries. Replace the whole value or write one comma-separated line.

<a id="jenny-молча-удалил-компонент"></a>

## Jenny silently removed a component

On 2026-09-27, AppearanceSet gained a static readonly Color32 field. Reflection outside Unity needed a Unity type at load time, and the provider skipped the component without a warning. Replacing the field with a property restored the file (84→85).

Do not put static fields of Unity types in component field types; use constants or computed properties. Unity types inside method bodies are not inspected at load time. After gen, inspect git status for Generated: an unexpectedly deleted Game*Component.cs needs investigation.
