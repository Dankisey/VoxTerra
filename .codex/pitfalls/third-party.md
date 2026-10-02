---
paths: ["Assets/Plugins/**", "Assets/_Project/Code/Editor/**"]
---

# Сторонние библиотеки

## Три ResetStaticValues-ошибки Zenject

Unity 6 не вызывает RuntimeInitializeOnLoadMethod в generic-классах ListPool/HashSetPool/DictionaryPool. В Extenject 9.2.1 метод ResetStaticValues удалён из `Assets/Plugins/Zenject/Source/Factories/Pooling/Util/`; после обновления повтори проверку/правку.

## Entitas показывает Components(N) без списка

NullReference/Getting control 0 через EditorLayout.SearchTextField: библиотека ищет старый ToolbarSeachTextField, Unity 6 исправила имя на ToolbarSearchTextField. EntitasInspectorStyleAliases.cs добавляет старые имена в скины; DLL не меняется. Смена темы теряет алиасы, перекомпиляция восстанавливает.

## Выделение float3-компонента даёт StackOverflow

EntityDrawer рефлексивно обходит swizzle-свойства float3.xxx→float3 и не заканчивает обход. В `Code/Editor/TypeDrawers/` уже есть ITypeDrawer для float2/float3/quaternion, Entitas находит их сам. Новый Mathematics-тип (float4, int3, float3x3) требует отрисовщика до проверки инспектором.