---
paths: ["**/*Components.cs", "**/*Component.cs", "**/ReplicatedAttribute.cs", "**/TypeDrawers/**", "**/Generated/**", "Jenny/**", "Jenny.properties", "Jenny-Gen.bat"]
---

# Компоненты и Jenny

Грабли: `.claude/pitfalls/entitas-codegen.md`, `.claude/pitfalls/third-party.md`. Решения: `.claude/decisions/architecture.md`.

## Данные

- Компоненты объявляются только в `_Project.Shared`: Jenny сканирует эту сборку.
- Общие компоненты — `EntitasCore/Common/CommonComponents.cs`, только данные многих фич (`NetworkId`, `Position`, `Rotation`, `Player`); данные фичи — `Gameplay/Features/<Name>/<Name>FeatureComponents.cs`, чтобы механику читали по одному-двум файлам.
- Порядок в файле фичи: состояние → флаги → запросы → события. Старые файлы раскладываются при правке, без массового прохода.
- Имена классов-компонентов уникальны на весь проект: `IgnoreNamespaces = true` убирает namespace из сгенерированного API.
- Только данные: без методов, конструкторов, свойств с логикой, ссылок на Unity-объекты, словарей и коллекций со ссылками. Состояние целиком снимается и восстанавливается.
- Векторы и повороты — `Unity.Mathematics`: `float3`, `float2`, `quaternion`.
- Игровые сроки — целые тики (`ReadyAtTick`, `DurationTicks`). `SimulationTime.SecondsToTicks` используется при авторинге.
- Единственное значение называется `Value`; несколько полей — по `code-style.md`.
- Игровое состояние хранится в компонентах, без статических полей и сервисных синглтонов. Исключение — нативный кэш вокселей `ChunkStore`; `NativeArray` в компонент не кладётся (`voxel-world.md`).

## Атрибуты

| Атрибут / форма | Контракт |
|---|---|
| `[Game]` | Контекст `Game` |
| `[Game, Unique]` | Один экземпляр на контекст; API контекста. Ось времени и счётчики, не состояние отдельной сущности |
| `[PrimaryEntityIndex]` на поле | Поиск по значению; повтор значения вызывает исключение |
| Без полей | Флаг, например `entity.isGrounded` |
| `[Event(EventTarget.Self)]` | Уведомление вью об изменении; см. `mono-entity-bridge.md` |
| `[Replicated]` | Данные для зрителей; см. `net-layer.md` |

Для `[Replicated]` годятся числа, bool, enum и структуры из них; кодек пишет генератор исходников, нарушение — ошибка компиляции с путём поля. Полный список и `partial` для приватных полей — `net-layer.md`.

Новый тип `Unity.Mathematics` в компоненте требует отрисовщик в `Code/Editor/TypeDrawers/` по существующему образцу: swizzle-свойства без него вызывают рекурсию инспектора Entitas.

## Генерация

- Генератор — `Jenny/` в корне; конфиг — `Jenny.properties`. Команды из корня: `./Jenny-Gen.bat gen`, `doctor`, `dump`.
- Вывод — `Assets/_Project/Code/Shared/Generated/`: вручную не править; перед генерацией каталог очищается.
- Провайдеры рефлексионные: читают `Library/ScriptAssemblies/_Project.Shared`, не исходники.
- Порядок: компиляция изменённых компонентов → проверить свежую `Library/ScriptAssemblies/_Project.Shared.dll` и наличие новых компонентов в ней → `gen` → повторная компиляция Unity. Один `recompile_status: completed` не доказывает обновление DLL; проверка — `pitfalls/unity-editor.md`.
- Новый контекст добавляется в `Entitas.CodeGeneration.Plugins.Contexts`; сейчас только `Game`.
- Roslyn-провайдер (.NET 6 / Roslyn 4.3) не включается с установленным .NET 10 SDK без установки .NET 6 SDK.
- `Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json` содержит `"rollForward": "LatestMajor"` для запуска на .NET 10; после обновления Jenny сохранить настройку.
