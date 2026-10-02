---
paths: ["**/*Components.cs", "**/Jenny.properties", "**/Generated/**"]
---

# Jenny

## Запуск требует .NET 6

В Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json стоит runtime 6.0.0. Для установленного .NET 10 добавлен `"rollForward": "LatestMajor"`; после обновления повтори.

## Roslyn-конфликт Microsoft.CodeAnalysis

Jenny использует Roslyn 4.3, MSBuild.Locator находит .NET 10/Roslyn 5.x. Ошибка manifest definition mismatch — не причина менять ссылки проекта. Используются рефлексионные провайдеры; Roslyn без .NET 6 SDK не включать. Решение: [architecture.md](../decisions/architecture.md).

## Could not load assembly Entitas

Jenny.SearchPaths должен включать плагины Jenny, Assets/Plugins/Entitas и Library/ScriptAssemblies для _Project.Shared.dll.

## Doctor сообщает Unused/Missing key

Вывод/проект — Jenny.Plugins.TargetDirectory и Jenny.Plugins.ProjectPath, не Entitas.CodeGeneration.Plugins. Проверка `./Jenny-Gen.bat doctor`; список ключей — dump.

## Генерация не видит компоненты

Провайдеры читают DLL, не исходник. Порядок: компонент → компиляция Shared → Jenny-Gen.bat gen → компиляция потребителей. После gen проверь Game/Components/Game<Имя>Component.cs; errors Client/Server/EntryPoint/Tests не мешают, если Shared действительно обновлён.

## Цикл компиляция ↔ генерация

Новый потребитель требует отсутствующий API, а удаление поля/компонента ломает старый Generated. Разделяй компоненты и потребителей на два прохода:

1. Подготовь совместимый исходник компонента; новый API ещё не вызывай. При удалении временно сохраняй тип/поля, нужные старому выводу.
2. Подтверди свежую Shared.dll, выполни gen; только затем подключай потребителей нового API.
3. Сними временную совместимость исходников, при необходимости повтори компиляцию/gen. Проверь итоговых потребителей и тесты.

Прежний обход с ручными заглушками Generated — исторический, не применяется: нарушает запрет главной памятки. Вручную меняется исходный компонент, не вывод Jenny. Если совместимый первый проход невозможен, согласуй способ разрыва цикла с пользователем.

Не откатывай чужие изменения. Не выноси MonoBehaviour/ScriptableObject из Assets: это ломает GUID-ссылки. Временное содержимое исходника сохраняй точной копией.

## Auto-import требует интерактивную консоль

Коллизия одноимённых reflection/Roslyn-провайдеров вызывает вопрос. Не запускай auto-import из скрипта; конфиг обычно уже записан до вопроса, проверь и правь явно.

## Правка строки ломает Jenny.properties

Списки могут продолжаться через \ в конце строки. Замена только первой строки оставляет хвосты. Меняй значение целиком или записывай одной строкой через запятую.

## Jenny молча удалил компонент

2026-09-27 AppearanceSet получил static readonly Color32; reflection вне Unity потребовал Unity-тип при загрузке и провайдер пропустил компонент без warning. Замена поля свойством вернула файл (84→85).

В типах полей компонента не держи static-поля Unity-типа; используй const либо вычисляемое свойство. Unity-типы внутри тел методов не разбираются при загрузке. После gen читай git status Generated: неожиданно удалённый Game*Component.cs требует расследования.