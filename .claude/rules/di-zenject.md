---
paths: ["**/*Installer.cs", "**/Installers/**", "**/EntryPoint/**", "Assets/_Project/Resources/ProjectContext.prefab", "Assets/_Project/Scenes/**"]
---

# Внедрение зависимостей

Грабли: `.claude/pitfalls/fishnet.md` (спавн FishNet), `.claude/pitfalls/third-party.md` (Zenject). Решения: `.claude/decisions/architecture.md`.

## Контексты и внедрение

- `ProjectContext` (`Assets/_Project/Resources/ProjectContext.prefab`) — сервисы на срок приложения: загрузка контента, переходы сцен, будущие сохранения.
- `SceneContext` — зависимости сцены и сессии: контексты Entitas, раннер, отображение, мир. При смене сцены они пересоздаются.
- Обычные классы получают зависимости конструктором; `MonoBehaviour` — методом `[Inject] Construct(...)`, без внедрения в поля.
- Сервис с `IInitializable`, `ITickable`, `ILateTickable` или `IDisposable`: `BindInterfacesAndSelfTo<T>().AsSingle()`. Обычная зависимость: `Bind<T>().AsSingle()`.
- Компонент сцены: `FromComponentInHierarchy().AsSingle()`.
- Системы и фичи не биндятся: их создаёт `SystemsFactory.Get<T>()`. Контейнер содержит их зависимости.
- FishNet не запускает Zenject injection при спавне. Фабрика передаёт зависимости через `LinkEntity`; при необходимости вызывает `DiContainer.InjectGameObject` явно.
- Порядок `ITickable` и `ILateTickable` задаётся `Container.BindExecutionOrder<T>(order)`, без зависимости от порядка биндингов или скриптов Unity.

## Состояние и диагностика

- Игровое состояние — компоненты Entitas; глобальные счётчики — `[Unique]`, не поля сервиса и не статика.
- Единственное исключение — нативный кэш вокселей `ChunkStore`; см. `voxel-world.md`.
- При `NullReferenceException` в системе проверь `SceneContext`, инсталлер, биндинг зависимости и создание через `SystemsFactory`.
