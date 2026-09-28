# Переписывание кода под стиль пользователя

Рабочий журнал задачи, растянутой на несколько сессий. Читать целиком перед продолжением.
Правила стиля — в `.claude/rules/code-style.md`; здесь то, как идёт работа, где остановились
и что пользователь говорил по ходу.

## Зачем и откуда стиль

Пользователь попросил переписать скрипты проекта «по максимуму под свой стиль» — и оформление,
и раскладку по классам. Образцы — его репозитории на GitHub (`Dankisey`): главный Cube-out,
затем Minesweeper (вынос логики из Unity), MagicGame (только раскладка ответственности — вынос
там перемудрён), Roblox-проекты на Lua (только распределение ответственности). Джем-репозиторий
пуст. Клонировать заново: `git clone --depth 1 https://github.com/Dankisey/<имя>.git` в scratchpad.

## Что пользователь сказал по ходу (дословный смысл)

- **Код читается как подробный английский текст** и обходится без комментариев или с минимумом
  в неочевидных местах. Отсюда мелкие классы с одной ролью и говорящие имена.
- **Главное — понимание процесса человеком**; лишняя переменная ради понятного имени — не проблема.
- **Закрывающая скобка многострочного вызова/сигнатуры — на своей строке**: направляющая IDE
  от `return` должна чем-то закрываться.
- **Класс, который действует, — исполнитель**: `Validator`, а не `Validation`.
- Константы — `UPPER_SNAKE_CASE` (как в проекте, а не как в его старом коде).
- `_field` + `Prop => _field` — не правило, так он писал до `[field: SerializeField]`; насильно
  не переделывать.
- Суффикс `Controller` из Roblox не переносить — там он делил клиент и сервер.
- Бутстрап с фазами из Roblox не образец — специфика Lua.
- Комментарии: «почему» лучше в `decisions.md`, но если в коде работает лучше — оставлять в коде.
  Моя практика: локальное «почему» (Alt+R, протухшие нажатия) — в коде, в две-три строки;
  межфичевое — в `decisions.md`.
- События — по текущему правилу проекта (над полями), не по его старому коду.

## Как выглядит результат — образец

До (`DesktopInputSource`, 235 строк, три дела, вложенные вызовы в аргументах):

```csharp
return new InputCommand(tick, ReadMoveAxis(), _yaw, _pitch, IsJumpHeld(), ReadHeldButtons(),
    pressedButtons, _combatCamera.Zoom, _nextRequestId, 0u, _combatCamera.Position);
```

После — три класса (`MouseLook`, `DesktopKeyBindings`, `DesktopInputSource`) и:

```csharp
Keyboard keyboard = Keyboard.current;
float2 moveAxis = DesktopKeyBindings.ReadMoveAxis(keyboard);
bool isJumpHeld = DesktopKeyBindings.IsJumpHeld(keyboard);
PlayerInputButtons heldButtons = DesktopKeyBindings.ReadHeldButtons(keyboard, Mouse.current);

return new InputCommand(
    tick,
    moveAxis,
    _look.Yaw,
    _look.Pitch,
    isJumpHeld,
    heldButtons,
    pressedButtons,
    _combatCamera.Zoom,
    _nextRequestId,
    cameraPosition: _combatCamera.Position
);
```

Пользователь это видел и одобрил («да, в целом оно»), замечание было только про скобку.
Другие хорошие образцы из переписанного: `CombatActionStateMachine` → фасад над
`CombatInputBufferFiller` / `CombatActionStarter` / `CombatActionAdvancer`;
`PlayerSimulationStep.Execute` → фазы `StoppedDead` / `StartCombatAction` / `MoveBody`;
`CombatEffectEmitter` → `switch` по типу эффекта.

## Как работаю

1. Читаю папку целиком, переписываю файлами (`Write`) или правками через Python-скрипт в файле.
   **Heredoc с Python в Bash-инструменте падает на кавычках** — скрипт писать в файл и запускать.
2. `bash .claude/tools/verify.sh` — перекомпиляция в открытом редакторе и все edit-mode тесты.
   Новые `.cs` Unity подхватывает сам. Сломанная компиляция печатает ошибки.
3. После правок композиции (инсталлер, фабрики, бутстрап) — `bash .claude/tools/smoke.sh`:
   Play, хост, ждёт мир и игрока, печатает ошибки консоли, выходит из Play.
4. Проверяю упоминания переименованного в `Documentation/`, `CLAUDE.md`/`AGENTS.md`,
   `.claude/docs` и `.codex/docs` — правлю в той же задаче.
5. Скобки многострочных вызовов проверяет `python .claude/tools/closing-parens.py --dry "Assets/_Project/Code/**/*.cs"`
   (без `--dry` правит сам; пять мест в `Generated/` — вывод Jenny, их не трогать).
6. Коммит на пачку: `Rewrite <что> in the new code style`, без соавтора, прямо в `main`.

## Правила безопасности переписывания

- **Поведение не меняется.** Порядок арифметики в формулах симуляции не трогать. Найденный баг —
  не чинить молча, а описать пользователю и записать в `debts.md`.
- **Порядок вызовов с побочными эффектами сохранять** (пример: `_history.TryAcceptAction` в катане
  зовётся только после проверки удара — перестановка изменила бы историю).
- **Публичный API, который зовут тесты, сохранять** — при разбиении класса оставлять фасад.
  Перед разбиением: `grep -rhoE "Имя\.\w+" --include=*.cs . | sort | uniq -c`.
- **Компоненты Entitas** — только комментарии; смена полей требует Jenny (`entitas-components.md`).
- Мёртвый код удаляю, но называю в отчёте.
- Ловушки компилятора, на которые наступил: `bool has = x != null && Try(out var y)` — `y` потом
  не считается присвоенным (CS0165), пиши условие прямо в `if`; внутри `Features.*` имя
  `CombatMode` конфликтует с namespace — алиас `CombatModeRules`; `System.Object` против
  `UnityEngine.Object` — алиас `Object = UnityEngine.Object`.

## Сделано (коммиты с `ec304ba`)

Client: Input, Net, World, камера (`CameraKick`, `CombatCameraTransition`), UI (F3, F8, прицел).
Server целиком. EntryPoint целиком (инсталлер разбит по смыслу, порядки — константами).
Editor целиком (vox-парсер разбит). **Shared целиком**: EntitasCore, Infrastructure, Diagnostics,
все фичи Gameplay, PlayerSimulation, Combat (валидатор каталога разбит на семь, `CombatContentHash`
отдал байты `CombatContentHashWriter`), Net (`PlayerNetworkBridge` 1375 → 834 строки, роли ушли
в `BridgeCombatContent`, `PlayerEntityStateCopier`, `SyncedFieldWriter`, `PredictedEntityCompleter`,
`PredictedProjectileBuilder`), World (`WorldService` 789 → ~200 строк, фасад над восемью классами
в `Streaming/`), Characters. Валидаторы переименованы в исполнителей: `CombatCatalogValidator`,
`CharacterCatalogValidator`, `CreatureRigValidator`.

**Client/Presentation/Combat** (2026-09-28): один тип на файл; общий код вынесен —
`SeededFraction` (хэш-дробь, была в `AreaMesh` и `SparkBurst`), `CubeMeshBuilder` (кубик, был
в `AreaMesh` и `SparkMesh`), `SpawnedBridgeTracker` (подписка на мосты, была в сервисах снарядов
и зон); из сервиса попаданий выделены `KatanaHitPredictor` и `DamageNumber`, из сервиса искр —
`ParryDeduplicator`. `ActionClips` → `ActionMotionFinder` (`TryFindMotion`/`TryFindStrike`/
`TryFindBowMotion`), `WeaponVisualCatalogValidation` → `WeaponVisualCatalogValidator`.
«Может ли игрок ранить игрока» по полям моста сведено к `PlayerInteraction.CanPlayerDamagePlayer`.
Удалены неиспользуемые перегрузки `WeaponAssembly.SetState`/`TryGetGuard` и конструктор
`WeaponVisual` с флагом стойки; цепочки конструкторов поз свёрнуты в один с необязательными
параметрами.

**Client/Presentation/Creatures** (2026-09-28): `CreatureSpeciesValidation` → `CreatureSpeciesValidator`;
ноги арматуры считает одна `CreatureLegLayout.LegsOf` (`LegCountOf` удалён); длинные методы позера,
раскладки ног и отладочного водителя разбиты на именованные шаги.

**Client/Presentation/Characters** (2026-09-28): из `CharacterView` выделены `CharacterHitReaction` и
`ActionPoseSampler`; из `CharacterRigDriver` — `ActionPosePlacer` и `BoneBlender` (семь копий «вес ≥ 1 —
точно, иначе Lerp/Slerp»); из `FootPlacement` — `FootState`/`FootMode`, `FootMotion` (одна стопа) и
`PairGroundProbe` (опора пояса), а 18 параметров `TryStartStep` свёрнуты в контекст кадра `StepFrame`.
`Arc`/`Eased` удара и лука сведены в `MotionCurve`, дубль `BonePlacement.Apply` в `CharacterAssembler`
убран, `YawOf` шагателя заменён на `MovementStep.YawOf` (тот же код). Перегрузки `BodyMotion.Update`,
`StrikeSample`, `StrikeMotion.BodyPenetration` свёрнуты в один метод с необязательными параметрами.
Арифметика шагателя и вторичного движения не тронута: только переезд и имена.

**Tests** (2026-09-28): имена уже были правилами фразой — не менялись. Закрывающие скобки многострочных
вызовов и сигнатур перенесены на свою строку скриптом — 239 мест в тестах и в коде, который прошлые
проходы пропустили; `Generated/` не тронут. 18 счётчиков `i` названы по смыслу. XML-комментарии тестов
объясняют, почему проверка устроена так, и оставлены.

Пользователь проверил в игре только ввод. Остальное — компиляция и edit-mode тесты (на 2026-09-28 — 549/549)
и smoke-прогон.

## Очередь

Пуста: переписывание закончено 2026-09-28. Следующее — отложенная до конца переписывания задача
«типы вместо чисел» из `debts.md`; она трогает компоненты, сериализаторы и хэш контента и ждёт
решения пользователя.

Находки, отложенные при переписывании Shared, — в `debts.md` (выход из Play и `ChunkMeshJob`,
догон стрелы, проверки контента, мелочи рантайма, отложенные переименования).

## Как делить работу между агентами

Проверено 2026-09-27 на Shared: восемь агентов параллельно, каждый владеет своими папками.
Держится на трёх правилах брифа: правит только свой набор; внешний API, сериализуемые поля
и компоненты Entitas не трогает, а переименования, задевающие чужие папки, **предлагает в отчёте**;
не запускает `verify.sh`/`smoke.sh` — редактор один, компиляцию и тесты гоняет координатор после
всех. Координатор затем одним проходом делает межпапочные переименования, документацию и `debts.md`.
Прошло с первой компиляции. Отчёт агента читать критически: один назвал приватные методы `CheckX`,
которые правило стиля запрещает.

## Открытые вопросы к пользователю

- **Дым не спасает от катаны** (вывод по коду, не проверен) — описан в `debts.md`. Ждёт решения:
  чинить сразу или сначала проверить вдвоём.
- **Проверка в игре** переписанного боя: связка катаны, рывок, лук, способности, смерть,
  парирование — пользователь отложил.

## Решения по улучшению подхода (2026-09-27)

Пункты 1, 3, 4, 5, 6, 7 вписаны в `code-style.md` (разделы «Код читается как текст» и «Тесты»).
Пункт 4 делать по ходу: `PlayerSimulationStep.Execute` и `TryStartBufferedAction` перевести
на объект-контекст боевого содержимого владельца, тесты переписать вместе с ними — пользователь:
«тесты вообще не аргумент». Пункт 2 (типы вместо чисел) отложен до конца переписывания, запись
в `debts.md`.
