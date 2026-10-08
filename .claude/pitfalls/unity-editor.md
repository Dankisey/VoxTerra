# Unity CLI и живой редактор

Перед долгой работой прочитай файл; напоминание — хук unity command. Codex вызывает CLI по установленному skill unity-cli; примеры ниже показывают редакторскую операцию. Проверяй результат, не success/true.

## Пакетная операция зависла

Another package operation is in progress / бесконечный in_progress: ошибка компиляции не дала завершиться операции. Сначала исправь её; при необходимости правь manifest.json и вызови `UnityEditor.PackageManager.Client.Resolve();`. Повторные package_add/remove не лечат занятый трекер.

## Package_add вернул ошибку после установки

Timed out after 25s может закончиться установленным пакетом. Проверь manifest.json (`rg '<пакет>' Packages/manifest.json`) и состояние импорта перед повтором.

## Пачка пакетных команд выполнила одну

Операция перезагружает домен, следующие вызовы приходят занятому редактору. Делай по одной с проверкой результата.

## Eval не принимает using

Eval/eval_file выполняются как тело метода. Квалифицируй типы полностью, без директив using; это также убирает неоднозначный Object.

## Команды зависли, процесс Responding

Модалка блокирует редакторский цикл, но качает сообщения Windows. В Editor.log может быть Running N tests / timed out / Invalidated previous test run; CPU почти не растёт. Проверка:

```powershell
$a=(Get-Process -Id <pid>).CPU
Start-Sleep -Seconds 10
(Get-Process -Id <pid>).CPU - $a
```

Открой Unity и прочитай диалог; Responding не доказывает выполнение. Перед длинной операцией выйди из play mode, сохрани сцену; автоматический цикл play/stop заканчивай вне play mode. Не перезапускай редактор вместо выяснения вопроса модалки.

Фильтр тестов: --filter <полное имя класса> --filter_type testName. Допустимы testName, assembly, category; Namespace нет. Частичный прогон нужен при диагностике падения, не перед каждым полным набором.

## ExecuteMenuItem=true, работа не сделана

Reserialize NetworkObjects только открывает окно; работа начинается Run Task. Результат — изменённые поля префаба, не true. Программный эквивалент internal-методов через reflection:

```csharp
// Generator.GetNetworkObjects(null)
// каждый NetworkObject: RemoveDuplicateNetworkObjects(),
// ReserializeEditorSetValues(setWasActiveDuringEdit: true, setSceneId: false), SetDirty
// AssetDatabase.SaveAssets()
```

Scene-ресериализация нужна при NetworkObject в сцене; в текущей Gameplay игрок/моб спавнятся префабами. То же правило для любого меню-мастера.

## Git Bash изменил путь иерархии

/SceneContext превратился в C:/Program Files/Git/SceneContext через MSYS. Используй instanceId из find_gameobjects или eval/GameObject.Find; //SceneContext тоже обходит конверсию.

## Из preloadedAssets пропал InputSystem_Actions

После аварийного перезапуска замечен preloadedAssets:[], причина не установлена. В редакторе ввод работал, билд рисковал потерять project-wide actions. Читай git diff ProjectSettings. Восстановление:

```csharp
UnityEditor.PlayerSettings.SetPreloadedAssets(new[] {
    UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/InputSystem_Actions.inputactions")
});
```

## GUI Entitas падает при внешней правке сущности

Getting control 0 / NullReference через SearchTextField: инспектор может не пережить изменение состава во время repaint. Сними выделение/закрой окно, перезайди play mode и проверь чистую консоль. Если пустой Components(N) остаётся без внешней правки, проверь алиасы стилей: [third-party.md](third-party.md).

## QueueStateEvent виден eval, но не игре

Без фокуса Unity eval и play mode видят разные буферы устройства. True у Keyboard.current в eval не доказывает живой ввод. Проверяй IInputSource.ReadCommand edit-mode тестом, сеть — серверной сущностью; реальный ввод в двух окнах проверяет пользователь.

## Test_status показал 0 тестов после полного прогона

2026-10-07: `run_tests` без `--mode` выполнил EditMode (Console: Run finished 1761/1761), затем запустил пустой PlayMode; test_status вернул completed с total 0. Запускай `run_tests --mode EditMode`; результат прошлого набора есть в Console и `%USERPROFILE%/AppData/LocalLow/DefaultCompany/CubePG/TestResults.xml`.

## Save_all открыл модальное «Save Scene»

2026-10-08: после агентского превью камеры в редакторе осталась безымянная сцена Untitled; `save_all` открыл диалог «Save Scene» (сохранить как), основной поток встал, `build` и статус-команды падали по таймауту 30 с при Responding = True. Диалог закрыл пользователь, Gameplay вернулась. Перед долгими операциями проверяй `list_open_scenes`: безымянную сцену не сохраняй, открой нужную через `EditorSceneManager.OpenScene`. Временную диагностику веди в PreviewScene, а не в новой сцене.

## Перезапуск редактора очистил Temp

Unity стирает `Temp/` при новом запуске: пропали скрипты проверки bundles и превью. Рабочие скрипты и отчёты агента держи в `.claude/otherFiles/` (проверка билда — `verify-build-content.cs`), в `Temp/` — только одноразовое.

## Completed относится к прошлой компиляции

Unity могла ещё не заметить файл; тесты зелёные на прежней DLL. Найди новый тип/метод в собранных байтах:

```powershell
$bytes = [System.IO.File]::ReadAllBytes('Library/ScriptAssemblies/_Project.Tests.dll')
[System.Text.Encoding]::UTF8.GetString($bytes).Contains('MyNewTest')
```

False — обновление не подтверждено. Refresh, компиляция, затем повторная проверка.

## Up_to_date скрывает ошибку компиляции

Статус-команда может вернуть failed:false/errors:[] после реального падения. Проверь LastWriteTime _Project.Shared.dll и `rg -n 'error CS' "$env:LOCALAPPDATA/Unity/Editor/Editor.log"`. Причина в логе, прежняя DLL/консоль её не заменяют.

## Временные объекты оказались сохранены в сцене

В диагностическом цикле после SaveAssets временный объект попал в .unity, отдельного SaveScene не вызывали. **Не выводи из этого универсальную гарантию API**; проверяй диск после редакторских сохранений. Удали временные объекты, SaveScene, `rg '<имя>' <сцена>.unity`. ClearSceneDirtiness (internal/reflection) снимает флаг, не чинит сохранённый файл.

## Тесты ждут Save Gameplay после eval-диагностики

2026-10-07: модальный Save Gameplay остановил `SaveModifiedSceneTask`; main-thread timeout пришёл при Pipeline Ready и процессе Responding. Ручной вызов NUnit-фикстуры через eval обходит изоляцию Test Runner: SetUp в parry-cosmetic-red создаёт обычные GameObjects в активной сцене; goblin-preview переносит тело через AddSingleGO в Preview Scene только после сборки. DestroyImmediate не гарантирует снятия dirty. Изменение флага до/после не измерялось, поэтому конкретный источник диалога не установлен; после Save проверены чистый Git diff Gameplay и четыре штатных корня.

Создавай диагностику сразу в Preview Scene/с HideAndDontSave либо фиксируй `scene.isDirty` до и после. Перенос в preview и очистка в finally сами по себе не доказывают изоляцию. Не устраняй модалку общим SaveAssets/SaveScene: сначала проверь изменения в памяти, сохраняй только согласованный авторинг.

## Capture_scene_view записал файл в Assets

save_path использует authoring root Assets: запрос F:/UnityProjects/CubePG/.claude/otherFiles/probe.png дал Assets/.claude/otherFiles/probe.png; путь вне проекта отвергается. Смотри savedPath, затем убери временный файл. Папки с точкой Unity игнорирует, но файл на диске остаётся.

## Внешняя правка открытой .unity остановила команды

Main thread operation timed out after 5000ms при status=ready: диалог The open scene(s) have been modified externally. Ready относится к bridge. По PID Unity перечисли окна/прочитай диалог. Reload выбрасывает несохранённое и читает диск; Don't reload сохраняет память, диск может затереться следующим SaveScene.

Поля открытой сцены меняй через eval/set_serialized_field. YAML — при закрытом редакторе.

## Дата CubePG.exe не обновилась после билда

Launcher инкрементальный билд не переписывает. Подтверждение:
- [PlayerBuild] succeeded: <байт> at Builds/CubePG.exe из report.summary;
- свежая Builds/CubePG_Data/Managed/_Project.Shared.dll;
- свежая Builds/CubePG_Data/globalgamemanagers.

Menu=true и старая дата exe сами по себе ничего не говорят о новом коде.

## Правка YAML загруженного ассета пропала

2026-10-04: числа в Werewolf.asset поправлены текстом, затем eval сделал SetDirty и SaveAssets — редактор записал свою копию из памяти поверх правки. Ассет, уже загруженный в редактор, меняй через SerializedObject (`FindProperty(...)`, `ApplyModifiedPropertiesWithoutUndo`) и проверяй git diff. Правка значения по умолчанию в коде не меняет уже сохранённый ассет.

## Тест прочитал старый .asset

AssetDatabase кэширует содержимое; run_tests не импортирует внешнюю правку. Сначала импорт/Refresh и компиляция, затем **чтение изменённого поля через AssetDatabase**, затем тест. Один completed не доказывает свежесть — см. проверки DLL выше. В используемом Pipeline нет refresh_assets.

## CLI сам обновился, bridge несовместим

2026-09-28: beta.6→beta.8 при pipeline 0.5.0-exp.1, сообщение «пакет слишком старый». Unity pipeline upgrade из проекта, затем фокус Unity для resolve. Не исчезло — ищи error CS, домен со старым пакетом не перезагрузился.

Пока bridge недоступен, dotnet build _Project.EntryPoint.csproj/_Project.Tests.csproj проверяет наш код; csproj свежи лишь после обновления Unity и не подтверждают импорт/линковку игрока.

Pipeline 0.8: data.result — объект, get_console_logs → console, записи data.result.entries, уровень logType. Claude-проверка .claude/tools/verify.sh должна разбирать JSON.

## Default-объект испортился после загрузки ассета

2026-09-29: общий static DodgeDefinition.Default использовался инициализатором SerializeField; Unity записала в него данные реального ассета. Поштучные тесты зелёные, полный прогон получает статусы №9/№10.

Default сериализуемого mutable-класса всегда создаёт **новый экземпляр**, например `Default => new DodgeDefinition()`; не общий static-объект.

## Долгая команда превысила eval-таймаут

Прямой eval ждёт 5 с, delayCall в фоновом редакторе может не выполниться. Билд/массовый импорт запускай заданием `unity command eval '...' --detach`, следи `unity job status <id>`; затем проверяй report/файлы. Ответ scheduled не означает начало работы.

## Корень косметики уничтожен раньше Dispose

**Симптом:** MissingReferenceException в StaggerStars.Hide/Destroy/Service.Dispose при выходе из Play. Unity уже уничтожила самостоятельный корень сцены, а Zenject ещё освобождает сервис.

**Исправление:** Hide/Destroy выдерживают уже уничтоженный Unity-объект; Dispose освобождает оставшиеся объекты, общий меш и материал. Корень не переподчиняется сетевому телу ради порядка уничтожения.

**Проверка 2026-10-02:** два lifecycle-теста сначала воспроизвели ошибку, после защиты оба прошли. Реальный повтор ExitPlay с активными Stars / Seat / GroundWings после baseline Console seq 310 не дал новых ошибок: errors 0, warnings 0. Прежняя NullReferenceException ContextObserverBehaviour.OnDestroy относится к Entitas VisualDebugging; в этом повторе она не воспроизвелась и не является той же ошибкой StaggerStars.

## Addressables предупреждает о последней сцене при Stop Play

Симптом, 2026-10-07, Addressables 4.0.1: Stop Play даёт `Unloading the last loaded scene ... is not supported`; стек начинается в `EditorApplication.Internal_PlayModeStateChanged` и проходит через `Addressables.PlayModeStateChangedCleanup` → `AddressablesImpl.Dispose`. Причина: Single-переход заменял Bootstrap адресуемой Gameplay, и очистка пакета пыталась выгрузить единственную сцену Unity.

Исправление: Bootstrap остаётся обычной опорной сценой без игровых ресурсов. В Gameplay `SceneContext._autoRun = false`; ContentStartup ожидает Additive-загрузку, активирует уже загруженную сцену, затем вызывает `SceneContext.Run()` и `Resolve<SceneKernel>().Initialize()`. Пакет и ISceneLoader могут выгрузить Gameplay при оставшейся Bootstrap; пакет и фильтры консоли не меняются.

Проверка 2026-10-07: два последовательных цикла Play → хост → Stop Play дали errors 0 / warnings 0 (nativeConsole seq 289→296 и 296→303). Gameplay активна и Initialize завершён; Chunks, DebugUI и игрок находятся в Gameplay, оба соединения запущены и риги готовы. Единственный корень Bootstrap — SceneContext. В третьем Play после `ISceneLoader.UnloadAllAsync` загружена и активна только Bootstrap, реестр содержит только её SceneContext; Stop Play также errors 0 / warnings 0.

## Диагностическое чтение player bundles загрязнило следующий Play

2026-10-07: временная проверка билда в Editor загрузила player bundles и вызвала `AssetBundle.Unload(false)`. Загруженные ScriptableObject остались в памяти; при следующем Play/domain reload появились `No script asset for ...`, хотя одноимённые файлы классов существовали.

Проверку bundles выполняй вне Play; в `finally` вызывай `Unload(true)` только для bundles, загруженных этой проверкой, включая зависимости. Для уже оставшихся копий после выхода из Play и сохранения изменений вызови `EditorUtility.UnloadUnusedAssetsImmediate()`, затем снимай новый baseline и повторяй Play. Массовое удаление ScriptableObject и `UnloadAllAssetBundles` для этой диагностики не нужны.

Проверка: прежние старты дали 28 и 20 предупреждений. После очистки, повторного чтения bundles с `Unload(true)` и нового Play — errors 0 / warnings 0, compilationFailed false (Console seq 668→669).
