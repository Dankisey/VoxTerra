---
paths:
  - "Packages/**"
  - "Assets/packages.config*"
  - "Assets/NuGet.config*"
  - "ProjectSettings/**"
  - "Assets/Plugins/**"
  - "**/*.asmdef"
  - "**/*.asmref"
  - "Jenny/**"
  - "Jenny.properties"
  - "Jenny-Gen.bat"
  - "Assets/_Project/Scenes/**"
  - "Assets/AddressableAssetsData/**"
  - "Assets/_Project/Code/Shared/Infrastructure/**"
  - "Assets/_Project/Code/Editor/Content/**"
  - "Assets/_Project/Resources/ProjectContext.prefab"
---

# Стек и устройство проекта

Новая библиотека или замена установленной требует явного согласия пользователя: сначала назначение, альтернативы и оценка, затем установка и обновление этой таблицы. Готовые воксельные движки не используем.

## Установлено

| Назначение | Решение | Версия |
|---|---|---|
| Движок / рендер | Unity / URP | 6000.3.22f1 / пакет движка |
| Геймплей / генерация ECS API | Entitas / Jenny | 1.14.1 |
| DI | Extenject | 9.2.1 |
| Асинхронность | UniTask | 2.5.11 |
| UI, мета, сервисы | R3 / ObservableCollections.R3 | 1.3.1 / 3.3.4 |
| Установка NuGet | NuGetForUnity | 4.5.0 |
| Зависимости R3 | System.Runtime.CompilerServices.Unsafe / System.Collections.Immutable | 6.0.0 / 6.0.0; добавлены 2026-09-28 |
| Контент | Addressables | 4.0.1 |
| Твины | PrimeTween | 1.4.11 |
| Текст | TextMeshPro | внутри com.unity.ugui |
| Инспектор | SaintsField | 5.25.12 |
| Сеть | FishNet, бесплатное ядро | 4.7.2 |
| Диск | MemoryPack | 1.21.4 |
| Воксельные задания | Burst / Mathematics / Collections | 1.8.30 / 1.3.3 / 2.6.8 |
| Ввод | new Input System | 1.20.0 |
| Editor из терминала | Unity CLI / com.unity.pipeline | 1.0.0-beta.8 / 0.8.0-exp.1; обновлены 2026-09-28 |
| MCP Editor bridge | com.coplaydev.unity-mcp | Git v10.0.0; установлен 2026-09-28 |

- Базовые версии согласованы 2026-08-23. Шум — Unity.Mathematics.noise.snoise и собственные октавы; навигация — собственный A* по вокселям.
- R3 запрещён в геймплейном ECS; там системы и [Event]. Асинхронный код — UniTask; запреты Task и async void в [code-style.md](code-style.md).
- Сеть сериализует FishNet, диск — MemoryPack. Сетевые префабы берутся из Assets/DefaultPrefabObjects.asset; остальные ресурсы — Addressables. Resources/ — только синхронно необходимое при запуске.
- PrimeTween подключён через npmjs.org, scope com.kyrylokuzyk. UniText и сторонние текстовые ассеты не используем.
- Git-пакеты в Packages/manifest.json закреплены тегом или коммитом (`#v10.0.0`, `#<hash>`): без него любой Resolve тянет ветку по умолчанию. Обновление — сменой метки вместе с проверкой сборки.
- Удалены VisualScripting, ai.assistant, ai.inference, collab-proxy. ai.navigation пока установлен; NavMesh не используется.

## Сборки и ресурсы

Пользовательский код и ресурсы — Assets/_Project/. Namespace повторяет путь от Assets/, например _Project.Code.Shared.Gameplay.Features.Movement.Systems.

| Сборка | Ссылки |
|---|---|
| _Project.Shared | не видит Client и Server |
| _Project.Client | Shared |
| _Project.Server | Shared |
| _Project.EntryPoint | Shared, Client, Server |
| _Project.Editor | все проектные сборки; только Editor |
| _Project.Tests | Shared, Client, Editor; edit-mode |

- Shared, Client, Server используют allowUnsafeCode для воксельного слоя.
- Хост содержит Client и Server. Выделенный сервер отделяется UNITY_SERVER.
- Плагину исходниками под Assets/Plugins/ нужен asmdef; Entitas подключается DLL. Zenject и FishNet уже имеют asmdef.
- AddressablesResources/ — загружаемый контент, Settings/ — настройки, Art/ — модели, материалы и шейдеры, Prefabs/ — префабы, Scenes/ — сцены.
- Bootstrap.unity — первая сцена сборки и точка входа Play. Unity не хранит сцену старта Play между запусками редактора; `Editor/Content/PlayModeStartScene` назначает Bootstrap при загрузке и перед входом в Play, если сцена не выбрана. Без неё Play из открытой Gameplay даёт мёртвую сцену: SceneContext ждёт ContentStartup, H не поднимает хост. Это обычная опорная сцена без игровых ресурсов: она остаётся загруженной на срок приложения. `ContentStartup` готовит каталоги и зависимости, ожидает загрузку адресуемой Gameplay.unity через `LoadSceneMode.Additive`, затем делает её активной и запускает SceneContext и SceneKernel. В игровой сцене — SceneContext с GameplayInstaller, FishNet NetworkManager с Tugboat (порт 7770), камера FollowCamera и направленный свет; земля — воксельный мир.
- `GameplayAssets` собирает настройки и материалы игры ссылками на ассеты; `ConfigLoader` загружает и удерживает этот корень до создания GameplayInstaller. Прямых ссылок на конфиги в инсталлере нет. Сквозной контекст — Resources/ProjectContext.prefab.
- В Gameplay сохранены `SceneContext._autoRun = false` и FishNet `_startOnHeadless = false`: запуск DI и сети ведётся после загрузки и активации сцены. В `UNITY_SERVER && !UNITY_EDITOR` без аргументов `-host`/`-connect` сервер автоматически запускает NetworkLauncher.Initialize; явные аргументы сохраняют свои режимы.
- ScriptableObject из Settings/ адресуемы, общий лейбл — `configs`; обычный профиль локальный. Удалённая доставка требует заданного CDN URL и remote catalog, см. [debts.md](../docs/debts.md). Настройки Addressables — Assets/AddressableAssetsData/.
- Настройка контента: `CubePG > Content > Configure Addressables`; отдельная сборка bundles — `Build Addressables`. Корень — Settings/Content/GameplayAssets.asset (`configs/gameplay`), сцена — `scenes/gameplay`; генератор убирает прямые SO-ссылки из игровой сцены и арматуры Player.prefab.

## Editor bridge

- MCP работает через stdio, локальный bridge Editor — порт 6400. Конфигурация MCP-клиента вне репозитория.
- Transport переключается штатным конфигуратором пакета; preference и TOML вручную не править. Перед отладкой не подключать второй Unity MCP provider.
- Codex использует skill unity-cli; его способ вызова имеет приоритет над общими памятками. Claude Code использует свои инструменты и хуки.
- Диагностика и ограничения команд — [unity-editor.md](../pitfalls/unity-editor.md), установки пакетов — [packages.md](../pitfalls/packages.md).

## Локальные изменения библиотек

Проверять после обновления:

- Assets/Plugins/Zenject/Source/Factories/Pooling/Util/{ListPool,HashSetPool,DictionaryPool}.cs: удалён [RuntimeInitializeOnLoadMethod] ResetStaticValues(). Unity 6 не вызывает его в generic-классе и выдаёт ошибки.
- Zenject OptionalExtras не импортирован; при необходимости брать нужную часть из 9.2.1.
- FishNet Demos удалён.
- Jenny использует "rollForward": "LatestMajor" в Jenny/Jenny/Jenny.Generator.Cli.runtimeconfig.json; восстановить после обновления. Порядок запуска — [entitas-components.md](entitas-components.md).
