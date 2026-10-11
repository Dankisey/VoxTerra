# План реворка кода CubePG

**Статус: R01, R02 и R04 реализованы и приняты пользователем 2026-10-09; R05 реализован и принят пользователем 2026-10-09; R06 (вариант А) реализован и принят 2026-10-09; R23 реализован и принят 2026-10-09. R29 (кодеки репликации из генератора исходников) закрыт 2026-10-10 на этапе 2; этап 3 (отпечаток схемы) отложен пользователем до R03. R25 закрыт 2026-10-10 (все четыре части). R28 закрыт 2026-10-10. R27, часть 1 закрыта 2026-10-11: контракты имён, чистка комментариев (около 11 800 → 7 000 строк), числа из комментариев, публичные переименования; остаток — ниже в R27. R21 реализован и принят пользователем 2026-10-11. R13 реализован и принят пользователем 2026-10-11. R14 реализован и принят пользователем 2026-10-11. R15 реализован и принят пользователем 2026-10-11. R26 реализован и принят пользователем 2026-10-11. Отдельный Windows-сервер проверен с двумя клиентами; варианты общего состояния host и состава серверного контента сохранены осознанно. Перед правками следующего пункта обсуждаем результат и риски.** Аудит 2026-10-09, исходный commit eb23c70213bf9b4baab9db9243e1ac0a851830ec. Рабочее дерево перед аудитом чистое. При аудите код, ассеты, настройки и принятые решения не изменялись.

## Главный вывод

Наибольшая цена изменений сосредоточена в ручных схемах prediction, нескольких источниках данных отображения, больших конвейерах локомоции и повторной композиции поведения игрока/моба. Есть и конкретные несовместимости: Editor-команды обращаются к удалённым полям инсталлера, а серверная ветка DI регистрирует клиентские объекты без их зависимостей.

Оснований переписывать весь проект или заменять Entitas/FishNet по этому аудиту нет. Нужны отдельные исправления контрактов и несколько последовательных разрезов. Перенос папок и повторный стилевой проход сами по себе эти проблемы не решат.

## Охват и границы доказательств

Проход охватывает всё дерево пользовательского C#, его сборки, тесты, шейдеры и общие части инструментов генерации. Для всех C# выполнены инвентаризация, проверка namespace/путей и поиск структурных сигналов; подозрительные участки и их потребители прочитаны подробно. Это широкий статический аудит, а не построчная экспертная проверка каждого из 1026 файлов.

| Область | C# без Generated | Физические строки |
|---|---:|---:|
| Shared | 534 | 46588 |
| Client | 238 | 28137 |
| Server | 27 | 2155 |
| EntryPoint | 7 | 753 |
| Editor | 32 | 3303 |
| Tests, включая RuntimeSupport | 188 | 51197 |
| **Всего** | **1026** | **132133** |

Также проверены 7 asmdef, структура 5 shader + 1 hlsl и повторение инфраструктуры в 7 Python-генераторах Tools/Vox и Tools/Blender. 128 файлов Generated и сторонние библиотеки исключены из оценки долга. Из стороннего кода рассматривалась только граница интеграции.

Unity 6000.3.22f1 подтверждена ProjectVersion.txt. Editor, Play Mode, компиляция, тесты, билд и профилирование в этом аудите не запускались. Приведённые проверки — критерии будущих задач; размеры файлов — сигнал для чтения, не доказательство плохого кода. Статический путь лишних выделений не означает доказанного превышения принятого бюджета M7.

Обозначения:

- **Факт** — непосредственно видимое дублирование, несовместимость или расхождение с правилом.
- **Риск** — правдоподобное последствие, не воспроизведённое в этом аудите.
- **Запах** — высокая цена сопровождения, без утверждения о функциональной ошибке.
- **P1** — сначала исправить/зафиксировать контракт; **P2** — существенное сопровождение; **P3** — локальное улучшение или работа по условию.
- Масштаб **S/M/L** — небольшой / средний / отдельный крупный этап. Это сравнительная оценка, без обещания срока.

В ссылках ниже пути идут от корня проекта, номера строк относятся к указанному commit.

## Очередь обсуждения

| Этап | Содержание | Пункты | Масштаб |
|---|---|---|---|
| A | Исправить устаревшие Editor-привязки и серверную композицию | R01–R02 | S–M |
| B | Зафиксировать защитные сценарии и завершить согласованный контекст боя | R04–R05 | M |
| C | Уточнить lifecycle сессии, порядок и владельца здоровья | R03, R06 | L |
| D | Одна схема состояния игрока, чтение отображения, тонкий мост и lifecycle сетевого представления | R07–R10 | L |
| E | Общая поза попадания; понятные расчёты AI, рулёжки и лазания | R11–R15 | M–L |
| F | Разрез шагателя и поз; общий исполнитель гуманоида | R17–R20 | L |
| G | Lifecycle вью, состав частей, локальные дубли репликации/мира/инструментов | R21–R23, R25–R26 | M |
| H | Расширяемость контента/поиска, папки, стиль и сверка документации | R16, R24, R27–R28 | M–L |

Это зависимости, а не предложение остановить M8 до выполнения всей таблицы. A и небольшой B полезны сразу. Перед конкретным содержанием M8 выбрать только те разрезы E/F/H, которые действительно понадобятся. R03 входит в M9 «Сессия и меню»: там меню и повторный вход становятся обычным сценарием. Генераторы кодеков, перестройка сборок и оптимизация стаи требуют отдельного решения или замера.

Выбор 2026-10-09: R02 остаётся умеренной задачей композиции и раздельного запуска. Миграция к схеме Minecraft отложена; R03/R05/R07–R10 не включаются целиком в R02. Порядок M8 не меняется.

Выбор 2026-10-09 после R06: вариант А — порядок по потребности, но все пункты сопровождения берутся в работу. Очередь: R23 (сделан) → R29 (сделан, этап 3 отложен до R03) → R25 (сделан) → R28 → R27, часть 1 → R21 → R13, R14 (с замером CPU/GC), R15, R26 → [план поз](plan-animation.md) (R17–R19) и затем R20, R22 → R11, R24 и решение по R12/R16 перед M8 → R27, часть 2 (папки) последним. Этап D (R07–R10) — до M10 (лут), R03 — в M9. Уточнение 2026-10-10 после разреза прежней «Меты и UI»: вехи перенумерованы, R27 разделён на контракты имён (сразу после R28) и перенос папок (после смысловых разрезов).

## Конкретные задачи

### R01. Editor-команды назначают настройки в удалённые поля

**P1 · S · реализован; автоматические проверки пройдены 2026-10-09.**

В исходном commit InstallerFieldAssigner.Assign искал поля настроек на GameplayInstaller. Живой Editor подтвердил отсутствие _cameraSettings/_combatCatalog на инсталлере и наличие этих полей в GameplayAssets. Та же несовместимость затрагивала _mobSettings, _mobVisualCatalog, _pathSearchSettings.

**Реализация:** [GameplayAssetsAssigner.cs](../../Assets/_Project/Code/Editor/Content/GameplayAssetsAssigner.cs) проверяет все целевые поля и типы до назначения ссылок корню. [CameraSettingsAssetMenu.cs](../../Assets/_Project/Code/Editor/Combat/CameraSettingsAssetMenu.cs), [CombatCatalogAssetMenu.cs](../../Assets/_Project/Code/Editor/Combat/CombatCatalogAssetMenu.cs) и [MobContentMenu.cs](../../Assets/_Project/Code/Editor/Mobs/MobContentMenu.cs) используют корень вместо сцены. Отдельная регистрация configs не вызывает Configure Addressables и не сохраняет сцены.

**Поведение:** новые команды — CubePG > Camera > Create or Link Settings и CubePG > Combat > Link Combat Catalog; старые Install M5 удалены. Подключение каталога не сбрасывает его баланс и прицеливание; создание отсутствующего каталога остаётся явной Rebuild Combat Content. Генератор мобов заранее проверяет внешние зависимости модели, поведения, лука и сетевого префаба.

**Проверка:** Unity 6000.3.22f1 скомпилировала код без ошибок; [GameplayAssetsAssignmentTests.cs](../../Assets/_Project/Code/Tests/Infrastructure/GameplayAssetsAssignmentTests.cs) — 3/3. Каждая команда запускалась повторно, в том числе с временной несохранённой сценой: она осталась изменённой, Gameplay — чистой, коллекция FishNet сохранила 2 уникальных префаба. Поочерёдное отсутствие GameplayAssets, CharacterAnimationSettings и CombatCatalog дало 3 ожидаемых отказа; контрольные суммы исходных ассетов после отказов совпали. GUID и авторские числа сохранены. Служебная ресериализация Mob.prefab, порядок визуальных записей и запись отсутствующих нулевых полей после успешных запусков восстановлены до исходного состояния; итоговые ассеты не изменены. Bootstrap загрузил GameplayAssets и Gameplay; listen-server: server/client Started = true, 12 сущностей, 1 игрок, ошибок Console нет. При генерации остаются прежние предупреждения имён мешей гоблина и deprecated API FishNet; Player build для Editor-команд не выполнялся.

### R02. Разделить клиентскую и серверную композицию

**P1 · M · реализован, автоматически проверен и принят пользователем 2026-10-09.**

**Выбор пользователя 2026-10-09:** три понятных блока состава — общий, серверный и клиентский. Сохраняются один NetworkManager и штатный FishNet host. Цель — собрать и запустить сервер отдельно от игры, затем проверять его с обычными клиентами.

**Исходная проблема:** GameplayInstaller вызывал BindInput/BindCamera и в UNITY_SERVER, хотя CombatContentState и CombatantViews в этой ветке не регистрировал. DesktopInputSource и FollowCamera требовали эти отсутствующие зависимости. Клиентские биндинги вынесены в ClientGameplayInstaller, исключённый в UNITY_SERVER; ввод H/J отделён от сетевого запуска.

**Реализация:** [GameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/GameplayInstaller.cs) вызывает [SharedGameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/SharedGameplayInstaller.cs), [ServerGameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/ServerGameplayInstaller.cs) и [ClientGameplayInstaller.cs](../../Assets/_Project/Code/EntryPoint/Installers/ClientGameplayInstaller.cs). Это C#-инсталлеры Zenject; сцена и её сериализованный GameplayInstaller не менялись. [NetworkStartup.cs](../../Assets/_Project/Code/EntryPoint/NetworkStartup.cs) выбирает автоматический режим после всех Initializable; [NetworkLauncher.cs](../../Assets/_Project/Code/EntryPoint/NetworkLauncher.cs) исполняет запрос; [NetworkDebugKeys.cs](../../Assets/_Project/Code/Client/Features/Input/NetworkDebugKeys.cs) читает H/J через общий INetworkLauncher. Клиент хоста ждёт серверного Started; Starting/Stopping блокируют повторный запуск.

**Граница трёх блоков:**

| Блок | Ответственность |
|---|---|
| Общий | Компоненты, общие расчёты server/replay, настройки, контракты сети и базовая генерация мира; без обращения к Client/Server |
| Серверный | Авторитетная симуляция 30 Гц, AI, спавн, история боя и отправка результатов; без камеры, desktop-ввода и UI |
| Клиентский | Ввод, зеркала серверных данных, prediction своего игрока, камера, отображение и UI |

EntryPoint собирает эти блоки и выбирает запуск. Папки Shared/Server/Client и их сборки уже существуют; первым изменением отделить состав зависимостей, а не переносить весь код. У каждого игрового состояния сохраняется один владелец. Настройки остаются ScriptableObject; сервер и replay используют прежний общий шаг.

**Порядок небольших этапов:**

1. **Композиция — принята пользователем.** Общий, серверный и клиентский модули установки зависимостей выделены. Input/Camera/UI и клиентский mesh sink подключаются только в desktop-составе; UNITY_SERVER получает NullChunkMeshSink. Сохранены состав ECS, одиночность мира и критичный порядок освобождения мира/Jobs; GameplayBootstrap зарегистрирован последним.
2. **Запуск — принят пользователем.** Выбор режима, исполнение сетевого запуска и клавиатура разделены. Desktop сохраняет H/J и аргументы host/connect; Dedicated Server запускает только сервер после подготовки контента и DI, аргументы клиентских режимов отклоняются. Автоматические проверки приведены ниже; фактическая UNITY_SERVER-сборка — этап 3.
3. **Приёмка отдельного сервера — принята пользователем.** Windows Dedicated Server запускается без игрового окна; два обычных Windows-клиента подключаются по адресу. Проверены handshake, игроки/моб, движение, получение здоровья и статусов, despawn и выход. Пользователь подтвердил ручную проверку сообщением «проверил, всё работает».

Для desktop-сборки допустимо заранее зарегистрировать обе роли ради выбора host/client; серверная симуляция исполняется только при запущенном сервере. Раздельные модули не создают две ECS/ChunkStore-копии внутри хоста. Выделенный сервер и отдельный клиент получают собственное изменяемое состояние естественно, в разных процессах.

**Риски и границы:** зависимости конфигов/префабов могут скрыто требовать Client; перестановка создания/Dispose меняет порядок событий и Jobs. Отдельно проверить фактический состав билда: условное отключение клиентских биндингов не исключает Client из сборок/контента. Сейчас EntryPoint ссылается на Client, а Client.asmdef не имеет ограничения UNITY_SERVER. Для чистой серверной поставки проверить asmdef, using/типовые ссылки, сцену, сетевые префабы и Addressables; не обещать исключение по одному успешному запуску. Глобальное дробление Shared на новые сборки остаётся отдельной архитектурной задачей.

Запуск сервера отдельным приложением входит в результат. Автоматический запуск фонового процесса из игры, новый транспорт, независимый серверный поток, устранение всех host-исключений и полный жизненный цикл переподключения R03 сюда не входят.

**Приёмка [авто]:** компиляция и релевантные тесты; фактический запуск Bootstrap в host/client/dedicated; серверный тик 30 Гц; dedicated без активной камеры, desktop-ввода и UI; два обычных клиента получают серверные результаты. Обычные и development-сборки сохраняют свои инструменты. Фиксировать состав сборок/контента, логи процессов и наблюдаемое состояние сущностей. **[глазами]:** управление, вид персонажей и эффектов на обоих клиентах — проверяет пользователь.

**Проверка этапа 1, 2026-10-09 [авто]:** Unity 6000.3.22f1 скомпилировала новые классы без ошибок; остались два предупреждения deprecated API FishNet. В изолированном Editor-контейнере установлен общий + серверный состав с NullChunkMeshSink: GameplayBootstrap.Initialize собрал полный ECS-граф, один WorldService/ChunkStore, один источник резидентности; биндингов камеры, desktop-ввода и зеркал нет, native-память освобождена. Это проверка графа зависимостей, не запуск dedicated-билда. EntityReplicationTests — 8/8, CombatTimeAxisTests — 5/5. Живой Bootstrap → Gameplay → штатный launcher/host: server/client Started = true, 30 Гц, 12 сущностей и 1 игрок; один мир, ChunkViewPool и два источника резидентности. Запуск и Stop Play — 0 runtime errors/warnings (Console cursor 13→20), Editor возвращён вне Play, сцена не dirty. Пользователь принял этап сообщением «работает, дальше»; отдельные процессы пока не проверены.

**Проверка этапа 2, 2026-10-09 [авто]:** компиляция без ошибок; NetworkLaunchArgumentsTests — 11/11 (приоритет аргументов, адрес по умолчанию, отказ клиентских режимов Dedicated Server). В живом контейнере NetworkStartup последний, порядок int.MaxValue. Desktop без аргументов оставил сеть выключенной; первый запрос host принят, немедленные повторные host/server/join отклонены: сервер Starting, клиент Stopped. Затем server/client Started = true, 30 Гц, 12 сущностей, 1 игрок; дальнейшие запросы также отклонены. В отдельном Play запуск только сервера дал server Started = true, client Started = false, 30 Гц, 0 игроков. Это desktop-состав в редакторе, не headless-билд. Оба запуска и Stop Play — 0 новых runtime errors/warnings (Console cursor 37→54); повторный host после финальной компиляции — те же результаты, 0 errors/warnings (63→70). Между прогонами CLI дал два timeout при повторной проверке; после готовности Editor тесты 11/11 и проверка серверного DI-графа прошли. Пользователь принял этап сообщением «всё работает».

**Этап 3, 2026-10-09 [авто]:** установлен Windows Dedicated Server-модуль Unity 6000.3.22f1. `PlayerBuild` получил отдельное меню Server с явным subtarget и проверкой BuildReport; обычное меню явно собирает Player. Реальный сервер выявил дополнительное внедрение в сценовый FollowCamera: Zenject обходит MonoBehaviour даже без клиентских биндингов. В UNITY_SERVER его Inject отключён, Awake выключает камеру, AudioListener и сам компонент. WindowsServer запущен с `-batchmode -nographics`: server=true, client=false, 30 Гц, 0 активных камер/мешей; нет биндингов камеры, ввода и зеркал. Два WindowsPlayer/D3D12 получили seed 12345 и подтверждение боевого контента; игроки NetworkId 1/10 видны обоим. Ввод W переместил игрока; сервер и владелец совпали, второй клиент получил позицию через сетевой Transform. Штатные DamageRequest/StatusApplyRequest дали HP 100→83 и Invisibility (ID 6, 1 stack, potency 1, expires tick 6065) во всех трёх процессах: HP владельцу через reconcile, зрителю через репликатор; статус обоим через репликатор. Клиентский F2 создал моба ID 11 у обоих. Выход первого убрал ID 1 у сервера и зрителя; после выхода второго осталось 0 соединений/игроков. Все три тестовых процесса завершились.

**Финальный контроль этапа 3 [авто]:** Server/Player меню дали Succeeded, 0 ошибок, 156/148 предупреждений (сторонние пакеты и отключённая Pipeline-диагностика; предупреждений `_Project` нет). Временные диагностические настройки/ассеты удалены; финальный сервер без диагностики повторно принял два клиента. NetworkLaunchArgumentsTests 11/11, EntityReplicationTests 8/8, CombatTimeAxisTests 5/5. Свежий Editor-host и финальный Windows-клиент: 30 Гц, 2 игрока, один мир у host; запуск и Stop Play — 0 новых managed errors/warnings (cursor 2798→2819). Editor возвращён в Player, вне Play, Bootstrap не dirty; сцена Gameplay совпадает с исходной. Служебный URP-компонент, автоматически появившийся при сборках, убран через Editor после подтверждения пользователя, что он сцену не менял.

**Граница проверки этапа 3:** проверены development-сборки Mono, не IL2CPP/Release. Диагностический прогон дал предупреждение Pipeline о правах файла и stripped IMGUI; в финальной поставке их нет. В native-журнале финального сервера остаются два `Built-in Resource Error` до Gameplay; финальный клиент один раз сообщил `Ran out of Graphics Ring Buffer space`. Причина этих native-сообщений и нулевые утечки памяти не подтверждены этим прогоном; ошибок игрового managed-кода не зарегистрировано. Client.dll и визуальные SO/ресурсы остаются в серверном контенте; запуск без отображения не означает их исключение. Финальные пути и команды — в [серверной документации](../../Documentation/server.html#boot). Баланс и длительности ассетов не менялись.

**Ручная приёмка, 2026-10-09:** пользователь подтвердил работу отдельного сервера и подключение клиентов. Одновременный запуск host дал ожидаемый отказ: `Builds/host.log` в 14:23:33 содержит Bind SocketException «только одно использование адреса сокета» и Server failed to start на порту 7770. Host сам запускает сервер; на одном адресе/порту используют либо dedicated + клиенты, либо host + клиенты. Изменение кода для этого сценария не требовалось.

### R03. Явный жизненный цикл сессии

**P1, основа M9 · L · факты сроков жизни, риск повторного подключения.**

WorldSeed после первого назначения держит прежний seed/terrain; другой seed лишь логируется, изменение terrain при том же seed игнорируется. Receiver не завершает мир при disconnect. CombatContentState сбрасывается при Dispose/ошибке, зеркало — по разрыву. Launcher позволяет снова подключиться из idle.

**Доказательства:** [WorldSeed.cs](../../Assets/_Project/Code/Shared/World/WorldSeed.cs):40–52; [WorldSeedReceiver.cs](../../Assets/_Project/Code/Client/Net/WorldSeedReceiver.cs):28–47; [CombatContentReceiver.cs](../../Assets/_Project/Code/Client/Net/CombatContentReceiver.cs):30–47; [ClientEntityMirror.cs](../../Assets/_Project/Code/Client/Net/ClientEntityMirror.cs):98.

**Сделать:** координатор фаз подключения/handshake/игры/выхода и владелец gameplay scope. В проверку входа включить отпечаток схемы репликации (отложенный этап 3 R29). Выход дожидается jobs, освобождает мир/зеркала/кэши и только потом разрешает новую сессию. Одного WorldSeed.Reset недостаточно.

**Приёмка:** reconnect к тому же серверу, другой seed, тот же seed с другим terrain, разрыв во время handshake, host start/stop/start; отсутствие оставшихся native allocations и состояния предыдущей сессии.

### R04. Завершить контекст боевого контента владельца

**P1 · S–M · реализован и принят пользователем 2026-10-09.**

В исходном API PlayerSimulationStep имел пять перегрузок Execute с постепенным добавлением dodge/katana/bow/abilities; основной вызов — 11 параметров. Та же связка шла через PlayerCombatActions и PlayerActionStarter.

**Доказательства:** [PlayerSimulationStep.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerSimulationStep.cs):16–78; [PlayerCombatActions.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerCombatActions.cs):65–113; [журнал согласованного прохода](code-style-rewrite.md).

**Реализация:** [PlayerCombatContent.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerCombatContent.cs) — readonly-структура со ссылками на dodge, оружие и слоты, фильтром цели и сроком хранения нажатия. State/input/body/world/movement settings остаются отдельными; контекст не хранит игровой state и не ищет сервисы. У Execute/AcceptInput/TryStartBufferedAction/Advance один явный вход вместо частичных перегрузок. BridgeCombatContent собирает актуальные слоты перед каждым шагом. Источники ScriptableObject, порядок боя и сетевой снимок сохранены.

**[авто], 2026-10-09:** компиляция без ошибок, 171/171 тестов в 15 затронутых классах. Сохранены replay/input/combo/charge/aimed-target и сценарии движения; добавлены нестандартное окно ввода по ClaimedTick, непрерывный боевой replay лука и старт новой способности после смены слота и её отката. Долг реализации закрыт.

**Сборки и запуск [авто], 2026-10-09:** Windows x64 Development Player и Dedicated Server — Succeeded, 0 ошибок; прежние предупреждения сборки — 148 и 156 соответственно. В Editor-host с новым обычным клиентом — два игрока, 30 Гц; зарегистрированы фазы катаны, рывок, Bow Draw → Release и старт способности со списанием заряда. После старта и остановки новых ошибок/предупреждений в Console нет. В этой проверке повторилось прежнее native-предупреждение Graphics Ring Buffer; его отдельное исправление и ограничения Vulkan — в [unity-editor.md](../pitfalls/unity-editor.md#graphics-ring-buffer-при-запуске-клиента).

**[глазами], 2026-10-09:** пользователь проверил игру и подтвердил «всё работает»; R04 принят.

### R05. Тестовые сборки различают unit и integration

**P1 как опора реворка · M · реализован и принят пользователем 2026-10-09.**

В исходном commit MovementTestWorld вручную повторял MovementFeature; MobTestScene и RangedMovementTests собирали свои порядки систем без лазания, плавания, линии огня, здоровья и полёта стрел. MobBehaviourDeterminismTests не менял порядок создания.

**Реализация:** порядок тика — таблица [SimulationFeatureOrder.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/SimulationFeatureOrder.cs) в Shared; GameplayBootstrap добавляет последней NetworkSyncFeature. [SimulationTestHost.cs](../../Assets/_Project/Code/Tests/Infrastructure/SimulationTestHost.cs) собирает в контейнере теста весь тик, тик без названных фич или только названные — всегда в боевом порядке — и удаляет GameObject редакторных DebugSystems. MovementTestWorld берёт только разрешения и движение, причём лениво; MobTestScene и RangedMovementTests — весь тик без MobSpawnFeature, с настоящей CombatHistory. Остальные ручные списки — unit-тесты одной фичи; их переводят только при правке.

**Изменённые ожидания, согласованы с пользователем 2026-10-09:** настоящий урон убивает игрока за 9 укусов волков и за ~350 тиков рядом с мышью, поэтому тесты очереди и памяти берут SpawnDurablePlayer; HitOnce шлёт обычный DamageRequest; ответный укус провоцирует обидчика по правилу дуэли; MobAimPoint появляется со второго тика натяжения, потому что старт атаки идёт после CombatActionFeature. На вид натяжения гоблина это не влияет.

**[авто], 2026-10-09:** компиляция без ошибок; полный EditMode 1941/1941, включая новый BackwardsCreationOrder_MatchesBitForBit: обратный порядок создания 6 волков с теми же NetworkId даёт побитово тот же 100-тиковый снимок позиций, решений, действий, стай и HP игрока. После прогонов активная сцена не dirty, лишних GameObject нет.

### R06. Владелец здоровья и порядок однотиковых запросов

**P1 · S–M · реализован узкий вариант А и принят пользователем 2026-10-09.**

В исходном commit ApplyDamageSystem обходил запросы в порядке создания сущностей и резал урон остатком HP: при двух смертельных ударах в тике добивание и вампиризм доставались запросу, созданному раньше. Штатные эмиттеры порядок держали, но обработчик от этого зависел.

**Выбор пользователя 2026-10-09:** вариант А — тесты нынешней семантики, стабильный ключ порядка, записанное владение стадиями. Единый ResolveHealthSystem (вариант Б) не делается; причина — [решения боя](../decisions/combat.md#владелец-здоровья).

**Реализация:** [ApplyDamageSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Health/Systems/ApplyDamageSystem.cs) сортирует запросы по EffectBatchId → TargetNetworkId → EffectId → DamageTypeId. EffectBatchId выдаёт один последовательный счётчик всем источникам, включая утопление, поэтому прежняя очередность выпуска сохранена. Вампиризм от порядка не зависит: прибавки положительны и режутся одним максимумом. Правило «здоровьем владеет HealthFeature как цепочка стадий» записано в entitas-systems.md, порядок списания — в combat.md.

**[авто], 2026-10-09:** [HealthResolutionTests.cs](../../Assets/_Project/Code/Tests/Combat/HealthResolutionTests.cs) гоняет настоящую HealthFeature через SimulationTestHost. До правки два смертельных удара в обратном порядке создания отдали весь остаток поздней пачке (вампир 50 вместо 55) — тест красный; после правки 7/7. Зафиксированы: добивание ранней пачкой при любом порядке создания, вампиризм только от списанного остатка, лечение после смертельного удара не поднимает, лечение и обычный удар складываются, погибший в тике источник не получает вампиризм, непрямой урон без источника убивает. Полный EditMode 1948/1948.

### R07. Одна проверяемая схема prediction/reconcile

**P2 · M–L · факт ручного повторения, риск пропуска нового поля.**

Состояние повторено в PlayerEntityStateCopier, PlayerReconcileSnapshot и его serializer: поля, mapping, сравнение, write/read. CombatActionState/ClimbState/GlideState повторяются внутри serializer отдельными списками. Round-trip тест уже есть; сломанная сериализация не заявляется.

**Доказательства:** [PlayerEntityStateCopier.cs](../../Assets/_Project/Code/Shared/Net/PlayerEntityStateCopier.cs):16, 62; [PlayerReconcileSnapshot.cs](../../Assets/_Project/Code/Shared/Net/PlayerReconcileSnapshot.cs); [PlayerReconcileSnapshotSerializer.cs](../../Assets/_Project/Code/Shared/Net/PlayerReconcileSnapshotSerializer.cs):11, 56, 101, 155–283.

**Сделать:** сгруппировать state по роли; snapshot оставить явным FishNet-адаптером; проверить покрытие mapping/compare/serialization одним описанием или тестом схемы. Генерация — отдельная альтернатива. PredictedStatusCount намеренно не равен полному буферу статусов, это различие сохранить.

**Приёмка:** entity → state → snapshot → bytes → state → entity; отличительные значения каждого поля, compare на изменение каждого поля; сохранён wire-порядок и поведение replay.

### R08. Единый источник данных отображения

**P2 · M · факт расхождения правила и реализации.**

CharacterView читает форму/внешность через PlayerNetworkBridge, где Body/Appearance возвращают SyncVar; MobView читает ECS. Предсказание владельца и зрительские данные выбираются в нескольких местах. Правило «вью читают компоненты» и запись о завершённом переносе внешности не совпадают с этим путём.

**Доказательства:** [CharacterView.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterView.cs):103–214, 532–545; [PlayerNetworkBridge.cs](../../Assets/_Project/Code/Shared/Net/PlayerNetworkBridge.cs):131, 149–155; [MobView.cs](../../Assets/_Project/Code/Client/Presentation/Mobs/MobView.cs):109–128, 263.

**Сделать:** узкий reader согласованного состояния одного кадра; компоненты — основной источник; один адаптер для owner prediction/remote mirror и явной готовности данных. Ранний spawn до готового зеркала требует политики ожидания/fallback. Не удалить SyncVar слепо: сначала найти всех потребителей и проверить bootstrap.

**Приёмка:** разный порядок формы/внешности/loadout, host/client/remote, reconcile во время позы, смена внешности и способностей; правильная ось времени чужого действия.

### R09. PlayerNetworkBridge оставляет транспорт и callbacks

**P2 · L · запах нескольких ролей.**

615 строк объединяют presentation API (75–325), связывание/SyncVar (334–443), prediction/reconcile (450–549), предсказанные снаряды и зеркало (553–612).

**Доказательство:** [PlayerNetworkBridge.cs](../../Assets/_Project/Code/Shared/Net/PlayerNetworkBridge.cs).

**Сделать после R04/R07/R08:** выделить адаптер исполнения prediction и состояние связывания; мост оставляет FishNet callback и необходимый transport state. Не размазывать callback между независимыми MonoBehaviour. Отдельно сверить общую инициализацию игрока в PlayerFactory/PredictedEntityCompleter: вынести совпадающие стартовые данные, сохранить разные authoritative/predicted обязанности.

**Приёмка:** owner/server/replay/remote/host, movement/aim/reconcile, свой снаряд ровно один раз, раннее связывание; после изменения сетевого компонента проверить ресериализованный prefab и билд.

### R10. Общий lifecycle сетевого представления

**P2 · M · факт дублирования; риск частичного spawn.**

PlayerFactory и MobFactory повторяют Instantiate → поиск bridge/replicator → registry → Spawn и обратный Despawn/Unregister/Destroy. Общего rollback при исключении между шагами нет.

**Доказательства:** [PlayerFactory.cs](../../Assets/_Project/Code/Server/Features/Players/PlayerFactory.cs):75–109; [MobFactory.cs](../../Assets/_Project/Code/Server/Features/Mobs/MobFactory.cs):57–87.

**Сделать:** небольшой сервис сетевого представления с владельцем регистрации/освобождения; доменные фабрики по-прежнему создают разные ECS-данные. Без общего CombatantFactory с флагами всех видов.

**Приёмка:** spawn/despawn/disconnect и остановка сцены для обоих видов; ошибка префаба не оставляет entity/Transform в реестре. Редкий MissingReferenceException уже находится в debts и здесь не объявляется новой воспроизведённой ошибкой.

### R11. Общая сборка позы попадания, явные политики истории

**P2 · M · факт повторения; разные fallback нельзя стирать.**

GameEntity → CombatHistoryPose → зоны повторяется в CombatTargetPicker, StrikeVolumeJudge, ProjectileTargetFinder, RecordCombatHistorySystem и AimedTargetFinder. BodyHitboxFinder уже есть, но Position/Rotation/Alive/Invulnerable собираются заново. Strict strike и общий targeting сознательно по-разному используют отсутствующую историю.

**Доказательства:** [CombatTargetPicker.cs](../../Assets/_Project/Code/Shared/Combat/CombatTargetPicker.cs):95–120; [StrikeVolumeJudge.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/CombatAction/StrikeVolumeJudge.cs):120–143; [ProjectileTargetFinder.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Projectile/ProjectileTargetFinder.cs):134–171.

**Сделать:** CombatPoseReader и общая геометрическая конверсия; RequiredPastPose/PastOrPresentPose — явные политики вызывающего. Не вводить общий изменяемый список зон для конкурентных читателей.

**Приёмка:** повёрнутая голова/торс, dead/missing-hitbox/missing-history, swimming/gliding; сравнение server и owner hit prediction, включая KatanaHitPredictionTests.

### R12. Разрез рулёжки моба

**P2 перед расширением движения · L · запах.**

SteerMobsAlongPathsSystem (564 строки) совмещает необходимость поиска, прогресс/прибытие, ground/flight follow, jump/takeoff, застревание и выбор скорости/высоты.

**Доказательство:** [SteerMobsAlongPathsSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/MobSteering/Systems/SteerMobsAlongPathsSystem.cs):77–258, 308–552.

**Сделать:** чистые расчёты политики запроса, сопровождения ground/flight пути и нужной скорости возвращают один результат намерения. Система сохраняет единственное применение Direction/MobArrived/MobSteering/Flight.TargetHeight. Не заводить ECS-компонент для каждого внутреннего условия.

**Приёмка:** MobSteering/BatFlightNavigation/RangedMovement/MobJump; углы, уступы, вертикаль, partial flight, отход спиной; глазами — прежнее движение.

### R13. Выбор памяти цели отдельно от применения решения

**P2 · M · запах смешанных ролей.**

DecideMobBehaviourSystem (423 строки) одновременно выбирает vision/attacker/pack/smell, фильтрует коллекцию нападавших, обрабатывает провокацию, собирает MobSituation и применяет цели/состояние. MobTargetMemory/MobChaseRange/MobProvocation уже решают часть общих вопросов.

**Доказательство:** [DecideMobBehaviourSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/MobBehaviour/Systems/DecideMobBehaviourSystem.cs):88–408.

**Сделать:** MobTargetSelector с явным источником памяти и reader MobSituation. Система остаётся владельцем target/state/goals. Личная провокация до полного лечения и обычный срок памяти стаи сохраняют разные правила.

**Приёмка:** priority/ties одного тика, attacker priority, stale alert после лечения, give-up/ignore, chase distance, hostility и pack memory.

**Результат, 2026-10-11, принят пользователем.** Выбор пользователя — селектор и читатель снимка. `MobTargetSelector` только читает и возвращает `MobTargetChoice` (оставить / забыть / запомнить, снять ли игнор); приоритет виден в `Choose`. `MobSituationReader` собирает `MobSituation`. `DecideMobBehaviourSystem` (148 строк вместо 408) остаётся единственным писателем `MobTarget`, `MobIgnoredTarget`, состояния и намерений. Удалён недостижимый в игре запасной путь `TryRememberLastAttacker` (`MobAttackedBy` без `MobAttackers` пишет только тест); три теста кладут удар в `MobAttackers`, как `NoticeMobAttackersSystem`. Порядок сравнений сохранён. [авто] EditMode 1971/1971. Замер `MobDecisionCostProbe` (`[Explicit]`, 40 волков, 12 в бою, 300 тиков, редактор): `DecideMobBehaviour` 0.0141–0.0152 мс до и 0.0145–0.0157 мс после — в пределах шума; прирост кучи 0–8 КБ за прогон, сборок мусора нет. Самое дорогое в ИИ — `AssignMobPacks`, 0.37–0.39 мс (вход для R14).

### R14. Стая: производный снимок участников

**P2 по сложности, P3 по оптимизации · M–L · факт повторных сканирований; бюджет не нарушен доказанно.**

AssignMobPacksSystem делает пары и межгрупповые пары, IndexOf/keeper searches; RegisterPackTargetsSystem многократно фильтрует общий список; AssignPackAttackPermissionsSystem повторно считает turns/members.

**Доказательства:** [AssignMobPacksSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/AssignMobPacksSystem.cs):58, 114–204; [RegisterPackTargetsSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/RegisterPackTargetsSystem.cs):57–124; [AssignPackAttackPermissionsSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Pack/Systems/AssignPackAttackPermissionsSystem.cs):164–308.

**Сделать:** локальный производный PackMembershipSnapshot из текущей ECS, участники по PackId/NetworkId, рассчитанные лимиты/занятые места. Владельцы состава/сигналов/очереди сохраняются. Spatial partitioning только после замера; snapshot не становится сервисным хранилищем игровой памяти.

**Приёмка:** split/merge в один тик, neutral intermediary, inherited cursor/memory, короткая незавершённая атака; сравнить M7 CPU/GC на том же сценарии.

**Результат, 2026-10-11, принят пользователем.** Выбор пользователя — вариант А, два шага. Шаг 1, `AssignMobPacksSystem`: у каждой группы список участников, проверка слияния перебирает пары только двух групп; индекс участника и хранитель прежнего номера — без `IndexOf` и повторных обходов; расстояние проверяется раньше `PackCompatibility` (сравнение видов с обходом состояний графа было основной ценой дальних пар). Шаг 2: `Pack/PackMembers` — участники стаи по `NetworkId`, собирается каждой системой из своей группы; `RegisterPackTargetsSystem` и `AssignPackAttackPermissionsSystem` больше не фильтруют общий список, занятые места в `Assign` считаются один раз и растут при выдаче. Владельцы компонентов прежние, хранилищем между тиками это не стало. Замер `MobDecisionCostProbe` (те же 40/12/300): `AssignMobPacks` 0.36–0.39 → 0.18 (списки групп) → 0.079–0.090 мс (расстояние первым); `RegisterPackTargets` 0.013 → 0.011–0.012 мс; `AssignPackAttackPermissions` 0.023 → 0.017 мс; средний тик пробы 0.93–0.98 → 0.64–0.65 мс; прирост кучи 0–8 КБ, сборок мусора нет. Свёртка итогового боя (позиции, стаи, состояния, цели, разрешения) `3311BDCE` совпала у кода до R13, после R13 и после R14. [авто] EditMode 1971/1971.

### R15. Лазание без мутаций внутри boolean-цепочки

**P2 · M · факт тяжёлой читаемости.**

PlayerClimbing.TryClimb смешивает input, stamina, геометрию углов и изменение climb. Четыре Try-вызова с ref climb в цепочке условий выбирают переход через порядок short circuit. У моба похожий mantle, но другая политика хватания.

**Доказательства:** [PlayerClimbing.cs](../../Assets/_Project/Code/Shared/Gameplay/PlayerSimulation/PlayerClimbing.cs):191–363, особенно 336–342; [ApplyMobClimbSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/Systems/ApplyMobClimbSystem.cs):123–193.

**Сделать:** явный ordered selector → ClimbTransitionChoice → применение перехода. Общая геометрия/перемещение там, где совпадает смысл; stamina/input игрока отдельно. Сначала сохранить точный порядок попыток.

**Приёмка:** ClimbCorners/PlayerClimbing/MobClimb/PlayerSwimming и регрессии [журнала локомоции](locomotion-debug-log.md).

**Результат, 2026-10-11, принят пользователем.** Выбор пользователя — вариант А и переименование по контракту. Все `ClimbCorners.Try*` и `LedgeMantle.TryStart` меняют `ClimbState` только при успехе, поэтому цепочка `&&`/`||` развёрнута в явный `TryStartWallTransition` (выгнутый угол → карниз вверх → срыв → карниз вниз) без смены поведения. `TryClimb` разбит на `ClimbWall` (отскок, стамина, верх, земля, шаг), `StepAlongWall` → `WallStep`, `HeldOnWall`, `StartedTransition`. `PlayerClimbing.TryMove` и `PlayerGliding.TryMove` при `false` тоже меняли состояние — теперь `Advance(…, out bool hasMovedBody)` возвращает состояние всегда. Моб не тронут: общие `WallFinder`/`LedgeMantle`/`ClimbTransition` он уже использует, хват по пути и только вертикаль — другая политика. Сверка: временная копия прежнего кода и 23 случайных прогона по 600 тиков на семи раскладках (углы обоих видов, карниз в один блок, глубокий карниз, уступ 2 и стена 3 блока, ступенчатая стена) совпали с новым кодом на каждом тике по всему `PlayerSimulationState`; пройдены лазание, Shifting, PassingOverhang, Slipping, Mantling из прыжка и у верха. Копия и сверка удалены. [авто] EditMode 1971/1971.

### R16. Три режима навигации и общее A*-ядро

**P2 по расширению · L · запах, не требование переписывать поиск.**

PathSearchJob (675 строк) ведёт ground/legacy-flight/surface-flight, local/surface fallback и разные budgets внутри общей структуры. unusedGround создаётся ради общей сигнатуры.

**Доказательство:** [PathSearchJob.cs](../../Assets/_Project/Code/Shared/Navigation/PathSearchJob.cs):62–383, 420–503; особенно 165–167.

**Сделать при необходимости нового режима:** тонкий Burst entry point, отдельные unmanaged подготовка/запись результата Ground/SurfaceFlight/LocalFlight и общее ядро open/nodes/relaxation. Managed Strategy/виртуальную dispatch в Burst не вводить.

**Приёмка:** прежние path/failure/visited результаты, лимиты поиска, Burst/safety checks и повтор замеров M7. Эвристика, offer-порядок и арифметика остаются прежними.

### R17. FootPlacement: роли вместо параллельных массивов

**Выполняется в [плане поз](plan-animation.md#э9-разрез-шагателя-r17) (Э9).**

**P2 · L · сильный запах, не доказанный баг.**

2007 строк соединяют состояние ног/поясов, выбор походки, очередь отрыва, старт/остановку, воздух/посадку, уступы, прогноз и ограничения. FootMotion/FootStepper/FootState/PairGroundProbe уже дают хорошие точки продолжения.

**Доказательство:** [FootPlacement.cs](../../Assets/_Project/Code/Client/Presentation/Characters/FootPlacement.cs):76–117, 280, 365–526, 561–909, 1069–1580, 1582–1804.

**Сделать отдельными шагами:** LegPairState вместо параллельных массивов; GaitStepScheduler; LedgeFootPlacement; FootPlacementConstraints. Фасад остаётся владельцем состояния и последовательности стадий.

**Приёмка:** FootPlacement/CreatureGait/WerewolfLegs/StepUpFootPlacement; сравнение траекторий и моментов отрыва на одинаковом входе. Глазами — стены/повороты/склоны/уступы. Числа, каденс и анатомические ограничения не менять в разрезе.

### R18. Общая инфраструктура снимка костей и разрез ClimbPose

**Выполняется в [плане поз](plan-animation.md#э2-кадр-позы-и-одна-запись-костей-r18) (Э2, Э8).**

**P2 · M–L · доказанный дубль + риск композиции.**

Climb/Swim/Glide/Stagger повторяют набор костей, local/world массивы, capture/restore и blend. CharacterClimbPose (1004 строки) дополнительно ведёт опоры, перехваты, стену, mantle и потолок. Восстановление и применение слоёв вручную имеют сложный порядок.

**Доказательства:** [CharacterClimbPose.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterClimbPose.cs):101–116, 193, 922–945; [CharacterSwimPose.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterSwimPose.cs):49–65, 329; [CharacterGlidePose.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterGlidePose.cs):36–52, 245; [CharacterStaggerPose.cs](../../Assets/_Project/Code/Client/Presentation/Combat/CharacterStaggerPose.cs):33–52, 145.

**Сделать:** композиционный BonePoseSnapshot; отдельно ClimbLimbPlacement/ClimbHoldMemory/MantlePosePlacer. Без универсальной наследуемой иерархии Pose. Полный BonePoseBuffer — отдельный архитектурный вариант ниже.

**Приёмка:** прежние pose tests и пересечение затухающих слоёв: вода → стена → mantle, glide → stagger, смерть/удаление во время перехода.

### R19. Общий кадровый исполнитель гуманоида

**Выполняется в [плане поз](plan-animation.md#э3-гоблин-на-общем-исполнителе-r19) (Э3).**

**P2 до нового вооружённого гуманоида · L · факт повторения последовательности.**

CharacterRigDriver.Drive и MobBowPose.Advance заново восстанавливают слои, ведут feet/body, ставят bow/hands/feet и накладывают climb/swim/stagger/head. MobBowPose принимает 13 параметров; постановка лука повторяет часть ActionPosePlacer.

**Доказательства:** [CharacterRigDriver.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterRigDriver.cs):81–154; [MobBowPose.cs](../../Assets/_Project/Code/Client/Presentation/Mobs/MobBowPose.cs):82–167, 332–380.

**Сделать после R18:** HumanoidPoseFrame и общий исполнитель с именованными стадиями; разные адаптеры данных и прицеливания игрока/моба. Сетевая внешность и видовой контент остаются отдельными.

**Приёмка:** GoblinPresentation/MobBowIdle/BowMotion/BowLaunchPitch/SwimPose; выпуск из видимой руки, голова/корпус при отходе, масштаб гоблина не применяется второй раз; глазами — игрок и гоблин.

### R20. Узкий CharacterView и владельцы его ресурсов

**P2 · M · запах; утечка планера не доказана.**

720 строк включают identity, изменяемые pose-объекты, внешний вид, weapon/grips/sheath, smoothing, feedback и планер. ApplyAppearance использует общий Destroy; пересборка внешности и полное закрытие отображения имеют разные задачи. GliderWing.Destroy отдельно не вызывается, но крыло является ребёнком Rig и может корректно уйти вместе с ним.

**Доказательство:** [CharacterView.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterView.cs):82–100, 487–563.

**Сделать:** CharacterAppearanceBinding, CharacterEquipment, CharacterActionPresentation владеют своей сборкой и Reset/Destroy; CharacterView оставляет identity/ICombatantView. Явно описать порядок уничтожения экземпляров и общих mesh/material.

**Приёмка:** смена внешности с раскрытым планером/вынутым оружием, despawn/respawn, выход из сцены с активными эффектами; нет ссылок на уничтоженные общие ресурсы.

### R21. Общее наблюдение spawn и удаление косметики

**P2 · M · доказанный дубль, поздняя инициализация — риск.**

CharacterViewRegistry/MobViewRegistry/ClientEntityMirror повторяют подписки OnSpawnedAdd/Remove/Clear. View registries не обходят уже появившиеся объекты в Initialize; SpawnedBridgeTracker такой обход уже делает. Health bars/Stagger stars повторяют сбор присутствующих и удаление исчезнувших вью.

**Доказательства:** [CharacterViewRegistry.cs](../../Assets/_Project/Code/Client/Presentation/Characters/CharacterViewRegistry.cs):73–155; [MobViewRegistry.cs](../../Assets/_Project/Code/Client/Presentation/Mobs/MobViewRegistry.cs):69–127; SpawnedBridgeTracker.cs:35–43 (удалён, заменён [SpawnedObjectTracker.cs](../../Assets/_Project/Code/Client/Net/SpawnedObjectTracker.cs)).

**Сделать:** переиспользовать композиционный tracker; CombatantViews даёт Added/Removed и lookup по NetworkId; малый учёт lifetime эффекта. Разные сборщики остаются отдельными. ObjectId допустим для инфраструктуры spawn, NetworkId обязателен для симуляции.

**Приёмка:** Initialize после spawn, повторный Dispose, clear/despawn/reconnect, активные stars/health/outline; экземпляры уходят до общих mesh/material.

**Результат, 2026-10-11, принят пользователем.** Выбор пользователя: общий трекер и событие `Removed`. `Client/Net/SpawnedObjectTracker<T>` подписывается на spawn, при `Start` обходит уже появившиеся объекты, хранит ObjectId → объект, уничтожает при despawn и разрыве и сообщает `Cleared`. На нём `CharacterViewRegistry`, `MobViewRegistry`, `ClientEntityMirror` и `ProjectilePresentationService`; `SpawnedBridgeTracker` и `ClientEntityRegistry` удалены. Реестры сообщают `Removed` перед уничтожением вью, `CombatantViews` пересылает его для бойцов; полоски, звёзды, память смерти и дорожки `ActionVisualPresentationService` удаляются по нему, покадровое сравнение `_present/_gone` убрано. Поиск по NetworkId оставлен линейным: номер приезжает после spawn, объектов единицы–десятки. Тесты подкладывают вью через `internal Add` (`Client/AssemblyAccess.cs`) вместо рефлексии; `SpawnedObjectTrackerTests` — despawn и разрыв. [авто] компиляция, EditMode 1971/1971. Обход при позднем `Start` тестом не покрыт: нужен живой `ClientManager.Objects`. Билд хост + клиент проверен пользователем: тела, полоски, звёзды, обводка и кубики смерти при despawn, разрыве и переподключении; в логах обоих процессов ошибок и исключений нет.

### R22. Явный состав частей вместо повторного обхода иерархии

**P3 по замеру · M · факт кадровых обходов; текущая производительность не признана плохой.**

BodyStatePainter каждый кадр ищет дочерние MeshRenderer ради поздней сборки/замены внешности. CombatantBodyStatePresentationService отдельно проходит FishNet Spawned; death/embedded-hit/outline получают набор частей разными способами.

**Доказательства:** [BodyStatePainter.cs](../../Assets/_Project/Code/Client/Presentation/Combat/BodyStatePainter.cs):44–61; [CombatantBodyStatePresentationService.cs](../../Assets/_Project/Code/Client/Presentation/Combat/CombatantBodyStatePresentationService.cs):64–86.

**Сделать, если окупается:** CombatantRenderParts с ревизией состава. Сборщики обновляют набор частей/оружия/зон, эффекты обновляют кэши по ревизии. Риск альтернативы — забытая регистрация нового renderer, поэтому нужны сценарии динамической сборки.

**Приёмка:** CPU/GC до/после на принятом сценарии M7; внешность/оружие/планер/смерть/первый кадр моба; ghost/outline охватывают правильные части.

### R23. Репликатор: skip без построения компонента

**P2 · S · реализован и принят пользователем 2026-10-09.**

В исходном commit ReplicatedChangeApplier для пропускаемого компонента своего персонажа создавал компонент из пула, разбирал поля отражением и выбрасывал его; проверка «пропускать ли» шла foreach по интерфейсу.

**Реализация:** каталог принимает только типы фиксированного размера, поэтому длина компонента в пакете постоянна. ReplicatedValueCodec хранит длину значения, ReplicatedComponentCodec — EncodedLength и Skip; ReplicationReader.Skip проверяет обрыв пакета той же ошибкой. Пропуск перешагивает байты без создания компонента; список пропусков — IReadOnlyList с перебором по номеру. Формат пакета не изменился.

**[авто], 2026-10-09:** счётчик GC.Alloc: пакет с двумя пропущенными компонентами своего персонажа давал 21 выделение (полное применение того же пакета зеркалу — 17), после правки — не больше одного (сам читатель). Новые тесты EntityReplicationTests: пропуск перед применяемым компонентом и буфером статусов, обрыв внутри пропускаемого значения, совпадение EncodedLength с записанными байтами для каждого реплицируемого компонента — 12/12; полный EditMode 1952/1952. Полное применение по-прежнему идёт через отражение и упаковку — это отдельный кандидат «Репликация через runtime reflection» ниже.

### R24. Расширяемость контента и источник баланса

**P2 перед новыми механиками · M–L · запах расширения, unknown-types сейчас отклоняются валидатором.**

Новый тип данных надо помнить в hash/validation/runtime/prediction. CombatContentHash — 653 строки с несколькими switch; defaults — 1098 строк констант, builders и зависимостей, CreateBaseline собирает весь стартовый контент, включая мобов.

**Доказательства:** [CombatContentHash.cs](../../Assets/_Project/Code/Shared/Combat/CombatContentHash.cs):152–594; [CombatEffectsValidator.cs](../../Assets/_Project/Code/Shared/Combat/CombatEffectsValidator.cs):79–137; [CombatEffectEmitter.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/CombatEffects/CombatEffectEmitter.cs):68–132; [CombatCatalogDefaults.cs](../../Assets/_Project/Code/Shared/Combat/CombatCatalogDefaults.cs):484–1095; [CombatContentBuilder.cs](../../Assets/_Project/Code/Editor/Combat/CombatContentBuilder.cs):106–119, 163–170.

**Сделать сначала:** coverage-test всех concrete SerializeReference типов для соответствующих операций; defaults разделить по Stats/Statuses/Weapons/Abilities/Creatures с одной сборкой зависимостей и ID. Затем обсуждать typed handlers по операции. Execute в data-классах запрещён.

**Отдельная цена принятого авторинга:** боевые ассеты производны от кода, а RemoveOrphans удаляет любые CombatDefinition под Combat, не вошедшие в defaults. Это мешает независимому расширению ассетами и может удалить вручную добавленное определение при Rebuild; запуск такого сценария не проверен. До новых авторских ассетов определить ownership генератора и preview изменений.

**Приёмка:** прежний combat hash, unknown-type rejection, catalog/reference tests; GUID и ручные визуальные ассеты сохраняются. Переименование SerializeReference-типа требует миграции, например MovedFrom, и проверки реальных ассетов.

### R25. Editor-инфраструктура и генераторы

**P3, защита разрушительной команды — P2 · S–M · доказанные дубли + локальные риски. Выбор пользователя 2026-10-10: все четыре части по очереди — защита от удаления, дубли Editor, разбор VOX, Python-генераторы.**

MobContentMenu/EntityReplicatorMenu повторяют reflection ресериализации FishNet — уже известный долг. LoadRequired/LoadOrCreate/EnsureFolder повторяются в MobContentMenu/WerewolfContentMenu/GoblinContentBuilder; общий SettingsAssetCreator лежит в Combat, хотя используется шире. Четыре Vox-генератора повторяют chunk/палитру/запись VOX; Blender-виды уже используют общий build_character_rig, это сохранять.

**Доказательства:** [MobContentMenu.cs](../../Assets/_Project/Code/Editor/Mobs/MobContentMenu.cs):138, 302–359; [EntityReplicatorMenu.cs](../../Assets/_Project/Code/Editor/Net/EntityReplicatorMenu.cs):64–89; [WerewolfContentMenu.cs](../../Assets/_Project/Code/Editor/Creatures/WerewolfContentMenu.cs):302–340; `SettingsAssetCreator.cs` (удалён в части 2); [build_character_parts.py](../../Tools/Vox/build_character_parts.py):62–85; [build_winged_parts.py](../../Tools/Vox/build_winged_parts.py):59–77.

**Сделать:** узкие ContentAssetStore/FishNetPrefabAuthoring и общий Vox writer, видовые геометрические рецепты отдельно. До записи проверять зависимости; preview/delete policy для генераторов с RemoveOrphans. Общие инструменты импортируются без побочного main.

**Локальный hardening:** VoxParser/VoxChunk считают границы через int-сложение/умножение без защиты overflow и не проверяют полный children-range в IsInside. Нужны bounded cursor/безопасная арифметика и malformed cases; падение от конкретного файла не воспроизводилось.

**Приёмка:** повторный запуск команд, те же GUID и VOX байты/геометрия; malformed input корректно отклонён; чужая изменённая сцена не сохраняется. Новый общий writer не меняет палитру, оси или pivots.

**Часть 1 — защита от удаления, 2026-10-10 [авто]:** выбран вариант «удалять только свои». `CombatContentWriter` (папка и путь каталога — параметры) ставит на каждый записанный ассет метку `CubePGGenerated` (`Editor/Content/GeneratedAssetLabel`); сирота с меткой удаляется, без метки — остаётся с предупреждением. Ручной ассет другого вида на пути нового определения останавливает запись до изменений; свой ассет, сменивший вид, пересоздаётся с предупреждением и списком ссылавшихся файлов (`GuidReferenceFinder`). Холостой прогон до правки: 43 ассета, все в дефолтах. `CombatContentWriterTests` 6/6 на временной папке. Настоящая пересборка: GUID прежние, метка на 43/43; в `.asset` поменялись только номера `rid` SerializeReference — прежний шум каждой пересборки, откатан, в коммит идут только `.meta`.

**Часть 2 — дубли Editor, 2026-10-10 [авто]:** `Editor/Content/ContentAssetStore` (`LoadRequired` с подсказкой, `LoadOrCreate`, рекурсивный `EnsureFolder`) заменил пять копий загрузки, четыре `EnsureFolder`, две `LoadOrCreate` и `SettingsAssetCreator` (удалён из `Editor/Combat`). `Editor/Net/FishNetPrefabAuthoring` — единственное отражение FishNet: ресериализация, запись в коллекцию префабов и проверка вызовов до записи; долг в debts закрыт. Повторный запуск Create Mob Content, Build Werewolf Content, Add Entity Replicator, Create or Link Camera Settings — без ошибок; изменения — прежний шум (порядок записей, нулевые поля, `_initializedTimestamp`), откатан. Найдено: с `3276cb05` `EntityReplicator` в `Player.prefab` не был записан в `NetworkBehaviours` (`_componentIndexCache: 255`); штатная команда записала его, отдельный коммит.

**Часть 3 — разбор VOX, 2026-10-10 [авто]:** сначала тесты: длина содержимого чанка `int.MaxValue` и длина детей `int.MaxValue` давали `IndexOutOfRangeException`, счётчик вокселей `0x40000001` (×4 переполнялось до 4) — `OutOfMemoryException`. Исправление: `VoxChunk.IsInside` считает конец в long и учитывает детей, проверка счётчика XYZI — в long, у `MAIN` проверяются длины и конец детей в long. `VoxParserTests` + меши — 20/20, все 33 файла `.vox` проекта разбираются.

**Часть 4 — Python-генераторы Vox, 2026-10-10 [авто]:** общий `Tools/Vox/vox_writer.py` (`chunk`, `palette_with`, `size_of`, `write_vox`) заменил четыре копии записи `.vox`; палитры и рецепты остались в видовых скриптах. У всех четырёх `if __name__ == "__main__"`: импорт больше не запускает генерацию. Скрипты `.meta` (`write_meta`) не объединены: у них разное форматирование пивота, и общий вариант изменил бы байты `.meta`. Проверка: запуск до и после правки из корня проекта — git видит изменения только в `.py`, все `.vox`, `.meta` и `WerewolfParts.json` побайтно прежние, вывод скриптов совпадает. R25 закрыт.

### R26. Малые общие расчёты мира и столкновений

**P3 · S–M · доказанный дубль, общий pipeline мира уже разделён удачно.**

AreNeighboursResident совпадает у meshing/path graph; очереди generation/meshing/graph имеют одинаковый budget/keptCount/RemoveRange каркас. Capsule overlaps/personal space повторяют часть vertical/XZ/fallback/voxel correction геометрии, но решают разные задачи.

**Доказательства:** [ChunkMeshingPipeline.cs](../../Assets/_Project/Code/Shared/World/Streaming/ChunkMeshingPipeline.cs):143–176, 262; [ChunkPathGraphPipeline.cs](../../Assets/_Project/Code/Shared/World/Streaming/ChunkPathGraphPipeline.cs):99–126, 202; [ResolveCapsuleOverlapsSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/Systems/ResolveCapsuleOverlapsSystem.cs):72–118; [SeparatePersonalSpacesSystem.cs](../../Assets/_Project/Code/Shared/Gameplay/Features/Movement/Systems/SeparatePersonalSpacesSystem.cs):75–105.

**Сделать:** один запрос готовности окружения и компактные BodySeparation/VoxelCorrection расчёты. Общий обработчик очереди только при совпадении её семантики. Не вводить универсальный task graph и не сливать физическое расталкивание с мягкой дистанцией.

**Приёмка:** 26 соседей/границы мира, abandoned jobs, смена центра при jobs, Store ownership/Dispose; прежние separation outcomes и NetworkId-порядок. Инвалидация при правках блоков остаётся долгом M13.

**Результат, 2026-10-11, принят пользователем.** Выбор пользователя — вариант А. `ChunkStore.AreNeighboursResident` — один вопрос у владельца резидентности для мешинга и графа путей. `Movement/BodySeparation` — две чистые формулы (`AreOverlappingVertically`, `DirectionApart`) для `ResolveCapsuleOverlapsSystem` и `SeparatePersonalSpacesSystem`. Перевод сдвига в скорость коррекции не объединён: у систем разный порядок арифметики, общий метод изменил бы результат в последних битах. Очереди генерации/мешинга/графа не обобщены: у них разный смысл шагов. [авто] EditMode 1971/1971; свёртка боя `MobDecisionCostProbe` прежняя (`3311BDCE`).

### R27. Папки, имена и локальный стиль

**P3 · M · namespace нарушений не найдено. Часть 1 (имена и комментарии) — сразу после R28; часть 2 (папки и компоненты движения) — после смысловых разрезов.**

**Часть 1. Имена — контракт (правило пользователя 2026-10-10, [code-style.md](../rules/code-style.md#имена-как-контракт)).** `Try*` без `bool` (найдено около 20: `MobView.TryAssemble`, `PlayerActionStarter.TryStart*`, `PlayerCombatActions.TrySwitchWeapon`, `SpawnWorldMobsSystem.TrySpawnGroup`, `FootPlacement.TryStart*Step`, `PlayerNetworkBridge.TryBecomePredicted` и др.) — переименовать по действительному поведению либо вернуть `bool`. Методы-действия, которые молча выходят без результата, найти чтением и привести имя или поведение к контракту. Затем по папкам убрать комментарии, пересказывающие имя, и длинные объяснения, которым место в decisions. Неименованные `&&` и `_camelCase` статических полей ниже — в той же части.

Вход, найденный при R28 (поиск по шаблону, список неполный). `Try*` без `bool`: SeparatePersonalSpacesSystem.TryMove, SpawnWorldMobsSystem.TrySpawnGroup, EmitZoneEnterEffectsSystem.TryGreetArrivals, EmitZoneStayEffectsSystem.TryFire, PlayerActionStarter.TryStart/TryStartDodge/Katana/Ability/Bow, PlayerCombatActions.TrySwitchWeapon/TryStartBufferedAction, AssetsLoader.TryReleaseOperation, PathStepRules.TryAddRise/Fall/Jump/TryAdd, ChunkMeshJob.TryEmitFace, PlayerNetworkBridge.TryBecomePredicted, PredictedProjectileBuilder.TryAddActionProjectile, ReplicatedEntityTracker.TryRemember, UpdraftStreakEmitter.TryEmitAround, MobView.TryAssemble, LocalPlayerCameraBinder.TryBindCamera, FootPlacement.TryStartTrailingLedgeStep/ScheduledSteps/StretchedStep. Действия, которые молча выходят: EmitGliderHitRepliesSystem.Emit, EmitParryRepliesSystem.Emit, FireActionInstructionsSystem.Fire, StaggerRules.Apply, ApplyDamageSystem.Apply, ParryGuard.EndGuard, SpawnRequestedProjectilesSystem.Spawn, StatusRemover.RemoveAt, RequestMobStatusesAndHealsSystem.RequestFullHeal, SyncedFieldWriter.WriteNetworkId/WriteAbilityLoadout, CombatStatusBuffer.RemoveAt, PlayerNetworkBridge.WriteLookForViewers, PathGraph.Remove (возможно, задуманная идемпотентность). Тест `BowMotionTests.Asset_BowHandMovesLeftWithoutMovingTheStringHand` назван по прошлой правке, а не по правилу. Каждый случай сначала прочитать: где пропуск — нормальный исход, менять имя; где это скрытая ошибка — поведение.

**Результат части 1, 2026-10-10.** Схема выбрана пользователем и записана в [code-style.md](../rules/code-style.md#имена-как-контракт). Около 30 методов переименованы по условию (`MoveIfFree`, `EmitFaceIfVisible`, `BecomePredictedIfOwnMirror`, `StaggerIfAlive`…). `bool TryX`: `PlayerActionStarter.TryStart*` и `PlayerCombatActions.TryStartBufferedAction` (`ref` состояния; шаг берёт bool вместо сравнения `ActionInstanceId`), `SpawnWorldMobsSystem.TrySpawnGroup` (`out` размера). Громкие ошибки: неизвестные снаряд, зона, действие, ответ парирования/планера, вид моба, пустой список эффектов — `LogError`; `RemoveAt` статусов и переполнение статов/гостей зоны — исключение. Исправлено: снаряд с неизвестным id больше не сдвигает номер предсказания; запрос ответа парирования без ответа не создаётся; длительность stagger 0 отвергает валидатор (`[Min(1)]`). Тест лука разделён на три по правилам. Чистка комментариев и вторая партия переименований сделаны 2026-10-11 (`ICombatantView.ExistsInScene`, `FootState.SwingProgress`, `TryContinueRelease`, `TryAddAttachment`, `IndexOfOpenWindowAt`, `CombatParryMessage.ParrierNetworkId`, `SendLastingCombatVisualsToNewPlayersSystem` и др.; `Advance` визуалов разделён на `void Advance` и `IsFinished`; мёртвый `CombatParty` удалён; пропущенная косметика пишет ошибку через `MissingVisualLog`). Остаток, найденный агентами: `CharacterHitReaction.TryGetFlash` меняет состояние; `CreatureDebugDriver.SpawnNextSpecies` убирает существо после последнего вида; `CombatDebugAuthority.SwapAbility` молча отбрасывает запрос в бою; `CharacterAssembler` молча пропускает неизвестную часть; `PathSearchSettings.ApplyForAuthoring` остался на других ассетах осознанно; имена `FootPlacement.LeftFoot/RightFoot` (это щиколотки), `CharacterProportions.LegReach/FootClearance` (доли высоты таза), `BowMotion.WithAimPitch` (наклон вылета), `PlayerNetworkBridge.TryGetFreshInput`, `NetworkLaunchArguments` (читает и выбирает режим).

Все проверенные namespace соответствуют путям; AssemblyAccess без namespace — допустимый assembly-attribute файл. Shared не имеет обратных ссылок на Client/Server. Проблема навигации — плоские большие папки и обычные расчётные классы в Systems, а не массово неправильные пути.

**Предложение:** Combat разделить по Definitions/Validation/Targeting/Geometry/Content; Net — Contracts/Serialization/Prediction/Bridges/Replication; Presentation — Rigs/Locomotion/Humanoids и Combat/{Actions,Weapons,Feedback,Projectiles,Death}; общую Editor-инфраструктуру — Content/Net. Feature-owned runtime-код остаётся в Features/<Name>. Не делать общую папку всех систем/компонентов.

**Точные локальные примеры:** AbilityAimPointFinder/AimedTargetFinder — обычные расчёты в Ability/Systems; CombatHitQuery содержит данные и большой геометрический фасад. Private static readonly TickMarker, VertexLayout, BipedPhases, TintId, ChoicesByBase и другие нарушают _camelCase. Примеры неназванных &&-условий есть в MobBowPose:151, PlayerSimulationStep:145, MobBehaviourDefaults:65.

**Компоненты движения в Common:** Velocity, Direction, JumpSpeed, Grounded и JumpSelfRequest лежат в CommonComponents, остальные данные движения — в MovementFeatureComponents. Перенести их в Movement; имена классов сохранить; затем Jenny, компиляция и правка using. Источник — пост о раскладке ECS-компонентов, принят 2026-10-09; порядок внутри файла — в [правиле компонентов](../rules/entitas-components.md#данные).

**Граница стилевого сканирования:** найдено 194 однострочных if с && по всем handwritten C#, включая тесты; это кандидаты, не 194 дефекта. Исключить условия с out/pattern variables и side effects из механического преобразования. Поиск var/Task/async void дал только комментарии и UniTaskCompletionSource.Task, без подтверждённых нарушений этих запретов.

**Приёмка:** перенос с .meta/GUID, namespace, asmdef, Jenny, SerializeReference migration, ассеты/префабы и ссылки обоих комплектов документации; локальное форматирование попутно, без повторной массовой переписи.

### R28. Сверить документированные решения с действующим кодом

**P2 по контрактам, P3 по комментариям · S–M · факты рассинхрона текста.**

Запись о внешности только через ECS расходится с CharacterView → bridge.Appearance. decisions/presentation обещает ghost-noise по модельной позиции, а CharacterGhost.hlsl/CharacterVertexColor используют экранные координаты. Часть world/comments всё ещё говорит «один мир на процесс», хотя решение уже «один store на мир»; world decisions также содержит старое «плавания пока нет». Есть исторические M5/M6/M7 формулировки в текущих runtime/menu.

**Доказательства:** [presentation decisions](../decisions/presentation.md):69; [CharacterGhost.hlsl](../../Assets/_Project/Art/Shaders/CharacterGhost.hlsl):12–30; [CharacterVertexColor.shader](../../Assets/_Project/Art/Shaders/CharacterVertexColor.shader):113, 206, 267; [world decisions](../decisions/world.md).

**Сделать:** по спорным контрактам установить фактическое намерение, затем исправить код или текст в правильной задаче; синхронизировать зеркала и тематический HTML. Не выбирать старую документированную версию поведения автоматически. Длинные межфичевые объяснения убрать из кода в решения, оставить локальное почему.

**Приёмка:** semantic сверка, agent/html checks; даты тестов не обновлять без прогона. Этот план не заменяет текущие правила и не утверждает новые решения.

**Результат 2026-10-10.** Решение о призраке исправлено под код (экранный шум); исключение «вью читает форму и внешность из моста» записано до R08; «один store на процесс» → «на мир» в коде и voxel-world; устаревшие «плавания нет» и «ИИ ещё не выбирает цели» убраны. По правилу «в коде нет истории» из комментариев 191 файла убраны даты, вехи и история; `CreateM5Baseline`/`ApplyM5BaselineForAuthoring` → `CreateBaseline`/`ApplyBaselineForAuthoring`, мёртвое `InputCommand.IsJumpRequested` удалено. Компиляция чистая, EditMode 1966/1966 (2026-10-10). Найденные нарушения контракта `Try*` и тихие действия — вход части 1 R27.

### R29. Кодеки репликации из генератора исходников

**P2 · M–L · выбор пользователя 2026-10-09: убрать рефлексию из репликатора генератором исходников Roslyn. Этапы 1 и 2 приняты 2026-10-10; этап 3 отложен пользователем 2026-10-10 до R03; перед каждым этапом — короткое обсуждение.**

Сейчас `ReplicatedCodecBuilder` на старте разбирает поля 25 компонентов `[Replicated]` отражением, а сервер каждый тик пишет изменившиеся компоненты через `FieldInfo.GetValue`. Каждое поле упаковывается, у структур вложенно, а буферы фиксированного размера проходят через `Marshal.AllocHGlobal`. Клиент так же читает компоненты чужих зеркал: замер R23 — 17 выделений на пакет из двух компонентов.

**Почему генератор исходников.** Так Unity генерирует сериализацию в Netcode for Entities. Код появляется при каждой компиляции сам: ручного шага и устаревшего файла нет, результат — обычный C#, совместимый с IL2CPP. IL-вплетание FishNet и плагин Jenny рассмотрены и отклонены — см. решение в `decisions/architecture.md`, которое пишется на этапе 1.

**Как устроено:**
- Исходник генератора — `Tools/ReplicationGenerator/` (проект .NET Standard 2.0, `Microsoft.CodeAnalysis.CSharp` 4.3.0 — **ровно 4.3**: другую версию Unity 6 молча не запустит).
- Сборка — `Tools/ReplicationGenerator/build.ps1` (`dotnet build -c Release`) копирует DLL в `Assets/_Project/Code/Shared/Net/Replication/Generator/`.
- У DLL в Unity метка `RoslynAnalyzer`, платформы сняты все, включая Editor и Standalone. DLL хранится в Git LFS (`*.dll lfs` уже настроено).
- Генератор работает только в компиляции сборки `_Project.Shared`; в остальных сборках ничего не создаёт.
- Для каждого класса с `[Replicated]` генерируется кодек с прямыми вызовами `ReplicationWriter`/`ReplicationReader` по полям в порядке объявления — как сейчас по `MetadataToken`.
- Номер компонента — константа `GameComponentsLookup.<Имя>`. Реестр «номер → кодек» генерируется одним файлом.
- Структура с приватными полями или буфером фиксированного размера (сейчас `CombatStatBuffer` и `CombatStatusBuffer`) обязана быть `partial`: генератор кладёт методы записи и чтения внутрь неё. Буфер копируется unsafe-указателем блоком тем же размером, что сейчас (`Marshal.SizeOf`). Unsafe в Shared разрешён.
- Неподдерживаемый тип поля, отсутствие `partial` или `[Unique]` вместе с `[Replicated]` — **ошибка компиляции** с путём поля (диагностики `CPGR001…`), а не исключение в рантайме.

**Этапы:**
1. **Генератор рядом со старым кодом.** Проект, скрипт сборки, DLL в Unity, генерация для всех 25 компонентов; рантайм по-прежнему использует рефлексию.
   - Тест: для каждого компонента с отличительными значениями полей байты нового и старого кодека совпадают, и чтение обратно даёт те же значения.
   - Записать побайтные эталоны пакетов в тестовые данные — они понадобятся после удаления старого кода.
   - Записать решение и согласие на зависимость в `decisions/architecture.md` (раздел «Библиотеки»).
2. **Переключение.** `ReplicatedComponentCatalog` берёт кодеки из сгенерированного реестра. `ReplicatedCodecBuilder`, `ReplicatedValueCodec` и `ReplicatedFieldCodec` удаляются.
   - Тест-сторож (рефлексия здесь — только в тесте): каждый тип `[Replicated]` из `GameComponentsLookup.componentTypes` есть в реестре, и наоборот.
   - Эталонные пакеты этапа 1 совпадают.
3. **Отпечаток схемы.** Генератор выдаёт хэш списка компонентов, полей и типов. Сервер передаёт его вместе с хэшем боевого контента; клиент с другим отпечатком отказывается входить с понятной причиной, а не разваливает пакет посреди игры. **Отложен пользователем 2026-10-10:** проверку разумно встроить в фазы подключения R03, где можно отказать до спавна (аутентификатор), а не в рассылку боевого хэша, которая может прийти позже первых пакетов репликации. Запись — [debts.md](debts.md#сеть-и-репликация).

**Этап 1, 2026-10-10 [авто]:** генератор — `Tools/ReplicationGenerator/Generator`, проверки диагностик — консольный `Tools/ReplicationGenerator/Checks` (выбор пользователя вместо xUnit), сборка и копирование — `build.ps1`. Проверки: правильный набор компилируется, длины совпадают с расчётом, каждая из CPGR001–CPGR009 срабатывает отдельно, вне Shared ничего не создаётся. В Unity 6000.3.22f1 компиляция без ошибок и без CS8785; 25 кодеков и `GeneratedReplicationCodecs` есть только в `_Project.Shared`. `ReplicatedComponentCodec` стал абстрактной базой, прежний кодек — `ReflectedComponentCodec`; каталог по-прежнему на отражении. `GeneratedReplicationCodecTests` 5/5: реестр совпадает с каталогом, байты всех 25 компонентов совпадают с отражением, чтение в «грязный» компонент перезаписывает все поля, запись и чтение всех компонентов — не больше одного выделения на круг (сам читатель). Эталоны 25 компонентов — `ReplicationRecordedBytes`. Полный EditMode 1957/1957. Буферы фиксированного размера из char генератор не принимает, хотя отражение принимало; таких полей нет. Player и Dedicated Server сборки не проверялись — это приёмка этапа 2.

**Этап 2, 2026-10-10 [авто]:** каталог берёт кодеки из `GeneratedReplicationCodecs`; `ReplicatedCodecBuilder`, `ReplicatedValueCodec`/`ReplicatedFieldCodec` и `ReflectedComponentCodec` удалены. Рантайм-проверка неподдерживаемых типов ушла вместе с тестом `UnsupportedFieldType_FailsWhenTheCatalogIsBuilt`: её делает CPGR001. `ReplicatedEntityTracker` перебирает номера без перечислителя интерфейса. Генератор получил CPGR010: компонент, которого ещё нет в `GameComponentsLookup`, пропускается с предупреждением, иначе новый `[Replicated]`-компонент замкнул бы круг с Jenny (Jenny читает собранную DLL). Тесты: сторож «каждый `[Replicated]` по отражению = реестр», эталоны 25 компонентов, круговое чтение в грязный компонент; применение пакета зеркалу и пропуск — не больше одного выделения на пакет (читатель), серверная запись изменений — 0 выделений. Полный EditMode 1956/1956. Player и Dedicated Server (Development, Mono) собраны; в обоих `_Project.Shared.dll` содержит реестр, `CubePG.ReplicationGenerator.dll` в билд не попала. Смоук: билд-хост + редактор-клиент через `TryJoin` — 12 зеркал, у игроков и мобов пришли HP, вид, фракция, капсула, хитбокс, статы, команда, оружие, действие и прицел гоблина; HP и фазы менялись между снимками, ошибок нет. Статусы видны как пустой буфер — наложить статус в смоуке было нечем; перенос буфера статусов покрывают `EntityReplicationTests`. По пути найдена грабля: сборка Dedicated Server оставляет редактор на подцели Server — [unity-editor.md](../pitfalls/unity-editor.md#после-сборки-сервера-редактор-остался-на-подцели-server). Ручная проверка пользователя (host + client, движение, волк, гоблин, статус): «проверил, всё работает».

**Нельзя:** менять формат пакета и порядок полей; использовать `System.Linq.Expressions` или `Reflection.Emit`; копировать целые структуры блоком (padding портит побайтное «то же значение — ничего не шлём»); генерировать в сборках кроме Shared; править сгенерированный код руками.

**Ожидаемые проблемы:**

| Симптом | Причина | Что делать |
|---|---|---|
| Генератор не срабатывает, в реестре пусто | Версия `Microsoft.CodeAnalysis` не 4.3, нет метки `RoslynAnalyzer` или не сняты платформы | Проверить .meta DLL и версию пакета; тест-сторож этапа 2 падает сразу |
| Предупреждение CS8785 в консоли | Исключение внутри генератора — он ничего не создал | Чинить генератор, а не обходить проверку |
| Новая сборка генератора не подхватилась | Unity держит старый анализатор | Сначала проверить, что Shared действительно пересобрана: [unity-editor.md](../pitfalls/unity-editor.md#время-сборки-shared-не-доказывает-работу-нового-генератора); затем reimport DLL или перезапуск редактора |
| Побайтное сравнение расходится на буфере | Размер блока не совпал с `Marshal.SizeOf` | Брать размер из `sizeof` структуры буфера, как сейчас |
| IDE не видит сгенерированные типы | Анализатор не попал в csproj VSCode | Перегенерировать проекты (Unity → Preferences → External Tools) |
| `build.ps1` падает с ParserError на русском тексте | Windows PowerShell 5.1 читает UTF-8 без BOM как ANSI | Держать скрипт в ASCII, как остальные `Tools/*.ps1` |

**Приёмка [авто]:**
- компиляция без предупреждений генератора;
- побайтные эталоны;
- тест-сторож;
- `EntityReplicationTests` и полный EditMode;
- счётчик GC.Alloc: запись изменившихся компонентов на сервере и применение пакета зеркалу — без выделений на поле (допустим только читатель пакета);
- Player и Dedicated Server сборки собираются;
- хост и отдельный клиент видят друг друга, мобов, урон и статусы.

**[глазами]** нечего: поведение игры не меняется.

## Кандидаты на пересмотр принятых решений

Здесь альтернативы для обсуждения, а не согласованные миграции. Новые библиотеки не предполагаются. Если вариант меняет обязательное ограничение, сначала отдельно меняется решение/правило с пользователем.

| Решение | Что даёт сейчас / наблюдаемая цена | Альтернатива: плюсы и минусы | Когда выбирать |
|---|---|---|---|
| Shared объединяет модель, мосты и загрузчики | Мало asmdef, простой Jenny; Shared.asmdef ссылается на FishNet/Zenject/Addressables, поэтому компилятор не охраняет внутреннюю чистоту simulation | Сначала архитектурный test запрещённых зависимостей по папкам. Затем Model/Simulation + adapters: более сильные границы и headless-состав; цена — Jenny/ref cycles, миграция namespaces и сборок | Guard полезен сейчас; разделение сборок при росте/реальной задаче исключения адаптеров |
| Репликация через runtime reflection | Заменена генератором исходников 2026-10-10 (R29, этап 2). Один [Replicated] для нового поля; GetValue/SetValue, boxing и AllocHGlobal fixed buffers в hot path | Прямые генерируемые codecs: быстрее, проверяемый schema; цена — ещё генератор/диагностика. Малый шаг — schema fingerprint handshake. Stable wire IDs нужны только для поддержки разных версий | После CPU/GC замера, IL2CPP/stripping проблемы или требования несовпадающих билдов |
| uint/ushort без типовых обёрток | Просто для ECS/сериализаторов; имена не предотвращают смешение tick/NetworkId/ObjectId на уровне компилятора | Ограниченные NetworkId/SimulationTick на внешних API плюс явные conversions: защита границы; цена — mapping/serializer/hash. Полные обёртки всего проекта дороже | Новый доказанный баг смешения или регулярно дорогие reviews; нынешний выбор автоматически не отменять |
| Прямая запись Transform и capture/restore каждого pose-слоя | Просто авторить/проверять геометрию; дубли snapshots и скрытая зависимость порядка | BonePoseBuffer: одна основа → ordered layers → одна запись костей, легче пересечения; цена — world/local/fitted torso миграция и риск поменять принятый вид | Сначала R18; полный буфер при сложных перекрывающихся позах M8 |
| Отдельные игрок/гуманоид-моб | Сохраняет разные networking/appearance/aim; общий рисунок поз исправляется дважды | Общий pose executor + adapters: локальные исправления и новые humanoids; цена — нужно явно выразить особенности camera aim/server aim | До следующего вооружённого гуманоида; не унифицировать все сетевые данные |
| Один PathSearchJob для нескольких режимов | Общие A*/pool/budget; mode-ветки и лишнее состояние | Специализированные unmanaged режимы + общее ядро: проще изменять режим; цена — Burst специализация и риск копирования A* | Новый режим или фактическая трудность сопровождения; текущий A* сохранять |
| Ручные switch для боевых типов | Прозрачный dispatch, configs остаются данными; расширение требует нескольких правок | Typed handlers/descriptor registry + coverage tests: локализует поддержку; цена — косвенность/инфраструктура и необходимость явного порядка | Coverage tests сначала; registry при серии новых механизмов |
| Все снаряды действия выпускаются в один тик | Простые prediction keys/ordinal/dedup; многотиковый канал/серия не выражаются данными | Ordinal инструкции и срабатывания в ключе: больше контента без новых specials; цена — протокол/подтверждения/reconcile | Только при конкретном действии, которому модель тесна. Validator сейчас ограничение проверяет, существующий builder не признан багом |
| Баланс в коде, SO производны | Воспроизводимый baseline и review чисел; defaults растёт, ручной ассет может исчезнуть при Rebuild | Вариант 1: code recipes по роли + список owned assets/preview. Вариант 2: SO — source of truth, code только fixtures/seed: проще авторинг, но нужны сильные validation/export/version checks | Для ближайшего реворка вариант 1 дешевле; вариант 2 при регулярном авторинге пользователем |
| Один mutating owner каждого состояния | Явное владение; текущие Health/Movement pipeline естественно имеют последовательных писателей | Единый orchestrator с чистыми стадиями соблюдает правило, но может стать новым god-классом. Вариант — ownership по роли/фазе с документированными переходами: меньше централизации, слабее локальная гарантия | Сначала R06 и карта писателей. Ослабление правила отдельно согласовывать, не прятать в рефакторинг |
| Покадровый поиск renderers | Любой поздний ребёнок автоматически участвует; повторные обходы, разные наборы для эффектов | Parts revision: один явный состав и кэши; цена — обязанность регистрации каждого сборщика | По CPU замеру либо с ростом динамического снаряжения |

## Что сохранять и чего не раздувать

Сохранить server authority/30 Гц, единый PlayerSimulationStep для server/replay, разделение движения/попадания/TypicalBox, процедурную анимацию, общую CreatureRigDefinition/Binder/View, клиентское состояние ног, component replication и отдельные события боя. Возможные пересмотры границ не требуют смены этого основания.

В исследованной симуляции не найдено подтверждённых UnityEngine.Random/System.Random, игрового Time.deltaTime, R3 или прямого FishNet API. Кадровое deltaTime и экспоненциальное сглаживание в presentation разрешены; не превращать их в ложные нарушения детерминизма генерации. Малые Mathematics type drawers и видовые геометрические рецепты не нужно обобщать только ради одинаковых двух строк.

WorldService уже разделён на pipelines; Randomness небольшой и последовательный; Input соответствует принятому разрезу MouseLook/DesktopKeyBindings/DesktopInputSource. Не вводить универсальный event bus, service locator, базовый Controller, фабрику всех бойцов с десятками флагов или managed Strategy внутри Burst.

Общий HLSL расчёт освещения opaque/water допустимо выделить попутно, если трогается освещение; разные blend/depth/cull очереди сохраняются. Масштаб отдельного архитектурного эпика для этого не оправдан.

## Известные долги — не новые находки

[debts.md](debts.md) остаётся источником открытого остатка: ранние заряды, начало parry-window, projectile child key, hit/land events, IL2CPP fixed buffers, reflection ресериализации, Velocity traffic, CombatDebugAuthority, Transform registry symptom, chunk hash fallback, nav graph остаток, mob breath, camp persistence, CDN и прочие ранее записанные темы.

Этот план не закрывает их и не переносит сроки M13/M14/M15 самовольно. Небольшие связанные проверки можно включить в соответствующую задачу; новый объём и изменения поведения оформлять отдельно. Противоречие сроков инстансов остаётся вопросом границы MVP.

## Как выполнять принятый этап

Каждая задача должна закончиться отдельно проверяемым результатом и иметь небольшой diff. Сначала описать сохраняемый контракт, найти внешние вызовы/сериализацию и подобрать необходимые regression cases. Для арифметики/локомоции сохранить порядок вычислений и сравнить выходы до/после; исправление бага не смешивать с переносом методов.

Изменение компонентов: compilation → Jenny → compilation; Generated руками не трогать. Изменение SerializeReference, namespaces и Unity-типов: миграция ассетов/.meta плюс проверки реального контента. Изменение сетевого prefab/контракта: ресериализация и билд, одного Editor недостаточно.

**[авто] после реализации:** compile, релевантные существующие и необходимые regression tests; integration smoke после композиционных правок; client/headless builds по затронутому контракту; одинаковый сценарий CPU/GC для оптимизации. Не повторять широкие проверки без новых изменений/рисков.

**[глазами] требует проверки пользователя:** рисунок шага/стен/склонов, переходы climb/swim/glide/stagger, поза игрока/гоблина, ощущение камеры/управления. Для коротких окон и длинных ожиданий применяются временные тестовые значения с записью «обычно → для теста»; восстановить их до commit после приёмки.

Вместе с каждой реализованной архитектурной задачей обновлять правила/решения только по их роли, обе документационные копии и тематические страницы Documentation. Вехи закрывает пользователь. R01, R02, R04, R05 и R06 приняты; остальные пункты обсуждаются перед реализацией.
