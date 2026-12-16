---
paths: ["Assets/Plugins/**", "Assets/_Project/Code/Editor/**"]
---

<a id="сторонние-библиотеки"></a>

# Third-party libraries

<a id="три-resetstaticvalues-ошибки-zenject"></a>

## Three Zenject ResetStaticValues errors

Unity 6 does not call RuntimeInitializeOnLoadMethod in generic ListPool/HashSetPool/DictionaryPool classes. In Extenject 9.2.1, ResetStaticValues was removed from `Assets/Plugins/Zenject/Source/Factories/Pooling/Util/`. Recheck/reapply after updates.

<a id="entitas-показывает-componentsn-без-списка"></a>

## Entitas shows Components(N) without a list

NullReference/Getting control 0 through EditorLayout.SearchTextField: the library looks for the old ToolbarSeachTextField; Unity 6 fixed the name to ToolbarSearchTextField. EntitasInspectorStyleAliases.cs adds the old names to skins without changing the DLL. A theme switch loses the aliases; recompilation restores them.

<a id="выделение-float3-компонента-даёт-stackoverflow"></a>

## Selecting a float3 component causes StackOverflow

EntityDrawer follows float3.xxx→float3 swizzle properties through reflection and never stops. `Code/Editor/TypeDrawers/` already has ITypeDrawer implementations for float2/float3/quaternion; Entitas finds them automatically. A new Mathematics type (float4, int3, float3x3) needs a drawer before testing it in the inspector.
