---
paths: ["Assets/Plugins/**", "Assets/_Project/Code/Editor/**"]
---

# Грабли: сторонние библиотеки

Локальные правки в чужом коде и их поведение после обновления. Полный список правок — в `AGENTS.md`.

Формат записи: симптом — причина — что делать. Наступил на новые — допиши сюда, это дешевле, чем разбираться повторно.

## Zenject: три ошибки в консоли на каждой перезагрузке домена

**Симптом.** `Method 'ResetStaticValues' is in a generic class, but [RuntimeInitializeOnLoad] methods cannot be in generic classes` — ровно три штуки.

**Причина.** В `ListPool<T>`, `HashSetPool<T>`, `DictionaryPool<T>` из Extenject 9.2.1 стоит `[RuntimeInitializeOnLoadMethod]`. Unity такие методы в generic-классах не вызывает — то есть код и так был мёртвым, но ошибку пишет.

**Что делать.** Правка уже применена, метод удалён. **После обновления Zenject повторить** — полный список локальных правок в чужих библиотеках лежит в `AGENTS.md`.

## Entitas: инспектор сущности показывает «Components (N)» и пустоту под ним

**Симптом.** Выделяешь сущность в иерархии — в инспекторе только заголовок со счётчиком
компонентов, сам список не рисуется. Консоль забивается парой исключений на кадр:
`NullReferenceException` и `ArgumentException: Getting control 0's position in a group with
only 0 controls`, обе со стеком через `DesperateDevs.Unity.Editor.EditorLayout.SearchTextField`.

**Причина.** Опечатка, которая когда-то была у самой Unity. Встроенные стили поля поиска
назывались `ToolbarSeachTextField` (без «r» в «Search»), и `EditorLayout` ищет их по этому
имени. В Unity 6 опечатку исправили на `ToolbarSearchTextField`, старого имени больше нет,
`GUISkin.FindStyle` отдаёт `null`, а `GUILayout.TextField` с пустым стилем падает. Дальше
рушится разметка IMGUI, и всё, что должно было рисоваться после поля поиска, не рисуется.

**Что делать.** Правка уже есть:
`Assets/_Project/Code/Editor/EntitasInspectorStyleAliases.cs` добавляет в скины редактора
копии нужных стилей под старыми именами. Живёт у нас, а не в чужих файлах, поэтому
обновление Entitas её не сотрёт — сами DLL поправить всё равно нельзя, Entitas поставляется
собранным. Смена темы редактора пересобирает скины и алиасы теряет; лечится любой
перекомпиляцией скриптов.

## Entitas: выделение сущности с полем float3 роняет редактор StackOverflowException

**Симптом.** `StackOverflowException` со стеком из сотен вложенных
`EntityDrawer.DrawObjectMember`. Появляется ровно в момент выделения сущности, у которой
есть компонент с `float3`, `float2` или `quaternion`.

**Причина.** Для незнакомого типа `EntityDrawer` перебирает публичные члены рефлексией.
У типов `Unity.Mathematics` есть swizzle-свойства: `float3.xxx` снова возвращает `float3`,
у того снова есть `xxx`, и так до переполнения стека. К самому Entitas претензий нет —
он не может знать про типы, у которых рефлексия не заканчивается.

**Что делать.** Правка уже есть: `Assets/_Project/Code/Editor/TypeDrawers/` содержит
реализации `ITypeDrawer` для `float2`, `float3` и `quaternion`. Entitas находит их сам,
перебирая редакторские сборки, — регистрировать ничего не нужно. **Заводишь компонент
с новым типом из `Unity.Mathematics` (`float4`, `int3`, `float3x3`) — заведи и отрисовщик
рядом**, иначе первое же выделение такой сущности уронит редактор.
