---
paths: ["**/Net/**/*.cs", "**/*Bridge.cs", "**/*Launcher.cs", "**/*.prefab", "**/*Installer.cs"]
---

# FishNet

## Zenject не находит NetworkManager в иерархии

Awake менеджера (DefaultExecutionOrder(short.MinValue)) раньше SceneContext переносит его в DontDestroyOnLoad-сцену. Bind через `FromMethod(_ => InstanceFinder.NetworkManager).AsSingle()`, не FromComponentInHierarchy. Не снимай DontDestroyOnLoad ради биндинга.

## Addressables-префаб ломает спавн только в билде

Expected to be initialized / unset PrefabId / get_IsOwner NullReference: bundle содержит копию, которой нет в FishNet-коллекции. Сервер берёт NetworkManager.SpawnablePrefabs; сетевой ассет вне Addressables. Проверка в редакторе этот дубль не ловит.

## Скриптовая правка префаба ломает спавн

PrefabUtility не заполняет служебный PrefabId/NetworkBehaviour/WasActive набор FishNet. После правки — Reserialize NetworkObjects, **Run Task**, пересборка. ExecuteMenuItem открывает окно, не выполняет работу; программный эквивалент — [unity-editor.md](unity-editor.md).

## Двойное сглаживание дёргает графику

NetworkTransform+дополнительный tick-smoother спорят. Исторический замер: 22% неподвижных кадров, 6.2±5.7 м/с; без второго слоя 0%, 6.0±0.01. Старый TickSmoothingSwitch удалён.

Текущее правило: графику владельца сглаживает NetworkObject, зрителя клиента — NetworkTransform. Отдельный RigSmoothing только для чужого игрока на хосте; второй слой владельцу/обычному клиенту не добавляй.

## InvalidProgramException на первом replicate

FishNet-компаратор ожидает bool от ==, Mathematics даёт bool2/bool3. Напиши static `[CustomComparer]` (FishNet.CodeGenerating), два параметра одного типа, bool, покомпонентное сравнение. Уже есть в InputCommandSerializer/PlayerReconcileSnapshotSerializer. Новый Mathematics-тип в предсказательных данных требует проверки компаратора до рантайма.

## Собственный меш дрожит, prediction сходится

Сглаживатель снимал корень в replicate, Transform двигался позже OnPostTick. Исторический замер: 58 смен направления/с, отклонение 69 см. Transform записывай **внутри Replicate/Reconcile после расчёта**, не в позднем проходе.

## Корень чужого едет, меш стоит

Detach Graphical Object при выключенном State Forwarding отцепляет графику от NetworkTransform. В проекте выбран неотцепленный Rig и доставка зрителям NetworkTransform; чужой ввод не рассылается. Либо оба forwarding/detach включены осознанно, либо сохраняй текущую схему.

## Стрела владельца есть, серверной нет

Старая проверка PhaseStartedAtTick==ECS tick пропускала короткий Release из другой оси. **Исторический обход сравнением с input.Tick заменён.** Текущий выпуск — ActionTriggerClock по определению и ClaimedTick, общий тик: [architecture.md](../decisions/architecture.md). Регрессия должна задавать различные LocalTick/ClaimedTick.

## Хост и клиент по-разному видят боевой режим

LocalTick несинхронен: клиент через минуту стартовал на 1800 тиков позади. Старый готовый _isInCombatMode SyncVar заменён 2026-10-02: зеркало получает CombatModeUntilTick, сравнение с общим TimeManager.Tick. Цена — зритель гасит режим примерно на полпинга раньше.

isPredictedMovement у всех серверных игроков не означает «моё». Ownership — IsOwner.

## Удары клиента отвергаются TooOld

История писалась в оси раннера, ClaimedTick был локальным; серверный LocalTickToTick тождественен. С 2026-08-29 общий Tick берётся ISimulationClock, **владелец переводит до отправки**. InputCommand.Tick служебный, не перештамповывается. CombatTimeAxisTests ловит разрыв. Срок не истекает/действие тихо не приходит — сначала проверь обе оси.

## Клиент соединяется и сразу выходит

Причина может быть CombatContentReceiver.StopConnection при combat hash mismatch; хост видит только Remote connection started. Сначала Builds/client.log. После правки CombatCatalog/симуляционного контента пересобери клиент для пары редактор-хост/билд-клиент. Косметические каталоги не входят в hash.

## Поле чистого шага не переживает тик

PlayerEntityStateCopier каждый тик заново читает компоненты. Поле только в PlayerSimulationState/reconcile обнуляется. Полная цепочка: компонент → Read → Write → сериализатор снимка. Тесты чистого шага без моста не ловят потерю; ищи все места по имени поля.

## После боя персонаж довернулся на +Z

FishNet вызывает Replicate без новой команды; нулевая Yaw в бою разворачивает корпус. WithKnownLook/LastKnownInput подставляет прошлый взгляд; **движение/кнопки обнуляются**, игрок не продолжает бежать.

## Пропущенная команда оживила сроки

FishNet ставит только локальный Owner.ReplicateTick; нулевой ClaimedTick конструктор заменял Tick. LastKnownInput.Remember хранит смещение осей, Filled достраивает общий тик и взгляд. Обратный тест получил 15 вместо 4015. Отсутствующая команда — отдельный случай для каждого читаемого поля, не сплошные нули.

## Однотиковая Active не дала эффект

Advance в конце шага заводил фазу на T+1, а на T+1 уже переводил в Recovery. Проверка текущей Active не видела ни тика. Момент считается из definition: исторически ActionStartedAtTick+max(1,WindupTicks), теперь ActionTriggerClock.

Тест обязан прогонять настоящий PlayerSimulationStep и переносить состояние как мост; ручная установка Active скрыла баг. Регрессия Ability_WithSingleTickActivePhase_EmitsItsEffectsExactlyOnce.

## Чужой игрок на хосте идёт ступеньками

NetworkTransform на сервере только читает; prediction smoother отказывается без State Forwarding, если хост не controller. Ноги выводят скорость за кадр и перезапускают походку.

RigSmoothing включён CharacterView.SmoothRig по NeedsOwnSmoothing (`IsServerStarted && !IsOwner`). Расширение на клиента/владельца даст второй интерполятор.

## Клик до спавна стал первым ударом

DesktopInputSource копит pressed, потребитель-мост появился позже. PressedInputBuffer ограничивает срок **тремя тиками**; любой накопитель событий с поздним потребителем требует срока годности.

## ObjectId принят за NetworkId

Это разные пространства; случайное совпадение адресовало урон чужой сущности. Только серверный NetworkIdAllocator, передача EntityReplicator._networkId до спавна (раньше поле PlayerNetworkBridge). Зеркало не выводит ID из ObjectId/ClientId/creationIndex. Не выдавай зеркалу ноль: primary index двух нулей рушит контекст.

## Хост показал попадание вместе с парированием

Сервер съел окно раньше кадровой косметики хоста. `ParryWindowRules.IsStrikeParried` проверяет окно **или ParryCaughtAtTick==тик удара**, оба факта из компонентов/репликатора. Одного UntilTick недостаточно после события. Найдено 2026-09-29; удалённый клиент предсказывал до закрытия и не воспроизводил.

## Цифра попадания есть, полоски здоровья нет

`KatanaHitPredictor` проверял капсулу движения, сервер — `BodyHitbox`: рез над мышью давал ложные цифру/вспышку, а удар вне капсулы движения (морда волка) не предсказывался. Косметика тоже строит зоны `BodyHitbox` из зеркала с курсом тела; `LastDamagedTick` и полоска остаются подтверждёнными сервером. Регрессии — `KatanaHitPredictionTests`; наличие цифры не доказывает списание здоровья.
