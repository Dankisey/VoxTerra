---
paths:
  - "Assets/_Project/Settings/**"
  - "Assets/AddressableAssetsData/**"
  - "**/Infrastructure/ConfigLoader.cs"
  - "**/EntryPoint/Content/GameplayAssets.cs"
  - "Assets/_Project/Code/Shared/Combat/**"
  - "Assets/_Project/Code/Shared/Gameplay/Features/CombatAction/Targeting/**"
  - "**/*Settings.cs"
  - "**/*Definition.cs"
  - "**/*Catalog*.cs"
  - "Assets/_Project/Code/Editor/Combat/**"
  - "Assets/_Project/Editor/CombatIdRegistry.asset"
  - "Assets/_Project/Code/Tests/Combat/Defaults/**"
  - "Assets/_Project/Code/Editor/Characters/**"
  - "Assets/_Project/Code/Editor/Mobs/GoblinGameplayContentBuilder.cs"
---

# Конфиги и каталоги

Правила действуют для новых конфигов и правок существующих.

## Загрузка и срок жизни

- ScriptableObject из Settings/ регистрируются в Addressables с лейблом `configs`. `GameplayAssets` — корень ссылок сцены; `ConfigLoader` загружает его через IAssetsLoader и удерживает lease. GameplayInstaller читает только подготовленный корень.
- Команды подключения настроек записывают ссылки в `GameplayAssets`, а не в поля инсталлера сцены. До создания контента проверяются корень, настройка Addressables и внешние зависимости; назначение набора ссылок проверяет все поля и типы до записи. Подключение не сбрасывает авторские значения и не сохраняет открытые сцены; configs регистрируются отдельно от полной настройки проекта.
- Каталоги обновляются до первой загрузки ассета или сцены. После начала загрузки `AddressablesUpdateService` запрещает обновление каталогов и очистку кэша; конфиги текущей сессии не подменяются.
- Баланс, движение и каталоги идентификаторов должны совпадать у сервера и предсказания. Наличие CDN не заменяет проверку combat hash и передачу авторитетных параметров рельефа; новый контент вступает в силу при следующем запуске приложения.
- Локальный профиль обеспечивает запуск без облака. Remote.BuildPath/Remote.LoadPath используются только с явно заданным CDN URL; доставку нового каталога и bundles проверяй отдельно в билде.

## Ссылки и идентификаторы

- Конфиги ссылаются на определения ассетами. В симуляции и сетевых сообщениях хранятся числовые ID, без ссылок на Unity-объекты.
- Боевой объект с ID — ScriptableObject-наследник CombatDefinition. CombatDefinition.IdOf переводит ссылку в ID; пустая ссылка даёт 0.
- ID уникален внутри своего вида; AbilityDefinition и остальные CombatActionDefinition делят пространство Actions. Вид источника обязателен там, где пересекаются пространства ID действий, снарядов, статусов и наборов эффектов (CombatSourceKind).
- Рабочий боевой ассет вручную добавляется в соответствующий список CombatCatalog; черновик вне каталога не участвует в поиске по ID и хэше. Общие `CombatCatalogValidator`/`CombatEffectsValidator` проверяют точный экземпляр ссылки по определениям в `CombatCatalogKnownIds`, а не только наличие номера; это действует и при старте Editor-host. Копия вне каталога с тем же ID отклоняется: совпавший хэш не подтверждает содержимое другого экземпляра. Невалидный каталог не запускает сервер.
- Новому определению ID назначает `CubePG > Combat > Assign Free ID`: учитываются все определения под `Assets/_Project`, включая черновики, и ранее выданные номера. Для GUID с существующим резервом команда восстанавливает исходный ID после Undo или ручного повреждения, не выдавая новый. Постоянный реестр `Assets/_Project/Editor/CombatIdRegistry.asset` сохраняет резерв после удаления ассета; выданные ID не переиспользуются. Это Editor-only данные, вне Settings/Addressables и runtime-контента, Inspector только для чтения; не удалять реестр ради освобождения номеров.
- `CubePG > Combat > Validate Combat Catalog` проверяет выбранный CombatCatalog, иначе фактический `GameplayAssets.CombatCatalog`. `CombatCatalogBuildCheck` перед билдом всегда проверяет каталог из GameplayAssets, без подмены фиксированным путём, и отказ отдаёт `BuildFailedException`: другое исключение Unity лишь пишет в отчёт, и сборка с битым каталогом заканчивается успехом. Editor дополняет общую runtime-проверку сохранённостью ассетов и реестром ID; проверка не пересобирает определения и не исправляет баланс.
- Позы — клиентские ActionAnimation, без боевого ID. ActionPresentationCatalog ссылается на действие и позу; боевые определения на позы не ссылаются. Косметика не входит в хэш боевого контента.

## Структура и значения

- Виды с разными данными — отдельные классы. MeleeWeaponDefinition, BowWeaponDefinition и CreatureWeaponDefinition наследуют WeaponDefinition и не содержат поля другого вида оружия. CreatureWeaponDefinition — только модель в руке существа с номером для каталога моделей, без ударов: чем бить, решает таблица атак вида (решение 2026-10-17); ближнее оружие игрока — всегда MeleeWeaponDefinition со связкой.
- Крупные настройки делятся по роли. CharacterAnimationSettings собирает настройки ног, рук, корпуса и боевых поз ссылками на четыре ассета.
- [Header], [Tooltip], [InspectorName] — простой английский; XML-комментарии — русский. В именах — распространённые слова (Animation, без cue).
- Единственный источник рабочего боевого баланса — существующие ScriptableObject-ассеты. Числа и ссылки редактируются в Inspector; новые определения создаются обычным Create Asset меню `CubePG/Combat`. Рабочий авторинг не переносит числа в C# и не пересоздаёт ассеты; GUID, выданные ID и ссылки сохраняются. `Link Combat Catalog` только подключает существующий каталог.
- `CombatContentIds` сохраняет именованные ID стартового контента в Shared: Stats/DamageTypes/Statuses/Weapons/Projectiles/Zones/EffectSets/Actions; подгруппы Actions — Abilities/Katana/Bow/Creatures. Это контракт обращения к предопределённому контенту, не источник баланса и не распределитель новых ID.
- Кодовые рецепты `CombatCatalogDefaults`, `CombatStatDefaults`, `CombatStatusDefaults`, `CombatWeaponDefaults`, `CombatAbilityDefaults`, `CreatureCombatDefaults` и `CombatDefinitionFactory` находятся только в `Assets/_Project/Code/Tests/Combat/Defaults/`. Они создают изолированные тестовые данные; рабочие инструменты и runtime их не вызывают. Команды `Rebuild Combat Content`/`Apply Baseline` и writer рабочего контента удалены; второго пути создания рабочего баланса нет.
- Поддержка `CombatTargetingData` при проверке каталога и записи хэша принадлежит тому же модулю `CombatTargetingModules`, который выбирает цели ([combat.md](combat.md)). Новый тип явно регистрируется; неизвестный отклоняется. При переносе поддержки сохраняются прежние hash tag/payload и SerializeReference-типы/поля; содержимое существующих SO не переписывается.
- Проверка и поля хэша `LastingEffectData` принадлежат `LastingEffectModules` в `Shared/Combat/LastingEffects/`; модули не исполняют механики. Общий `LastingEffectsValidator` сохраняет null/unknown rejection и не больше одного окна парирования; tags, порядок полей, числовая валидация и SerializeReference-ассеты при переносе неизменны ([combat.md](combat.md)).
- Basic validation и прежние поля хэша `ActionTriggerData` принадлежат `ActionTriggerModules` в `Shared/Combat/Triggers/` вместе с metadata/расчётами типа. Проверки связи триггера с отпусканием заряда/снарядами остаются общими; tags 1/2/3, SerializeReference-типы/поля и ассеты не меняются ([combat.md](combat.md)).
- Проверка и прежние поля хэша пяти Press/Hold/Release-типов принадлежат `ActionInputRuleModules` в `Shared/Combat/InputRules/` вместе с ответами на ввод. Три Data-базы, SerializeReference-типы/поля, общий набор hash tags 1–5 и порядок ошибок сохраняются; рабочий баланс задаётся SO, формулы заряда/изменение состояния в модули не переносятся ([combat.md](combat.md)).
- Авторские смещения оружия в WeaponVisualCatalog код позы не переписывает. Тест проверяет смысловые границы размещения, а не фиксирует конкретные числа.
- Форму и стартовые способности задаёт PlayerSettings; поиск места появления — SpawnSettings. Начальный набор содержит три ссылки; пустой слот допустим. Сейчас выбраны пинок, бросок ножа, второе дыхание. Планируемый старт по мере открытия способностей — пустой набор.
- Набор способностей не выводится из порядка каталога. Сервер валидирует и назначает его; зритель читает реплицированный набор.
- Тяжесть вида — `MobSpeciesDefinition`: `KnockbackShare` (доля толчка), `IsStaggeredOnlyInWindows` и `WindowStaggerTicks` (прерывание только в окнах действия), необязательные коробки оглушения `StaggerHitbox`. Боевому действию существа принадлежат `IsUnparryable`, `InterruptiblePhases`, `ChasePhases`/`ChaseSpeedShare`, `SpinPhases`/`SpinDegreesPerSecond`/`SpinSlowdownPhases`, прыжок `LeapDistance`/`LeapHeight` ([combat.md](combat.md)); эти поля читает только серверная симуляция моба, в хэш боевого контента они, как `RootedPhases` и коробки фаз, не входят.
- Атаки вида — таблица `MobSpeciesDefinition.Attacks` (строка `MobAttackOption`: действие из каталога, дистанция, вес, откат, проверка досягаемости `IsReachChecked` — запасы в `MobSettings`, упреждение замаха `LeadShare`/`MaxLeadTicks`), до 8 строк; одиночного поля атаки нет ([mob-behaviour.md](mob-behaviour.md)).
- `MobSpeciesDefinition.TypicalBox` задаётся явно в целых блоках: X — ширина и глубина, Y — высота. Это класс формы движения для совместимости стаи; реальные диаметр и высота движения могут быть меньше, но обязаны помещаться внутрь. Не выводить класс округлением фактических габаритов и не использовать его как боевую `BodyHitbox` ([combat.md](combat.md)); контракт стаи — [mob-behaviour.md](mob-behaviour.md).
- `MobSpeciesDefinition.Faction` — enum `MobFaction`, отдельно от PvP-команд игроков. `MobSettings.Factions` задаёт отношение внутри фракции (по умолчанию `Neutral`), `FactionRelations` — взаимные отношения разных фракций. Отсутствующая пара нейтральна; существующая `Creatures` явно враждебна общей фракции `Players`.
- `MobSettings.Spawning` — настройки населения отдельно от вида: лагеря 6–8 мобов, общий срок 27000 тиков (15 минут), сброс после каждой смерти и пауза при игроке в области лагеря плюс один чанк XYZ. Шанс лагеря 1/16 на XZ-столбец, бродячего 1/128; бродячий не появляется ближе 24 м по XZ и в обзоре любого игрока (конус 160° плюс лучи). Первая целая группа может превысить бюджет 2, иначе совместное восстановление невозможно. Значения валидируются; вид выбирается по числовым ID, не порядку каталога.

Поведение боевого контента — [combat.md](combat.md); авторинг поз и моделей — [combat-presentation.md](combat-presentation.md); размеры арматуры — [character-presentation.md](character-presentation.md).
