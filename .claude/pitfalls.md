# Грабли

Список ошибок, на которые в проекте уже наступали. Формат: симптом → причина → что делать. **Прежде чем долго дебажить непонятное поведение сборки, пакетов или кодогенерации — проверь, нет ли этого случая здесь.** Наступил на новые грабли — допиши сюда, это дешевле, чем разбираться повторно.

---

## Пакеты и зависимости

### Пакет тянет за собой чужую зависимость и ломает сборку

**Симптом.** Поставили безобидную библиотеку атрибутов Tri Inspector — проект перестал компилироваться с ошибкой внутри пакета `com.unity.localization`: `'ISet<string>' does not contain a definition for 'RemoveWhere'`.

**Причина.** В `package.json` Tri Inspector объявлена зависимость `com.unity.localization`. UPM подтянул Localization 1.5.8, а тот несовместим с установленным у нас Addressables 4.x.

**Что делать.** Перед установкой UPM-пакета из git смотреть его `package.json` на предмет `dependencies`. Пустой `dependencies` — хороший знак (так у SaintsField, который в итоге и взяли). Если зависимость уже подтянулась и ломает сборку — искать источник через `Packages/packages-lock.json`: там у каждого пакета видно `depth` и его собственные зависимости.

### Ошибка компиляции внутри пакета, который мы не ставили

**Симптом.** В консоли ошибка в файле из `Library/PackageCache/<чужой-пакет>`.

**Причина.** Это транзитивная зависимость. Мы её не выбирали, её притащил другой пакет.

**Что делать.** `grep -B2 -A6 '"<имя-пакета>"' Packages/packages-lock.json` покажет, кто именно её просит.

### NuGetForUnity: `Restore Packages` не ставит зависимости

**Симптом.** Прописали в `Assets/packages.config` пакет R3, сделали `NuGet/Restore Packages` — DLL появилась, но проект не компилируется: `The type or namespace name 'TimeProvider' could not be found`.

**Причина.** `Restore` восстанавливает ровно то, что перечислено в `packages.config`, и не разрешает зависимости. Разрешение делает установка через окно `Manage NuGet Packages` или API.

**Что делать.** Ставить через API, он и зависимости подтянет, и `packages.config` перепишет правильно:

```csharp
var p = new NugetForUnity.Models.NugetPackageIdentifier("R3", "1.3.1");
NugetForUnity.NugetPackageInstaller.InstallIdentifier(p, refreshAssets: true, isSlimRestoreInstall: false, allowUpdateForExplicitlyInstalled: true);
```

Вызвать это можно прямо из живого редактора: `unity command eval --code '...'`. Проверить нужные версии зависимостей заранее можно в nuspec: `https://api.nuget.org/v3-flatcontainer/<id>/<version>/<id>.nuspec` — смотреть группу `.NETStandard2.1`.

### Плагин, лежащий исходниками, не виден из наших сборок

**Симптом.** Библиотека лежит в `Assets/Plugins/`, но сборка `_Project.Shared` её не видит.

**Причина.** Исходники без `asmdef` попадают в `Assembly-CSharp`, а сборки с asmdef на неё не ссылаются.

**Что делать.** Дать плагину свой `asmdef`. У Zenject и FishNet он свой уже есть. На DLL это не распространяется: precompiled-сборки (Entitas, NuGet-пакеты) подключаются автоматически, пока в asmdef не выставлен `overrideReferences`.

---

## Unity CLI и живой редактор

### Операции с пакетами намертво зависают

**Симптом.** `unity command package_add/package_remove` отвечает `Another package operation is in progress`, `package_status` бесконечно показывает `in_progress`, и так по кругу.

**Причина.** В проекте есть ошибка компиляции. Пакетный менеджер не может завершить операцию, а трекер статуса в Pipeline-пакете остаётся висеть.

**Что делать.** Не долбиться в CLI. Править `Packages/manifest.json` напрямую (это обычный конфиг, не YAML-ассет), затем форсировать резолв:

```bash
unity command eval --code 'UnityEditor.PackageManager.Client.Resolve();'
```

Первым делом чинить саму ошибку компиляции — без этого пакетные операции не поедут.

### `package_add` сообщает об ошибке, хотя пакет установился

**Симптом.** CLI пишет `success:false`, `Timed out after 25s`, а пакет при этом появляется в манифесте.

**Причина.** Операция асинхронная, `--wait` не всегда дожидается; таймаут CLI короче, чем реальная установка.

**Что делать.** **Всегда проверять факт, а не ответ CLI**: `grep <пакет> Packages/manifest.json`. Не запускать повторную установку по ответу `success:false` — получите вторую операцию поверх незавершённой первой и зависание из предыдущего пункта.

### Несколько пакетных команд подряд молча не выполняются

**Симптом.** Цикл `for p in a b c; do unity command package_remove ...; done` удаляет только один пакет.

**Причина.** Каждая операция вызывает перезагрузку домена; следующая команда прилетает, пока редактор занят, и отбрасывается.

**Что делать.** Делать по одной операции с проверкой результата и повтором, а не пачкой.

---

### `unity command eval` не принимает директивы `using`

**Симптом.** Скрипт для `eval` / `eval_file`, начинающийся с `using UnityEditor;`, падает с `'UnityEditor' is a namespace but is used like a type` и `You must provide an initializer in a fixed or using statement declaration`.

**Причина.** Код выполняется как тело метода, а не как файл. `using` в теле метода — это оператор `using`, требующий переменной.

**Что делать.** Не писать `using` вовсе, а квалифицировать типы полностью: `UnityEditor.AssetDatabase.SaveAssets()`, `UnityEngine.GameObject.CreatePrimitive(...)`. Заодно снимается вторая частая ошибка — `Object is an ambiguous reference between UnityEngine.Object and object`.

## Кодогенерация Entitas (Jenny)

### Jenny не запускается: требует .NET 6

**Симптом.** `You must install or update .NET to run this application. Framework: 'Microsoft.NETCore.App', version '6.0.0'`.

**Причина.** Jenny из Entitas 1.14.1 собран под .NET 6, а установлен только более новый рантайм.

**Что делать.** В `Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json` добавить `"rollForward": "LatestMajor"`. **При обновлении Jenny правку повторить** — она затрётся.

### Roslyn-провайдеры Jenny падают на конфликте версий

**Симптом.** `Could not load file or assembly 'Microsoft.CodeAnalysis, Version=5.6.0.0'. The located assembly's manifest definition does not match the assembly reference.`

**Причина.** Jenny собран под Roslyn 4.3, а `Microsoft.Build.Locator` находит MSBuild из установленного .NET 10 SDK с Roslyn 5.x.

**Что делать.** Не использовать Roslyn-провайдеры без установленного .NET 6 SDK. В проекте сознательно выбраны рефлексионные провайдеры — см. `decisions.md`.

### `Could not load file or assembly 'Entitas'`

**Симптом.** Jenny падает при инстанцировании провайдеров данных.

**Причина.** В `Jenny.SearchPaths` нет пути, где лежит сам `Entitas.dll`.

**Что делать.** Держать в `Jenny.SearchPaths` и папки плагинов, и `Assets/Plugins/Entitas`, и `Library/ScriptAssemblies` (последняя нужна рефлексионным провайдерам, чтобы найти `_Project.Shared.dll`).

### Ключи конфига называются не так, как кажется

**Симптом.** `doctor` пишет `Unused key: Entitas.CodeGeneration.Plugins.TargetDirectory` и одновременно `Missing key: Jenny.Plugins.TargetDirectory`.

**Причина.** Путь вывода и путь к проекту — это ключи уровня Jenny, а не Entitas.

**Что делать.** Правильные имена: `Jenny.Plugins.TargetDirectory`, `Jenny.Plugins.ProjectPath`. Не угадывать ключи — запускать `./Jenny-Gen.bat doctor`, он перечисляет и лишние, и недостающие.

### Генерация запускается раньше компиляции и не видит компонентов

**Симптом.** Сгенерировались только контекст, `Entity`, `Matcher` — компонентов в API нет.

**Причина.** Рефлексионные провайдеры читают **скомпилированную** сборку `_Project.Shared.dll` из `Library/ScriptAssemblies`.

**Что делать.** Порядок всегда такой: написали компонент → Unity скомпилировала → `./Jenny-Gen.bat gen` → Unity скомпилировала ещё раз.

### `auto-import` падает без консоли

**Симптом.** `Cannot read keys when either application does not have a console or when console input has been redirected.`

**Причина.** При коллизии плагинов (одноимённые провайдеры в рефлексионном и Roslyn-варианте) команда спрашивает выбор интерактивно.

**Что делать.** Не гонять `auto-import` из скрипта. Он и так уже записал полный конфиг перед вопросом — дальше править `Jenny.properties` руками.

### `sed` ломает `Jenny.properties`

**Симптом.** После правки одной строки Jenny пишет `Invalid property: ...`.

**Причина.** `auto-import` записывает длинные списки в несколько строк с переносом через `\` в конце. Замена одной физической строки оставляет висящие продолжения.

**Что делать.** Править `Jenny.properties` целиком либо писать значения в одну строку через запятую.

---

## Симуляция и детерминизм

### `math.normalize` тайком ломает детерминизм генерации

**Симптом.** Мир у сервера и клиента расходится, хотя в генераторе нет ни одной запрещённой функции — только сложение, умножение и нормализация векторов.

**Причина.** Внутри `math.normalize` может использоваться `rsqrt` — быстрое приближение обратного корня, которое не обязано быть корректно округлено и отличается между платформами и режимами компиляции.

**Что делать.** В генераторе мира нормализовать вектор явно: посчитать длину через `sqrt` и поделить. Сам `sqrt` безопасен — по IEEE-754 он обязан быть корректно округлён, в отличие от `rsqrt` и трансцендентных функций.

### Клиент переигрывает тик и получает другой результат

**Симптом.** Появится в вехе M5, когда заработает предсказание: персонаж дёргается, хотя ввод тот же самый.

**Причина.** Система, результат которой зависит от порядка обработки сущностей (расталкивание капсул, конфликт за ресурс, урон по площади), обходит группу в порядке создания сущностей. На сервере и на клиенте этот порядок разный.

**Что делать.** Сортировать сущности по стабильному идентификатору перед такими вычислениями. Это инвариант 9 в `CLAUDE.md`.

### Burst свернул умножение со сложением, и результат поехал

**Симптом.** Один и тот же код даёт чуть разные числа в редакторе и в билде.

**Причина.** Компилятор имеет право свернуть `a * b + c` в одну FMA-инструкцию, у которой другое округление.

**Что делать.** В коде, от которого требуется воспроизводимость, ставить строгий режим float (`FloatMode.Strict`) и не включать fast-math.

### Окно Entitas сыплет ошибками GUI, когда состояние меняют извне

**Симптом.** В консоли появляются `ArgumentException: Getting control 0's position in a group with only 0 controls when doing repaint` и `NullReferenceException` со стеком через `DesperateDevs.Unity.Editor.EditorLayout.SearchTextField`.

**Причина.** Инспектор Entitas Visual Debugging рисует выбранную сущность и не переживает изменения её состава компонентов посреди перерисовки. Случается, когда сущность правят из `unity command eval` или из отладчика при открытом окне Entitas.

**Что делать.** Игнорировать: к игровому коду отношения не имеет. Чтобы проверить, что консоль действительно чистая, снять выделение с сущности в окне Entitas (или закрыть его) и перезайти в Play mode.

## Сторонние библиотеки

### Zenject: три ошибки в консоли на каждой перезагрузке домена

**Симптом.** `Method 'ResetStaticValues' is in a generic class, but [RuntimeInitializeOnLoad] methods cannot be in generic classes` — ровно три штуки.

**Причина.** В `ListPool<T>`, `HashSetPool<T>`, `DictionaryPool<T>` из Extenject 9.2.1 стоит `[RuntimeInitializeOnLoadMethod]`. Unity такие методы в generic-классах не вызывает — то есть код и так был мёртвым, но ошибку пишет.

**Что делать.** Правка уже применена, метод удалён. **После обновления Zenject повторить** — полный список локальных правок в чужих библиотеках лежит в `CLAUDE.md`.
