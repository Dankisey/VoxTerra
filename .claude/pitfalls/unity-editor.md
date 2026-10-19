# Unity CLI и живой редактор

Перед долгой работой прочитай файл; напоминание — хук unity command. Codex вызывает CLI по установленному skill unity-cli; примеры ниже показывают редакторскую операцию. Проверяй результат, не success/true.

## Graphics Ring Buffer при запуске клиента

2026-10-09, Unity 6000.3.22f1, Windows x64 Development Mono: при Editor-host и отдельном клиенте появлялось `Ran out of Graphics Ring Buffer space`. Это кольцо передачи команд в `GfxDeviceClient`, а не `QualitySettings.asyncUploadBufferSize` и не признак исчерпания VRAM. Оно общее для графических API: в пробной Vulkan-сборке предупреждение тоже воспроизвелось.

Штатный размер в проверенном UnityPlayer — 16777216 байт (16 МиБ). 32 МиБ убрали предупреждение у уже запущенного хоста, но при старте нового хоста и клиента его оказалось недостаточно. `gfx-ring-buffer-size=67108864` (64 МиБ) в output `boot.config` прошёл этот сценарий; возвращение штатного размера ранее воспроизвело предупреждение. `GraphicsRingBufferBuild` добавляет ключ после Windows x64 Player-сборок, включая Build Profiles, сохраняя остальные строки; Dedicated Server пропускает. Ключ не имеет публичного PlayerSettings API: после обновления Unity повторять проверку native-лога на реальном клиенте.

Проверка финального исправления 2026-10-09: сборка клиента — Succeeded, 0 ошибок, 5 прежних предупреждений Pipeline/FishNet; output содержит ровно один ключ 67108864, повторный callback не меняет файл. Два старта нового Editor-host с клиентом при 64 МиБ дали 0 предупреждений кольца, подключение двух игроков и тик 30 Гц; финальный запуск использовал обычное разрешение игры. После Stop Play новых ошибок Console нет; серверная сборка не содержит ключа.

## DBufferClear не поддерживается на Vulkan

2026-10-09, Unity 6000.3.22f1 / URP 17.3: `DBufferClear shader is not supported on this GPU` при запуске Windows Player оказался следствием stripping. В PC Renderer нет Decal Renderer Feature; URP удаляет все MRT-варианты DBufferClear, но сохраняет ссылку на него в `UniversalRendererResources`. В build log Vulkan имел 0 внутренних программ. Это не доказывало несовместимость видеокарты.

`DBufferClearShaderVariants` запрещает scriptable stripping только для `Hidden/Universal Render Pipeline/DBufferClear`. Его `active` совпадает с условием штатного URP stripper (`UniversalRenderPipeline.asset != null`): без других активных strippers разрешение удаления остальных шейдеров само удалило бы их варианты. Ссылка на ресурс остаётся штатной; попытка обнулить её неустойчива из-за `ResourcePath`/автоперезагрузки Unity. Общий stripping не отключён, пакеты и Renderer Features не изменены.

Проверка: новый build log содержит 1 Vulkan-программу DBufferClear; свежая Windows Player-сборка — Succeeded, 0 ошибок, 5 прежних предупреждений Pipeline/FishNet. После перезапуска Editor реально использует Vulkan. Editor-host принял обычный Vulkan-клиент и затем клиент того же билда с `-force-d3d11`; в обоих случаях 2 игрока, 30 Гц, 0 сообщений DBufferClear/Graphics Ring Buffer. После Stop Play Console — 0 ошибок и предупреждений. После обновления URP повторить проверку; workaround удалить, когда штатная сборка сохраняет нужные программы или исключает ресурс.

## Сравнение графических API

Проверка 2026-10-09, Unity 6000.3.22f1: отдельный Player, одинаковая сборка/камера/мир, видимое окно в фокусе, VSync 0, несколько повторов в разном порядке. Сначала дождаться завершения генерации и меширования, затем прогреть полный обзор; измеряемые кадры должны иметь 0 generation/mesh jobs. Закрыть Editor и лишние игровые процессы, отдельно измерять загруженный мир и streaming.

FishNet `NetworkManager.UpdateFramerate` устанавливает `Application.targetFrameRate = 500` после старта транспорта. Присваивание −1 в Awake оказалось слишком ранним: для сравнения запаса снимают лимит после готовности сети только в тестовом процессе. Постоянные настройки/баланс не меняются.

`Start-Process -WindowStyle Hidden` в этой проверке дал чёрный скриншот и нулевые render counters при работающей симуляции и enabled Camera. Та же сборка с обычным видимым окном отрисовала мир, счётчики стали ненулевыми. Скрытые прогоны исключены: перед принятием цифр нужны контрольный кадр, фокус и наблюдаемая отрисовка.

Интервалы `Stopwatch` между LateUpdate показывают частоту игрового цикла; средний `FrameTiming.cpuFrameTime` использован как отдельная проверка среднего. P99 — порог, в который укладывается 99% этих интервалов, а не замер отображения/ввода. GPU-время FrameTimingManager в этом прогоне содержало значения порядка 1e13 мс: такие данные исключены из выводов, `IsFeatureEnabled = true` не подтверждает их пригодность. Установленный NVIDIA PresentMon 1.9.12728.0 завершил короткую пробу с exit 1 без CSV; права системы ради замера не менялись.

Итоговые цифры и граница сценария — [architecture.md](../decisions/architecture.md#графический-api-windows). Временный драйвер камеры и записи удалить после отдельной тестовой сборки; Frame Timing Stats восстановить, обычный билд не заменять инструментированной сборкой.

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

## Восстановление target сцены после PreviewScene обрушило следующий запуск тестов

2026-10-13: `GetTargetSceneForNewGameObjects` после `ClearTargetSceneForNewGameObjects` возвращает активную сцену, а не пустой Scene. Восстановление этого fallback через `SetTargetSceneForNewGameObjects(previous)` закрепило временную сцену TestRunner; после её закрытия следующий прогон упал до тестов в `UnityScene::AddRootToScene` → `CreateBootstrapSceneTask.NewScene`.

В `finally` очищай target, если прежняя цель была активной сценой; восстанавливай лишь другую действительную загруженную цель вложенного scope. Объекты по-прежнему создаются сразу в PreviewScene. Проверка — смена активной пустой сцены после scope и повторный запуск тестов. Внутри TestRunner нельзя создать Additive-сцену при несохранённой Untitled, а PreviewScene нельзя сделать активной; проверку переключения выполняй отдельно, без сохранения сцены тестов.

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

## Время сборки Shared не доказывает работу нового генератора

После замены DLL генератора (`Tools/ReplicationGenerator/build.ps1`) Unity пересобрала Shared: `Library/Bee/artifacts/*.dag/_Project.Shared.dll` стала новее DLL генератора. А `Library/ScriptAssemblies/_Project.Shared.dll` осталась прежней: новая сборка отличалась только заголовком, и Unity её не скопировала. Свежесть компиляции проверяй по Bee-артефакту; поведение генератора — его консольной проверкой и тестами репликации.

## Временные объекты оказались сохранены в сцене

В диагностическом цикле после SaveAssets временный объект попал в .unity, отдельного SaveScene не вызывали. **Не выводи из этого универсальную гарантию API**; проверяй диск после редакторских сохранений. Удали временные объекты, SaveScene, `rg '<имя>' <сцена>.unity`. ClearSceneDirtiness (internal/reflection) снимает флаг, не чинит сохранённый файл.

## Тесты ждут Save Gameplay после eval-диагностики

2026-10-07: модальный Save Gameplay остановил `SaveModifiedSceneTask`; main-thread timeout пришёл при Pipeline Ready и процессе Responding. Ручной вызов NUnit-фикстуры через eval обходит изоляцию Test Runner: SetUp в parry-cosmetic-red создаёт обычные GameObjects в активной сцене; goblin-preview переносит тело через AddSingleGO в Preview Scene только после сборки. DestroyImmediate не гарантирует снятия dirty. Изменение флага до/после не измерялось, поэтому конкретный источник диалога не установлен; после Save проверены чистый Git diff Gameplay и четыре штатных корня.

Создавай диагностику сразу в Preview Scene/с HideAndDontSave либо фиксируй `scene.isDirty` до и после. Перенос в preview и очистка в finally сами по себе не доказывают изоляцию. Не устраняй модалку общим SaveAssets/SaveScene: сначала проверь изменения в памяти, сохраняй только согласованный авторинг.

2026-10-11: подтверждён источник — eval с `Object.Instantiate` префабов игрока и гоблина в активной сцене и сразу `DestroyImmediate`: следующий `run_tests` дважды ждал Save (Bootstrap), после «Don't Save» сцена чистая (`scene.isDirty == false`). Замеры на префабах — только в `EditorSceneManager.NewPreviewScene()`.

## Capture_scene_view записал файл в Assets

save_path использует authoring root Assets: запрос F:/UnityProjects/CubePG/.claude/otherFiles/probe.png дал Assets/.claude/otherFiles/probe.png; путь вне проекта отвергается. Смотри savedPath, затем убери временный файл. Папки с точкой Unity игнорирует, но файл на диске остаётся.

## Внешняя правка открытой .unity остановила команды

Main thread operation timed out after 5000ms при status=ready: диалог The open scene(s) have been modified externally. Ready относится к bridge. По PID Unity перечисли окна/прочитай диалог. Reload выбрасывает несохранённое и читает диск; Don't reload сохраняет память, диск может затереться следующим SaveScene.

Поля открытой сцены меняй через eval/set_serialized_field. YAML — при закрытом редакторе.

## После сборки сервера редактор остался на подцели Server

`_Project/Build Windows Dedicated Server` переключает `EditorUserBuildSettings.standaloneBuildSubtarget` на Server и не возвращает. Редактор компилируется с `UNITY_SERVER`: в Play нет клиентского состава (ClientEntityMirror, ввод, камера), `TryJoin` возвращает false, зеркала не создаются. Проверка — `-define:UNITY_SERVER` в `Library/Bee/artifacts/1900b0aE.dag/_Project.EntryPoint.rsp`. Исправление — подцель Player через eval и `CompilationPipeline.RequestScriptCompilation()`; `recompile` при этом отвечает up_to_date.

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

## После сборки сервера игра в редакторе не стартует

2026-10-17: Play mode грузил сцену без ошибок, но H/J ничего не делали — в контейнере сцены не было клиентских привязок. `BuildPipeline.BuildPlayer` с подцелью Server оставляет редактор на `standaloneBuildSubtarget = Server`, а с ним действует `UNITY_SERVER`, и `GameplayInstaller` пропускает `ClientGameplayInstaller`. Исправление: `PlayerBuild` возвращает прежнюю подцель в `finally` и запрашивает пересборку скриптов. Проверка: `EditorUserBuildSettings.standaloneBuildSubtarget` == Player после сборки сервера. Собирать только через `PlayerBuild` (меню `_Project > Build Windows Dedicated Server` или `PlayerBuild.BuildWindowsServer()` в `eval_file --detach`): прямой `BuildPipeline.BuildPlayer` из своего скрипта подцель не возвращает — 2026-10-18 так снова сломался Play.

## Сборка «Succeeded» с проваленной проверкой каталога

2026-10-18: в отчёте сборки было `Exception InvalidOperationException: Combat catalog validation failed`, а итог — Succeeded. Unity прерывает сборку из `IPreprocessBuildWithReport` только по `BuildFailedException`; другое исключение он пишет в отчёт и собирает дальше. `CombatCatalogBuildCheck` переводит отказ валидатора в `BuildFailedException`. Новые проверки перед сборкой — так же. Смотри в отчёте `errors`, а не только `result`.
