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
5. Коммит на пачку: `Rewrite <что> in the new code style`, без соавтора, прямо в `main`.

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
Editor целиком (vox-парсер разбит). Shared: EntitasCore, Infrastructure, Diagnostics,
Gameplay/Movement, PlayerSimulation, CombatAction, Ability, CombatEffects, Health, Melee.

Пользователь проверил в игре только ввод. Остальное — компиляция и 485/485 edit-mode тестов,
EntryPoint ещё и smoke-прогоном.

## Очередь

1. Shared/Gameplay: Projectile, Stats, Status, Zone, SimulationTick, CombatMode, Dodge.
2. Shared/Combat (~5.6 тыс. строк), Shared/Net (~2.9), Shared/World (~2.9), Shared/Characters (~1.3).
3. Client/Presentation: Combat (~4), Creatures (~1.2), Characters (~8.3 — самое большое, шагатель:
   перед правкой читать `locomotion-debug-log.md`).
4. Tests — последними и только оформление; имена тестов как правила фразой.

## Открытые вопросы к пользователю

- **Дым не спасает от катаны** (вывод по коду, не проверен) — описан в `debts.md`. Ждёт решения:
  чинить сразу или сначала проверить вдвоём.
- **Список улучшений подхода** из разговора 2026-09-27 — что из него идёт в правила,
  см. раздел ниже, когда будет решено.
- **Проверка в игре** переписанного боя: связка катаны, рывок, лук, способности, смерть,
  парирование — пользователь отложил.

## Предложения по улучшению подхода (обсуждаются)

1. Одно правило — одна функция: заметил вторую реализацию того же вопроса — своди к первой;
   перед новой проверкой ищи существующую.
2. Типы вместо голых чисел (`NetworkId`, `Tick`, `AbilityId`) — отдельная задача, трогает сеть.
3. Тест как правило фразой; нашёл дыру — сначала тест, который её показывает, потом починка.
4. Вместо цепочек перегрузок — один метод с объектом-контекстом.
5. Проверки на границах, а не в каждой системе — с оговоркой, что цель может умереть внутри тика.
6. Ранний выход с причиной (enum отказа) — там, где причину спрашивает отладка.
7. Длина и вложенность метода как сигнал, что внутри вторая роль.
