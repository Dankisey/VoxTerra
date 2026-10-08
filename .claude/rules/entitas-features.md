---
paths: ["**/*Feature.cs", "**/GameplayBootstrap.cs", "**/ECSRunner.cs"]
---

# Фичи Entitas

Фича задаёт состав и порядок систем; перестановка меняет состояние, видимое внутри тика.

## Раскладка

```text
Features/<Name>/
├── <Name>Feature.cs
├── <Name>FeatureComponents.cs
├── Systems/<Verb><Subject>System.cs
├── <Name>View.cs          # необязательно
├── <Name>Registrator.cs   # необязательно
└── <Name>Factory.cs       # необязательно
```

- Одна фича — одна папка; общих папок «все компоненты» и «все системы» нет.
- Компоненты и симуляция — в `Shared`. Для клиентской части разрешена одноимённая папка `Client/Features/<Name>/`: ввод, вью, эффекты. Это исключение не разрешает растаскивать остальные части фичи.
- Компоненты объявляются только в `Shared`; см. `entitas-components.md`.

## Сборка и выполнение

```csharp
public sealed class MovementFeature : Feature
{
    public MovementFeature(SystemsFactory systems) : base(nameof(MovementFeature))
    {
        Add(systems.Get<ApplyInputToMovementSystem>());
        Add(systems.Get<ApplyMoveDirectionSystem>());
    }
}
```

- Наследник сгенерированного Jenny `Feature` в глобальном namespace, не `Entitas.Systems`: так доступны окно Entitas и профилирование.
- Системы создаёт `SystemsFactory.Get<T>()`, без `new`.
- Зависимости порядка описываются коротко в `<remarks>`: что изменится при перестановке.
- Фича обязательно регистрируется в `EntryPoint/GameplayBootstrap`; иначе она не выполняется и ошибки нет.
- Корневой состав собирается в `EntryPoint`, который видит `Shared`, `Client` и `Server`; владеет им `ECSRunner`.
- Тик: ось времени → разрешения персонажа → фазы мобов → повторный вывод разрешений → движение и источники эффектов → обработчики состояния → здоровье → `ProjectileRestFeature` → итоговый вывод разрешений → `MobPerceptionFeature` → `PackFeature` → `MobBehaviourFeature` → серверный жизненный цикл → поиск путей → рулёжка мобов → синхронизация. Один экземпляр `CharacterCapabilitiesFeature` выполняется трижды: до `MobFeature`, между ним и движением, после здоровья. Истёкший `Stagger` не задерживает движение на лишний тик; поздние решения видят прерывание, смерть и возрождение текущего тика.
- `AimMobRangedAttacksSystem` в `CombatActionFeature` после событий опоры и до выпуска инструкций обновляет прицел на замахе и первом активном тике. `ProjectileRestFeature` завершает контакты после здоровья: окно защиты, открытое `StatusFeature` в этом тике, ещё может отразить снаряд; затем снимаются временная связь batch, лишние и истёкшие стрелы. Сетевой слой читает итог.
- В `PackFeature`: `AssignMobPacksSystem` → `RegisterPackTargetsSystem` → `AssignPackAttackPermissionsSystem`. Сначала меняется состав, затем переносится исходная память и выдаётся общая очередь; поведение читает итог. В Cleanup владелец состава снимает `MobPackChangedEvent` и пустые стаи, владелец разрешений отмечает поздний старт атаки. Контракт — [mob-behaviour.md](mob-behaviour.md), боевой порядок — `combat.md`.
- `MobSpawnFeature` после поведения и до навигации: `UpdateMobSpawnMemorySystem` → `DespawnMobsSystem` → `SpawnWorldMobsSystem`. Новая смерть сбрасывает общий срок до удаления тела; завершённая память группы очищается перед проверкой всех её мест. Новый моб начинает решения и движение со следующего тика. Клиент корневой тик не исполняет, фабрика сервера связывает сетевой объект.
- В `MovementFeature` после `MoveWithVoxelCollisionSystem`: `ResolveCapsuleOverlapsSystem` → `SeparatePersonalSpacesSystem` → `MarkGroundedSystem` → `MarkSwimmingSystem` → `DecayPendingImpulsesSystem` → `RotateTowardsMoveDirectionSystem`. Физические капсулы разводятся до мягкой личной дистанции; опора и поворот читают итоговое положение. Границы — [movement.md](movement.md).
- Ввод владельца и его replay используют общий `PlayerSimulationStep`; кадровое отображение выполняется отдельно от серверного тика.
- `Cleanup` идёт после `Execute` всех фич. Запрос удаляет адресат, событие — cleanup; см. `entitas-systems.md`.
