---
paths: ["**/*Components.cs", "**/Jenny.properties", "**/Generated/**"]
---

# Грабли: кодогенерация Entitas (Jenny)

Генератор запускается извне Unity и читает уже скомпилированную сборку. Отсюда весь список.

Формат записи: симптом — причина — что делать. Наступил на новые — допиши сюда, это дешевле, чем разбираться повторно.

## Jenny не запускается: требует .NET 6

**Симптом.** `You must install or update .NET to run this application. Framework: 'Microsoft.NETCore.App', version '6.0.0'`.

**Причина.** Jenny из Entitas 1.14.1 собран под .NET 6, а установлен только более новый рантайм.

**Что делать.** В `Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json` добавить `"rollForward": "LatestMajor"`. **При обновлении Jenny правку повторить** — она затрётся.

## Roslyn-провайдеры Jenny падают на конфликте версий

**Симптом.** `Could not load file or assembly 'Microsoft.CodeAnalysis, Version=5.6.0.0'. The located assembly's manifest definition does not match the assembly reference.`

**Причина.** Jenny собран под Roslyn 4.3, а `Microsoft.Build.Locator` находит MSBuild из установленного .NET 10 SDK с Roslyn 5.x.

**Что делать.** Не использовать Roslyn-провайдеры без установленного .NET 6 SDK. В проекте сознательно выбраны рефлексионные провайдеры — см. `decisions.md`.

## `Could not load file or assembly 'Entitas'`

**Симптом.** Jenny падает при инстанцировании провайдеров данных.

**Причина.** В `Jenny.SearchPaths` нет пути, где лежит сам `Entitas.dll`.

**Что делать.** Держать в `Jenny.SearchPaths` и папки плагинов, и `Assets/Plugins/Entitas`, и `Library/ScriptAssemblies` (последняя нужна рефлексионным провайдерам, чтобы найти `_Project.Shared.dll`).

## Ключи конфига называются не так, как кажется

**Симптом.** `doctor` пишет `Unused key: Entitas.CodeGeneration.Plugins.TargetDirectory` и одновременно `Missing key: Jenny.Plugins.TargetDirectory`.

**Причина.** Путь вывода и путь к проекту — это ключи уровня Jenny, а не Entitas.

**Что делать.** Правильные имена: `Jenny.Plugins.TargetDirectory`, `Jenny.Plugins.ProjectPath`. Не угадывать ключи — запускать `./Jenny-Gen.bat doctor`, он перечисляет и лишние, и недостающие.

## Генерация запускается раньше компиляции и не видит компонентов

**Симптом.** Сгенерировались только контекст, `Entity`, `Matcher` — компонентов в API нет.

**Причина.** Рефлексионные провайдеры читают **скомпилированную** сборку `_Project.Shared.dll` из `Library/ScriptAssemblies`.

**Что делать.** Порядок всегда такой: написали компонент → Unity скомпилировала → `./Jenny-Gen.bat gen` → Unity скомпилировала ещё раз.

## `auto-import` падает без консоли

**Симптом.** `Cannot read keys when either application does not have a console or when console input has been redirected.`

**Причина.** При коллизии плагинов (одноимённые провайдеры в рефлексионном и Roslyn-варианте) команда спрашивает выбор интерактивно.

**Что делать.** Не гонять `auto-import` из скрипта. Он и так уже записал полный конфиг перед вопросом — дальше править `Jenny.properties` руками.

## `sed` ломает `Jenny.properties`

**Симптом.** После правки одной строки Jenny пишет `Invalid property: ...`.

**Причина.** `auto-import` записывает длинные списки в несколько строк с переносом через `\` в конце. Замена одной физической строки оставляет висящие продолжения.

**Что делать.** Править `Jenny.properties` целиком либо писать значения в одну строку через запятую.

---
