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
- Тик: ось времени → разрешения персонажа → фазы мобов → повторный вывод разрешений → движение и источники эффектов → обработчики состояния → итоговый вывод разрешений → поведение мобов → серверный жизненный цикл → поиск путей → рулёжка мобов → синхронизация. Один экземпляр `CharacterCapabilitiesFeature` выполняется трижды: до `MobFeature`, между ним и движением, после здоровья. Истёкший `Stagger` не задерживает движение на лишний тик; поздние решения видят прерывание, смерть и возрождение текущего тика. Боевой порядок — в `combat.md`.
- Ввод владельца и его replay используют общий `PlayerSimulationStep`; кадровое отображение выполняется отдельно от серверного тика.
- `Cleanup` идёт после `Execute` всех фич. Запрос удаляет адресат, событие — cleanup; см. `entitas-systems.md`.
