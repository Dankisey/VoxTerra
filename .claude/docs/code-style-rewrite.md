# Стилевое переписывание

**Закончено 2026-09-28; очередь пуста.** Правила результата — `.claude/rules/code-style.md`. Этот журнал хранит согласованные образцы, границу изменений и проверки прохода.

## Источник и одобренный образец

Репозитории пользователя `Dankisey`: Cube-out — основной образец; Minesweeper — вынос логики из Unity; MagicGame и Roblox — только распределение ответственности, без их специфичных приёмов. Джем-репозиторий пуст. Повторное получение в scratchpad:

```
git clone --depth 1 https://github.com/Dankisey/<имя>.git
```

Код должен читаться как подробный английский текст: одна роль на класс, имена промежуточных вычислений, минимум комментариев. Исполнитель — `Validator`, а не `Validation`; многострочный вызов закрывается отдельной строкой.

Пользователь одобрил разделение ввода на `MouseLook`, `DesktopKeyBindings` и `DesktopInputSource`:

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

Не переносить из старых образцов: `Controller` из Roblox, фазовый Lua-бутстрап, старую раскладку событий. `_field` + `Prop => _field` не является обязательным шаблоном. Константы — `UPPER_SNAKE_CASE`; локальное «почему» допустимо в коде, межфичевое решение — в `decisions.md`.

## Граница переписывания

- Поведение, порядок арифметики и побочных вызовов сохраняются. Например, `_history.TryAcceptAction` вызывается только после проверки удара.
- Найденный баг — отдельная задача или запись в `debts.md`, без скрытого исправления.
- Внешние вызовы искать до разбиения (`rg -n 'Имя\.' Assets/_Project/Code`). Сохранить фасад либо обновить потребителей и тесты вместе; тесты не запрещают улучшение API.
- Поля Entitas не менять в стилевом проходе; их изменение — отдельная правка с Jenny. Мёртвый код удалять с указанием в отчёте.
- Переименования искать также в `Documentation/` и обоих комплектах агентской документации.
- Проверки компиляции/тестов запускает один координатор; управление Editor — по инструкциям своего агента. После композиционных правок проверяется запуск хоста с миром и игроком.

## Что переписано

Коммиты начиная с `ec304ba`, завершение 2026-09-28:

| Область | Результат |
|---|---|
| Client | Input, Net, World, камера, F3/F8/прицел |
| Server / EntryPoint | Полный проход; инсталлер по ролям, порядки константами |
| Editor | Полный проход; vox-парсер разделён |
| Shared | EntitasCore, Infrastructure, Diagnostics, Gameplay, PlayerSimulation, Combat, Net, World, Characters |
| Client/Presentation/Combat | Один тип на файл; общие меши/хэш/подписка, hit predictor, damage number, deduplication |
| Client/Presentation/Creatures | Имена валидаторов, единая раскладка ног, именованные шаги позера/водителя |
| Client/Presentation/Characters | Реакция на урон, выбор/постановка поз, смешивание костей, состояние/движение стопы и опора пояса |
| Tests | Скобки в 239 местах, 18 счётчиков названы по смыслу; XML о причинах проверок сохранён |

Ключевые разрезы прохода: `CombatCatalogValidator` — семь проверяющих классов; запись хэша — `CombatContentHashWriter`; `PlayerNetworkBridge` **1375 → 834 строки**; `WorldService` **789 → около 200 строк** и восемь классов `Streaming/`. Это размеры на момент прохода, не текущая статистика.

В Presentation вынесены `SeededFraction`, `CubeMeshBuilder`, `SpawnedBridgeTracker`, `KatanaHitPredictor`, `DamageNumber`, `ParryDeduplicator`, `CharacterHitReaction`, `ActionPoseSampler`, `ActionPosePlacer`, `BoneBlender`, `FootState`/`FootMode`, `FootMotion`, `PairGroundProbe`, `StepFrame`, `MotionCurve`. Убраны дубли `BonePlacement` и расчёта yaw, неиспользуемые перегрузки/конструкторы, `LegCountOf`; валидаторы получили имена исполнителей.

Арифметика шагателя и вторичного движения не менялась. `Generated/` не редактировался.

## Проверки и приёмка

- **[авто], 2026-09-28:** компиляция, **549/549** edit-mode тестов и smoke-прогон.
- **[глазами] на закрытии прохода:** пользователь проверил ввод; отдельную итоговую проверку боя отложил (катана, рывок, лук, способности, смерть, парирование).
- **Последующая КП1 M7, 2026-09-29:** приняты катана, лук, рывок, способности, парирование и камера после выделения общей машины. Отдельное подтверждение проверки смерти в стилевом журнале не записано.

Старый вопрос «дым не спасает от катаны» больше не является открытым: текущая проверка — `MeleeFeatureTests.SmokeInvulnerability_BlocksKatanaHit`. Результат нового прогона здесь не заявляется.

«Типы вместо чисел» отклонены пользователем: достаточно точных имён; причина — в тематических решениях об архитектуре. Именованные `With...` и объект-контекст параметров вошли в правило стиля.

**Попутная правка, согласована 2026-09-27:** собрать боевой контент владельца в контекст для `PlayerSimulationStep.Execute`/`PlayerCombatActions.TryStartBufferedAction`, обновляя тесты вместе. Группировка ещё не завершена: текущий вызов передаёт отдельные `dodge`, `katana`, `bow`, `abilities`, `aimTargets`.

## Вспомогательные команды прохода

Скрипты прежнего прохода лежат в `.claude/tools/`; это общие файлы, две копии не поддерживаются:

```
bash .claude/tools/verify.sh
bash .claude/tools/smoke.sh
python .claude/tools/closing-parens.py --dry "Assets/_Project/Code/**/*.cs"
```

`verify.sh` перекомпилирует и запускает edit-mode тесты в открытом Editor; `smoke.sh` запускает Play/хост, ждёт мир и игрока, читает консоль и выходит. `closing-parens.py` без `--dry` правит файлы; вывод Jenny не трогать. Актуальность исполнения этих скриптов на нынешнем CLI требует проверки. Способ управления Editor задаёт корневой файл своего агента.

Многострочный Python писать в файл и запускать: Bash-heredoc в проходе ломался на кавычках.

| Ловушка прохода | Исправление |
|---|---|
| `bool has = x != null && Try(out var y)`, затем чтение `y`: CS0165 | Условие с `out` ставить прямо в `if` |
| `CombatMode` конфликтует с namespace `Features.*` | Алиас `CombatModeRules` |
| `System.Object` и `UnityEngine.Object` | Алиас `Object = UnityEngine.Object` |

## Работа нескольких агентов

Проверено 2026-09-27: восемь агентов разделили Shared по папкам, итог собрался с первой компиляции.

Каждый правит только свой набор; межпапочное переименование предлагает координатору. Внешний API, сериализуемые поля и Entitas-компоненты не меняются независимо в разных ветках работы. Подчинённые агенты не запускают Editor-проверки. Координатор объединяет изменения, обновляет оба комплекта документации и долги, запускает проверки.

Коммит прохода: `Rewrite <область> in the new code style`, без соавтора. Текущие Git-правила — в корневом файле агента.
