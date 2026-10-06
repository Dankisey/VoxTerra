# CLAUDE.md

Инструкции Claude Code для CubePG. Прочитай целиком перед правкой кода; затем прочитай правила своей области из таблицы ниже.

## Проект

CubePG — кооперативная action-RPG в бесконечном изменяемом воксельном мире, «Terraria в 3D». Unity 6000.3.22f1, URP, Entitas, FishNet. Разработка от listen-server; предусмотрен headless-сервер. До ~100 игроков суммарно, единицы/десятки в сессии. Целевая платформа — Windows desktop.

Общий мир позволяет только разрушение блоков; строительство — на личном острове, отдельном инстансе. Инстансы требуются до MVP; их положение в M17 после MVP расходится с этим требованием. Срок требует согласования, см. [debts.md](.claude/docs/debts.md). Геймплейный замысел — [concept.md](.claude/docs/concept.md), стек и версии — [project-setup.md](.claude/rules/project-setup.md).

M1–M6 приняты. M7 открыта: шаги 1–8 сделаны, контрольная точка 2 принята 2026-10-02; ручные проверки шага 5 ждут пользователя. Шаг 6а, плавание, принят 2026-10-04. Шаг 6б, планер, принят 2026-10-05. Шаг 7, КП3 и шаг 8, стая, приняты 2026-10-06. Следующая работа — шаг 9, спавн и жизнь, [плана M7](.claude/docs/plan-11-mobs-and-ai.md). За M7 идёт M8, крупный монстр. История — [milestones-done.md](.claude/docs/milestones-done.md), остаток — [debts.md](.claude/docs/debts.md).

## Обязательные ограничения

Если задача требует нарушить ограничение, остановись и спроси пользователя.

1. Сервер владеет симуляцией. Клиент читает ввод, рисует, показывает UI и предсказывает только своего персонажа с откатом к серверу.
2. Симуляция — фиксированный тик 30 Гц отдельно от кадра. Время игры — целые тики; секунды только для отображения. Игровой логики по deltaTime в Update нет.
3. Клиент получает сид и сам генерирует базовый ландшафт; штатная синхронизация и диск — только дельты. Полный чанк допускается как сетевой fallback при несовпадении хэша; эта страховка ещё не реализована.
4. Генерация побитово одинакова на всех платформах: целочисленный хэш, арифметика, sqrt/lerp, Burst FloatMode.Strict. Запрещены sin/cos/pow/exp, rsqrt и скрывающий его math.normalize. Версия генератора и сверка хэша обязательны; реализацию сверки см. в долгах.
5. Симуляция и компоненты не зависят от FishNet. Связь ECS и сети — только через мосты, sync-системы и репликатор. Клиент отправляет намерение; результат попадания решает сервер с лаг-компенсацией. Предсказанная косметика допустима.
6. Shared не видит Client/Server; границу проверяют asmdef. Все Entitas-компоненты объявляются в Shared, Generated руками не меняется.
7. Игровое состояние — данные компонентов. Единственное записанное исключение: воксельный кэш ChunkStore в нативной памяти; его не переносить в компоненты.
8. Логика — в системах, один владелец изменения каждого состояния. Другие системы оставляют запрос/событие. Сервисы дают инфраструктуру; MonoBehaviour — мост или отображение, без логики симуляции.
9. Движение и откатываемые столкновения — свой код: капсулы между сущностями, AABB против вокселей, подшаги не длиннее блока. PhysX в симуляции запрещён; коллайдеры вне отката допустимы. MeshCollider чанков не строятся.
10. Переигрывание воспроизводимо: зависимый от порядка расчёт сортирует по серверному NetworkId; creationIndex и FishNet ObjectId его не заменяют. Случайность — DeterministicRandom по сиду, потоку, сущности, тику и номеру броска; UnityEngine.Random запрещён.

Новая библиотека или замена установленной — только с явного согласия пользователя после объяснения назначения, альтернатив и оценки. Готовые воксельные движки не используем. R3 — только UI/мета/сервисы, UniTask — асинхронность, new Input System — ввод. Анимация существ только процедурная, без Animator/Humanoid/клипов.

## Где работать

Весь пользовательский код и ресурсы — Assets/_Project/. Namespace повторяет путь от Assets/ с префиксом _Project.

| Code/ | Назначение / ссылки сборки |
|---|---|
| Shared | EntitasCore, Gameplay/Features, Gameplay/PlayerSimulation, Characters, Combat, Randomness, World, Net; не видит Client/Server |
| Client | ввод, UI, Meta, Presentation, клиентские Features/Net/World/ChunkCache; → Shared |
| Server | Features, Net, World, авторитет и хранение; → Shared |
| EntryPoint | инсталлеры, GameplayBootstrap, сетевые часы и запуск; → Shared + Client + Server |
| Editor | инструменты, → проектные сборки; только Editor |
| Tests | edit-mode, → Shared + Client + Editor |

Фича — папка Features/<Name> с данными, системами и составом. Клиентская половина — одноимённая папка Client/Features/<Name>; компоненты остаются в Shared. Фичу обязательно добавить в GameplayBootstrap. Остальная раскладка и ресурсы — [project-setup.md](.claude/rules/project-setup.md).

## Какие правила читать

Claude Code подгружает .claude/rules по frontmatter paths. Перед правкой убедись, что прочитаны все правила затронутых областей; для обсуждений и задач без открытия подходящего файла прочитай их явно по таблице. Точные шаблоны файлов указаны в начале каждого правила.

| Область | Правило в .claude/rules/ |
|---|---|
| Любой C# | [code-style.md](.claude/rules/code-style.md) |
| Пакеты, asmdef, Jenny, сцена, установка/Editor bridge | [project-setup.md](.claude/rules/project-setup.md) |
| Компоненты, атрибуты, Jenny/config/generated | [entitas-components.md](.claude/rules/entitas-components.md) |
| Системы, ECS tick, случайность | [entitas-systems.md](.claude/rules/entitas-systems.md) |
| Features, состав/порядок GameplayBootstrap | [entitas-features.md](.claude/rules/entitas-features.md) |
| Views, Registrators, Factories, Presentation | [mono-entity-bridge.md](.claude/rules/mono-entity-bridge.md) |
| Installers, EntryPoint | [di-zenject.md](.claude/rules/di-zenject.md) |
| Net, Bridge, Launcher, репликация, prediction | [net-layer.md](.claude/rules/net-layer.md) |
| Combat, PlayerSimulation, боевые фичи и ассеты | [combat.md](.claude/rules/combat.md) |
| Settings, Definition, Catalog, генераторы контента | [content-configs.md](.claude/rules/content-configs.md) |
| Movement, Capsule, VoxelBox, форма игрока | [movement.md](.claude/rules/movement.md) |
| Navigation: поиск пути, граф связности, настройки пути мобов | [navigation.md](.claude/rules/navigation.md) |
| AI мобов: граф поведения, зрение, память о враге, дом, стая и очередь атаки, инспектор кирпичей | [mob-behaviour.md](.claude/rules/mob-behaviour.md) |
| World, Chunk/Voxel/Block, world art/settings | [voxel-world.md](.claude/rules/voxel-world.md) |
| Characters/Creatures, арматуры, части, локомоция | [character-presentation.md](.claude/rules/character-presentation.md) |
| Боевые позы, оружие, эффекты, камера/прицел | [combat-presentation.md](.claude/rules/combat-presentation.md) |
| HTML-сайт, зеркала, навигация и проверка документации | [documentation.md](.claude/rules/documentation.md) |

## Работа двух агентов

- Codex читает AGENTS.md/.codex, Claude Code — CLAUDE.md/.claude. Общие rules, pitfalls, docs и decisions — смысловые зеркала; обновляй оба комплекта в одной задаче. Пути, автозагрузка, настройки и хуки адаптируются к агенту.
- Перед правкой проверь git status. Не откатывай и не перезаписывай чужие изменения. Если другой агент меняет тот же файл, согласуй работу с пользователем. Не держи один файл несохранённым в двух IDE; основная IDE — Rider.
- Коммиты — короткая строка на английском; Co-Authored-By ассистента запрещён. Не коммитить *.csproj, *.sln, Library, Temp, Logs, UserSettings; Git LFS настроен.
- Подзадачи агентам (субагентам) отдавай сам, без просьбы пользователя, когда это оправдано: независимые исследования или правки, широкий поиск, параллельная работа, не требующая общего контекста. Простое и связанное с текущей правкой делай сам.
- Для Unity CLI/Editor Codex использует установленный skill unity-cli; способ вызова в skill имеет приоритет. Перед отладкой читай тематические [pitfalls](.claude/pitfalls/README.md).

## Приёмка и текст

Пиши по-русски, коротко и конкретно. Плохие новости первыми; числа, имена и пути сохраняй точно. Английский — в коде, именах и коммитах.

- [авто] — покажи наблюдаемый результат: компиляция, тесты, данные сущностей, вывод команды. success: true и ExecuteMenuItem(true) доказывают лишь вызов.
- [глазами] — список «требует твоей проверки»: вид геометрии, поведение у стен/склонов, ощущение управления. Не отмечай эти пункты выполненными сам.
- Веху закрывает пользователь. Непроверенное обозначай «сделано, не проверено» и указывай способ проверки.

## Поддержка документации

- Перед новой задачей читай [debts.md](.claude/docs/debts.md); перед геймплеем — [concept.md](.claude/docs/concept.md); перед работой по вехе — её план целиком. Закрытые планы удаляются после приёмки, выжимка остаётся в milestones-done.
- До альтернативного архитектурного решения читай [decisions.md](.claude/decisions.md). До правки локомоции — [журнал](.claude/docs/locomotion-debug-log.md). Продолжение стилевого переписывания — [code-style-rewrite.md](.claude/docs/code-style-rewrite.md).
- Root хранит общие ограничения и навигацию; rules — требования по областям; decisions — выбор и причины; pitfalls — симптом/причина/исправление; debts — открытый остаток по темам; планы — порядок и критерии. Не копируй один факт во все файлы. Закрытый долг удаляй; историю сохраняй только если она объясняет действующее ограничение.
- Добавил/переименовал правило — обнови эту таблицу, зеркало и paths. Изменил общую документацию — проверь оба комплекта и ссылки по [README](.claude/README.md).
- Хуки агента отдельны. При изменении памятки Unity обнови .claude/hooks/unity-cli-reminder.json и соответствующую памятку Codex.
- [Documentation/index.html](Documentation/index.html) объясняет код человеку. Обновляй тематические страницы при изменении архитектуры, состава/порядка ECS, контрактов/prediction, world pipeline, presentation или состояния вех. Новая страница требует навигации assets/site.js, перекрёстных ссылок и проверки по [documentation.md](.claude/rules/documentation.md). Сайт не заменяет обязательные правила.
