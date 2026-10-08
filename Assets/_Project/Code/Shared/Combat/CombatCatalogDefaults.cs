using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Стартовый боевой контент M5. Числа живут здесь, ассеты производны от них.</summary>
    /// <remarks>
    /// <b>Числа живут в коде, а ассет остаётся производным.</b> Тогда переезд, переименование
    /// или дробление ассетов не теряет ни одного определения: файлы собираются заново
    /// (<c>CubePG > Combat > Rebuild Combat Content</c>). Подобрал число в инспекторе — перенеси
    /// его сюда той же задачей, иначе следующая пересборка молча вернёт прежнее.
    /// </remarks>
    public static class CombatCatalogDefaults
    {
        private const ushort PHYSICAL_DAMAGE_TYPE_ID = 1;

        private const ushort HEALTH_STAT_ID = 1;
        private const ushort STAMINA_STAT_ID = 2;
        private const ushort MOVE_SPEED_STAT_ID = 3;
        private const ushort DAMAGE_DEALT_STAT_ID = 4;
        private const ushort DAMAGE_TAKEN_STAT_ID = 5;
        private const ushort SWIM_SPEED_SHARE_STAT_ID = 6;
        private const ushort MAX_BREATH_STAT_ID = 7;

        private const ushort KATANA_ID = 1;
        private const ushort BOW_ID = 2;

        private const ushort ARROW_ID = 1;
        private const ushort KNIFE_ID = 2;
        private const ushort TRAP_DART_ID = 3;

        private const ushort TRAP_ZONE_ID = 1;
        private const ushort SMOKE_ZONE_ID = 2;

        private const ushort BURN_STATUS_ID = 1;
        private const ushort INSPIRATION_STATUS_ID = 2;
        private const ushort MARK_STATUS_ID = 3;
        private const ushort LEAP_INVULNERABILITY_STATUS_ID = 4;
        private const ushort SMOKE_INVULNERABILITY_STATUS_ID = 5;
        private const ushort INVISIBILITY_STATUS_ID = 6;
        private const ushort PARRY_STATUS_ID = 7;
        private const ushort SLOW_STATUS_ID = 8;
        private const ushort DODGE_IFRAMES_STATUS_ID = 9;
        private const ushort SPAWN_PROTECTION_STATUS_ID = 10;
        private const ushort RETURN_HOME_SHIELD_STATUS_ID = 11;

        /// <summary>
        /// Щит лагерного существа на дороге домой, тиков. Снимается по прибытии; срок — только страховка,
        /// чтобы застрявшее по пути существо не осталось неуязвимым навсегда: минута бега — больше любой привязки.
        /// </summary>
        private const int RETURN_HOME_SHIELD_TICKS = 1800;

        /// <summary>Имя статуса-щита на дороге домой: по нему меню контента мобов находит ассет.</summary>
        public const string RETURN_HOME_SHIELD_NAME = "ReturnHomeShield";

        /// <summary>Период статуса, у которого нет периодических эффектов: поле обязано быть не меньше тика.</summary>
        private const int LASTING_ONLY_PERIOD_TICKS = 1;

        /// <remarks>
        /// Статусы способностей хранятся по источнику: очистка отличает свой бафф от чужого только
        /// по нему, а общий слот стёр бы источник, и второе дыхание сняло бы собственный клич.
        /// Один экземпляр на источник — как прежний модификатор с ключом по источнику.
        /// </remarks>
        private const int SINGLE_SOURCE_INSTANCE = 1;

        private const bool BROKEN_BY_ATTACKING = true;
        private const bool KEPT_WHILE_ATTACKING = false;

        private const ushort PARRY_STAGGER_EFFECT_SET_ID = 1;
        private const ushort GLIDER_HIT_EFFECT_SET_ID = 2;

        private const ushort KICK_ABILITY_ID = 1;
        private const ushort KNIFE_THROW_ABILITY_ID = 2;
        private const ushort BATTLE_CRY_ABILITY_ID = 3;
        private const ushort SECOND_WIND_ABILITY_ID = 4;
        private const ushort MARK_ABILITY_ID = 5;
        private const ushort LEAP_ABILITY_ID = 6;
        private const ushort SMOKE_SCREEN_ABILITY_ID = 7;
        private const ushort TRAP_ABILITY_ID = 8;
        private const ushort PARRY_ABILITY_ID = 9;

        /// <remarks>
        /// Номера ударов делят пространство со способностями — состояние действия находит любое
        /// из них одним поиском, — поэтому удары живут в своей сотне и не упираются в новые способности.
        /// </remarks>
        private const ushort KATANA_FIRST_STRIKE_ID = 101;
        private const ushort KATANA_SECOND_STRIKE_ID = 102;
        private const ushort KATANA_THIRD_STRIKE_ID = 103;

        /// <summary>Выстрел лука — боевое действие в своей сотне, по тому же правилу, что удары катаны.</summary>
        private const ushort BOW_SHOT_ID = 201;

        /// <summary>Атаки существ — боевые действия в своей сотне, по тому же правилу.</summary>
        private const ushort WOLF_BITE_ID = 301;
        private const ushort GOBLIN_BOW_SHOT_ID = 302;
        private const int GOBLIN_DRAW_TICKS = 36;
        private const int GOBLIN_RELEASE_TICKS = 3;
        private const int GOBLIN_RECOVERY_TICKS = 30;
        private const int GOBLIN_FINISH_TICKS = 21;
        private const float GOBLIN_HEAD_AIM_CHANCE = 0.5f;
        private const float GOBLIN_AIM_OFFSET_SHARE = 0.7f;
        private const float GOBLIN_LEAD_SHARE = 1f;
        private const int GOBLIN_MAX_LEAD_TICKS = 60;

        /// <remarks>
        /// <b>Укус рядового зверя — «приятная зачистка», а не дуэль</b> (решение по телеграфам, план 11).
        /// Замах в 12 тиков — две пятых секунды — читается намерением без поправки на пинг; длинная
        /// фиксация даёт паузу между укусами, пока у зверя нет поведения: без неё отладочный водитель
        /// кусал бы раз в секунду. Досягаемость считается от ступней зверя: морда у четвероногого
        /// выдаётся на метр вперёд корня, и конус накрывает чуть дальше неё.
        /// </remarks>
        private const int WOLF_BITE_WINDUP_TICKS = 12;
        private const int WOLF_BITE_ACTIVE_TICKS = 2;
        private const int WOLF_BITE_RECOVERY_TICKS = 12;
        private const int WOLF_BITE_FINISH_TICKS = 18;
        private const float WOLF_BITE_REACH = 1.9f;
        private const float WOLF_BITE_ANGLE_DEGREES = 90f;
        private const float WOLF_BITE_HEIGHT = 1.4f;
        private const float WOLF_BITE_DAMAGE = 12f;
        private const int WOLF_BITE_MAX_TARGETS = 1;

        /// <summary>Укус берёт цель в самый первый тик активной фазы.</summary>
        private const int WOLF_BITE_DELAY_TICKS = 0;

        private const float HEALTH_BASE_VALUE = 100f;
        private const float STAMINA_BASE_VALUE = 100f;
        private const float MOVE_SPEED = 6f;
        private const float DAMAGE_MULTIPLIER_BASE = 1f;

        /// <summary>Доля скорости бега в воде; маунты и эффекты смогут её поднять.</summary>
        private const float SWIM_SPEED_SHARE = 0.8f;

        /// <summary>Запас дыхания в тиках: 20 с под водой. Будущее улучшение «дыхание под водой» поднимет стат.</summary>
        private const float MAX_BREATH_TICKS = 600f;

        /// <summary>Модификатор, который только умножает: к стату ничего не прибавляется.</summary>
        private const float NO_ADDITION = 0f;

        /// <remarks>
        /// <b>Тайминги разложены по правилу «медленный замах, мгновенный рез, короткий отход,
        /// длинная фиксация».</b> Импакт берётся из контраста скоростей, а не из длины удара,
        /// и фиксация, держащая финальную позу, продаёт вес. Ориентир при 30 Гц — расхожий
        /// для ближнего боя: лёгкий удар 20–35 кадров, окно продолжения примерно на 70% хвоста.
        /// Прежние 4/2/6 были вдвое короче нижней границы и читались как отмахивание.
        /// </remarks>
        private const int FIRST_WINDUP_TICKS = 6;
        private const int FIRST_ACTIVE_TICKS = 2;
        private const int FIRST_RECOVERY_TICKS = 4;
        private const int FIRST_FINISH_TICKS = 18;
        private const int SECOND_WINDUP_TICKS = 6;
        private const int SECOND_ACTIVE_TICKS = 2;
        private const int SECOND_RECOVERY_TICKS = 4;
        private const int SECOND_FINISH_TICKS = 18;
        private const int THIRD_WINDUP_TICKS = 8;
        private const int THIRD_ACTIVE_TICKS = 3;
        private const int THIRD_RECOVERY_TICKS = 5;

        /// <remarks>
        /// В фиксацию последнего удара входит ното: одиннадцать тиков поза стоит, последние
        /// четыре кисть уводит клинок в ножны. Доля стояния живёт в каталоге отображения,
        /// общая длина — здесь. Окно продолжения при этом почти закрыто: перезапуск связки
        /// идёт из ножен, и раньше, чем клинок в них лёг, он показал бы телепорт модели.
        /// </remarks>
        private const int THIRD_FINISH_TICKS = 15;

        /// <remarks>
        /// Окно отсчитывается <b>от конца фиксации</b>, и разница между ними — те пять-шесть тиков,
        /// которые персонаж стоит в финальной позе даже при спаме. Ждать нажатие обязан буфер
        /// (<see cref="CombatCatalogData.InputBufferTicks"/>), а не окно: широкое окно уже
        /// пробовали, и удары налезали друг на друга.
        /// </remarks>
        private const int FIRST_CONTINUE_WINDOW_TICKS = 13;
        private const int SECOND_CONTINUE_WINDOW_TICKS = 13;
        private const int THIRD_CONTINUE_WINDOW_TICKS = 2;

        /// <remarks>
        /// Досягаемость считается от клинка, а не назначается на глаз: конус короче клинка
        /// означал бы меч, проходящий сквозь цель без урона. Числа сняты с активной фазы
        /// процедурного движения удара по кончику, смотрящему <b>вперёд</b>, и закреплены тестом.
        /// </remarks>
        private const float FIRST_KATANA_REACH = 1.98f;
        private const float SECOND_KATANA_REACH = 2.02f;
        private const float THIRD_KATANA_REACH = 2.11f;

        private const float FIRST_KATANA_ANGLE_DEGREES = 100f;
        private const float SECOND_KATANA_ANGLE_DEGREES = 115f;
        private const float THIRD_KATANA_ANGLE_DEGREES = 130f;

        private const float FIRST_KATANA_DAMAGE = 20f;
        private const float SECOND_KATANA_DAMAGE = 25f;
        private const float THIRD_KATANA_DAMAGE = 35f;

        /// <summary>Высота ударного сектора катаны: 1.5 м прежней арматуры, умноженные на 32/27.</summary>
        /// <remarks>
        /// Высота привязана к росту персонажа: при пересборке арматуры с 27 арт-вокселей на 32
        /// все набранные против тела метры умножились на 32/27. Расхождение с ассетом ловится
        /// сравнением хэшей, а не глазами.
        /// </remarks>
        private const float KATANA_HIT_HEIGHT = 1.7778f;

        /// <remarks>
        /// Одно число в двух правилах: заряд слабее него отпускание отменяет, и с него же сила
        /// выстрела начинает расти. Правила разные и могут разойтись, у лука они совпадают.
        /// </remarks>
        private const int BOW_MIN_DRAW_TICKS = 6;
        private const int BOW_MAX_DRAW_TICKS = 30;

        /// <summary>Замаха у выстрела нет: его заменяет натяжение.</summary>
        private const int BOW_WINDUP_TICKS = 0;

        /// <summary>Выпуск — активная фаза выстрела.</summary>
        private const int BOW_RELEASE_TICKS = 1;

        /// <summary>Стрела уходит в самый тик отпускания — в начале выпуска.</summary>
        private const int BOW_ARROW_DELAY_TICKS = 0;
        private const int BOW_RECOVERY_TICKS = 8;
        private const float BOW_MOVEMENT_MULTIPLIER = 0.5f;
        /// <summary>Пользователь 2026-10-08: на прямом участке 16–30 м/с стрела выглядела плывущей (было 16 / 30).</summary>
        private const float BOW_MIN_SPEED = 40f;
        private const float BOW_MAX_SPEED = 60f;
        private const float BOW_MIN_DAMAGE_MULTIPLIER = 0.5f;
        private const float BOW_MAX_DAMAGE_MULTIPLIER = 1f;

        private const float ARROW_DAMAGE = 15f;
        /// <summary>Скорость стрелы гоблина, как полный заряд лука игрока (было 30).</summary>
        private const float ARROW_SPEED = 60f;
        /// <summary>Как у обычных луков BotW (пользователь, 2026-10-08): 20 м прямо, затем земная тяжесть.</summary>
        private const float ARROW_GRAVITY = -9.8f;
        private const float ARROW_STRAIGHT_DISTANCE = 20f;
        private const float ARROW_RADIUS = 0.05f;
        /// <summary>Пользователь 2026-10-08 продлил срок снарядов втрое (было 90).</summary>
        private const int ARROW_LIFETIME_TICKS = 270;
        private const int ARROW_REST_TICKS = 600;
        private const int ARROW_MAX_RESTING_ON_BODY = 3;
        private const float ARROW_MAX_SUBSTEP = 0.5f;

        private const float KNIFE_DAMAGE = 18f;
        /// <summary>Пользователь 2026-10-08: вылет прямой, без поправки, поэтому быстрый и почти плоский нож — 0.22 м падения на 10 м, 0.5 м на 15 м.</summary>
        private const float KNIFE_SPEED = 30f;
        private const float KNIFE_GRAVITY = -4f;
        private const float KNIFE_RADIUS = 0.05f;
        /// <summary>Пользователь 2026-10-08 продлил срок снарядов втрое (было 48): 144 м пути.</summary>
        private const int KNIFE_LIFETIME_TICKS = 144;
        private const float KNIFE_MAX_SUBSTEP = 0.5f;

        private const int BURN_DURATION_TICKS = 90;
        private const int BURN_PERIOD_TICKS = 15;
        private const int BURN_MAX_STACKS = 10;
        private const int BURN_MAX_SOURCES = 4;
        private const float BURN_DAMAGE = 2f;
        private const bool BURN_REMOVED_ON_DEATH = true;

        /// <remarks>
        /// <b>Фазы способностей разложены по тому же правилу, что и удары катаны.</b> Прежние
        /// умолчания 3/1/6 давали треть секунды на всё действие, и поза не успевала прочитаться.
        /// Отход длиннее замаха у всех — именно он делает способность коммитной.
        /// </remarks>
        private const int KICK_WINDUP_TICKS = 5;
        private const int KICK_ACTIVE_TICKS = 2;
        private const int KICK_RECOVERY_TICKS = 12;
        private const int KICK_COOLDOWN_TICKS = 120;
        private const int KICK_CHARGES = 1;

        /// <remarks>
        /// Досягаемость пинка выводится из ноги, но совпадать с ней не обязана. Стопа уходит
        /// вперёд на 0.87 м, а конус накрывает чуть больше: цель с полушириной 0.4 засчитывается
        /// своим объёмом, и конус по самой стопе дал бы пинок сквозь стоящего вплотную. Разрыв
        /// держит тест: видимое движение покрывает не меньше 60% конуса. Высота ниже, чем
        /// у катаны: пинают в корпус.
        /// </remarks>
        private const float KICK_REACH = 1.4f;
        private const float KICK_ANGLE_DEGREES = 70f;
        private const float KICK_HIT_HEIGHT = 1.4f;
        private const float KICK_DAMAGE = 10f;
        private const int KICK_STAGGER_TICKS = 12;
        private const int KICK_MAX_TARGETS = 2;

        /// <remarks>
        /// Отталкивание у пинка самое сильное в наборе, и это его смысл: у класса с луком это
        /// способ разорвать дистанцию. При <c>KnockbackKeptPerTick</c> 0.75 импульс в 23 м/с
        /// уносит цель примерно на три метра.
        /// </remarks>
        private const float KICK_KNOCKBACK = 23f;

        private const int KNIFE_THROW_WINDUP_TICKS = 6;
        private const int KNIFE_THROW_ACTIVE_TICKS = 1;
        private const int KNIFE_THROW_RECOVERY_TICKS = 10;
        private const int KNIFE_THROW_COOLDOWN_TICKS = 60;
        private const int KNIFE_THROW_CHARGES = 2;

        /// <remarks>
        /// <b>Это дальность прицела, а не предел броска.</b> Нож летит в точку под перекрестием,
        /// и близкая точка значит, что за ней он уходит вбок от луча прицела. Двадцать пять метров
        /// держат линию броска почти параллельной лучу и лежат внутри того, куда нож долетает.
        /// </remarks>
        private const float KNIFE_THROW_DISTANCE = 25f;

        private const int BATTLE_CRY_WINDUP_TICKS = 8;
        private const int BATTLE_CRY_ACTIVE_TICKS = 1;
        private const int BATTLE_CRY_RECOVERY_TICKS = 14;
        private const int BATTLE_CRY_COOLDOWN_TICKS = 450;
        private const int BATTLE_CRY_CHARGES = 1;
        private const bool BATTLE_CRY_INCLUDES_SELF = true;

        /// <remarks>
        /// Клич слышно на восемь метров — примерно длина боевой площадки. Множители держатся
        /// десять секунд: короче — союзник не успеет ими воспользоваться, длиннее — клич
        /// перестаёт быть моментом, ради которого его берегут.
        /// </remarks>
        private const float BATTLE_CRY_RADIUS = 8f;
        private const int BATTLE_CRY_DURATION_TICKS = 300;
        private const float BATTLE_CRY_DAMAGE_MULTIPLIER = 1.2f;
        private const float BATTLE_CRY_SPEED_MULTIPLIER = 1.15f;

        private const int SECOND_WIND_WINDUP_TICKS = 7;
        private const int SECOND_WIND_ACTIVE_TICKS = 1;
        private const int SECOND_WIND_RECOVERY_TICKS = 14;
        private const int SECOND_WIND_COOLDOWN_TICKS = 600;
        private const int SECOND_WIND_CHARGES = 1;
        private const float SECOND_WIND_HEAL = 35f;

        private const int MARK_WINDUP_TICKS = 5;
        private const int MARK_ACTIVE_TICKS = 1;
        private const int MARK_RECOVERY_TICKS = 9;
        private const int MARK_COOLDOWN_TICKS = 240;
        private const int MARK_CHARGES = 1;

        /// <remarks>
        /// Метка берёт того, кто стоит под перекрестием, и без цели не стартует. Раньше её
        /// ставил узкий сектор от ступней по курсу: камера сидит у плеча, и цель под прицелом
        /// в сектор не попадала, а заряд тратился.
        /// </remarks>
        private const float MARK_REACH = 12f;
        private const int MARK_DURATION_TICKS = 240;
        private const float MARK_DAMAGE_TAKEN_MULTIPLIER = 1.3f;

        /// <remarks>
        /// У скачка замах короткий: это движение спасения. Отход длинный, потому что персонаж
        /// всё это время ещё летит.
        /// </remarks>
        private const int LEAP_WINDUP_TICKS = 4;
        private const int LEAP_ACTIVE_TICKS = 1;
        private const int LEAP_RECOVERY_TICKS = 12;
        private const int LEAP_COOLDOWN_TICKS = 240;
        private const int LEAP_CHARGES = 1;

        /// <remarks>
        /// <b>Отскок идёт назад от прицела</b>: им разрывают дистанцию, продолжая смотреть
        /// на противника. <b>Подбрасывает высоко — требование пользователя от 2026-09-24:</b>
        /// прежний плоский уход поднимал на 0.36 м и читался рывком по земле.
        ///
        /// Высота и дальность выводятся из скорости и доли: в воздухе горизонталь не затухает
        /// (<c>MovementStep.ImpulseKeptAfterTick</c>), подъём <c>speed · lift</c>, апогей
        /// <c>(speed · lift)² / (2 · |g|)</c>, унос <c>2 · lift · speed² / |g|</c>. При 14 м/с
        /// и 0.75 это 25 тиков в воздухе, апогей 2.2 м и около 11.8 м назад. Дальность от
        /// скорости растёт квадратично, высота — линейно.
        ///
        /// Кадры неуязвимости не украшение: без них отскок опаздывает на тот удар, от которого
        /// его нажимают. Двенадцать тиков — половина подъёма.
        /// </remarks>
        private const float LEAP_SPEED = 14f;
        private const float LEAP_LIFT_SHARE = 0.75f;
        private const bool LEAP_AWAY_FROM_AIM = true;
        private const int LEAP_INVULNERABLE_TICKS = 12;

        private const int SMOKE_SCREEN_WINDUP_TICKS = 4;
        private const int SMOKE_SCREEN_ACTIVE_TICKS = 1;
        private const int SMOKE_SCREEN_RECOVERY_TICKS = 11;
        private const int SMOKE_SCREEN_COOLDOWN_TICKS = 360;
        private const int SMOKE_SCREEN_CHARGES = 1;

        /// <remarks>
        /// <b>Шестьдесят тиков — ровно две секунды.</b> Рывок спасает от одного удара, дым — от
        /// связки, и за это платят самым долгим откатом в наборе. Ровно столько же живёт облако
        /// и горит белая обводка: картинка обязана кончаться там же, где защита.
        /// </remarks>
        private const int SMOKE_SCREEN_INVULNERABLE_TICKS = 60;

        /// <remarks>
        /// <b>Невидимость — 900 тиков, полминуты.</b> Это не продолжение защиты, а другое
        /// состояние: из боя выходят и уходят. Кончается оно обычно первым же уроном в любую
        /// сторону (<c>ApplyDamageSystem.RevealBothSides</c>), поэтому длинный срок не ломает бой.
        /// </remarks>
        private const int SMOKE_SCREEN_INVISIBLE_TICKS = 900;

        /// <remarks>
        /// <b>Облако дыма — зона без эффектов, и живёт она ровно столько, сколько неуязвимость:</b>
        /// оно и есть индикатор окна. Зоной, а не клиентской вспышкой, потому что путь у зон уже
        /// есть целиком: зрители видят облако там, где оно стоит, а не там, где исполнитель.
        /// </remarks>
        private const float SMOKE_RADIUS = 2.5f;
        private const float SMOKE_HEIGHT = 2.5f;
        private const bool SMOKE_FIRES_ON_SPAWN = false;
        private const bool SMOKE_AFFECTS_OWNER = false;

        private const int TRAP_WINDUP_TICKS = 6;
        private const int TRAP_ACTIVE_TICKS = 1;
        private const int TRAP_RECOVERY_TICKS = 12;
        private const int TRAP_COOLDOWN_TICKS = 300;
        private const int TRAP_CHARGES = 2;

        /// <remarks>
        /// Ловушка стоит десять секунд и бьёт раз в полсекунды. Она не про урон, а про то,
        /// чтобы через неё не пошли: замедление держится до следующего тика зоны, и вышедший
        /// восстанавливает скорость сам собой. Урон непрямой — невидимость он не снимает.
        /// </remarks>
        private const float TRAP_RADIUS = 2f;
        private const float TRAP_HEIGHT = 2f;
        private const int TRAP_LIFETIME_TICKS = 300;
        private const int TRAP_PERIOD_TICKS = 15;
        private const float TRAP_DAMAGE = 6f;
        private const bool TRAP_DAMAGE_IS_INDIRECT = true;
        private const float TRAP_SLOW_MULTIPLIER = 0.5f;
        private const int TRAP_SLOW_TICKS = 18;

        /// <remarks>
        /// <b>Ловушка не ставится в точку под прицелом, а бросается</b> обычным снарядом и
        /// становится зоной там, куда упала. При 16 м/с и тяжести −16 из груди она ложится
        /// примерно в шести метрах; тяжесть большая нарочно — дуга читается как бросок под ноги.
        /// Дальность targeting нужна лишь ради направления и на полёт не влияет.
        /// </remarks>
        private const float TRAP_THROW_DISTANCE = 10f;
        /// <summary>Пользователь 2026-10-08: вылет прямой, поэтому падение на всю дальность броска (10 м) — не больше 0.5 м.</summary>
        private const float TRAP_DART_SPEED = 20f;
        private const float TRAP_DART_GRAVITY = -4f;
        private const float TRAP_DART_RADIUS = 0.1f;
        /// <summary>Пользователь 2026-10-08 продлил срок снарядов втрое (было 90).</summary>
        private const int TRAP_DART_LIFETIME_TICKS = 270;
        private const float TRAP_DART_MAX_SUBSTEP = 0.5f;
        private const bool TRAP_DART_HITS_CHARACTERS = false;

        /// <remarks>
        /// Замах короткий — это ответ на чужой удар, — но не короче шести тиков: за три клинок
        /// выбрасывался перед собой за десятую долю секунды и читался телепортом кисти.
        /// </remarks>
        private const int PARRY_WINDUP_TICKS = 6;
        private const int PARRY_ACTIVE_TICKS = 1;

        /// <remarks>
        /// Отход держит стойку ровно столько, сколько открыто окно: активная фаза плюс отход,
        /// 1 + 29 = 30. Стоит поза долей стояния внутри отхода (<c>HoldShare</c> в <c>Parry.asset</c>),
        /// и доля с длиной отхода ходят парой. Разойдутся — поза перестанет означать состояние.
        /// </remarks>
        private const int PARRY_RECOVERY_TICKS = 29;
        private const int PARRY_COOLDOWN_TICKS = 180;
        private const int PARRY_CHARGES = 1;

        /// <remarks>
        /// Окно в секунду, и ловит оно <b>один</b> удар, поэтому длинное окно не превращается
        /// в блок. Восемнадцать и десять тиков уже пробовали — с задержкой сети не успевали.
        /// Для проверки в двух окнах сюда ставили 150; растягивать надо вместе с отходом,
        /// иначе стойка опустится раньше, чем закроется окно.
        /// </remarks>
        private const int PARRY_WINDOW_TICKS = 30;
        private const int PARRY_STAGGER_TICKS = 30;

        /// <summary>Прерывание пилота после прямого попадания по раскрытому планеру: складывает его, тело падает.</summary>
        private const int GLIDER_HIT_STAGGER_TICKS = 30;

        /// <remarks>
        /// Кадры рывка — статус длиной в семь тиков, наложенный на первом тике рывка: ровно прежнее
        /// окно с первого по восьмой тик (<c>IframeStartTick</c> 1, конец 8).
        /// </remarks>
        private const int DODGE_IFRAME_TICKS = 7;

        private const int SPAWN_PROTECTION_TICKS = 60;

        private const float HALF = 0.5f;
        private const byte SINGLE_HIT_ZONE = 0;
        private const float NEUTRAL_DAMAGE_MULTIPLIER = 1f;

        /// <summary>Сторона лука: середина кистей на полном натяжении от точки груди, вправо/вверх/вперёд, м.</summary>
        /// <remarks>
        /// Снята 2026-10-07 с позы лука (BowMotion, начало удержания) штатного персонажа 1.9375 м:
        /// (0.4206, −0.2094, 0.3050). Поза изменится — перемерь <c>BowLaunchOffsetMeasurementTests</c>.
        /// </remarks>
        private static readonly Unity.Mathematics.float3 _arrowLaunchOffset = new Unity.Mathematics.float3(0.421f, -0.209f, 0.305f);

        /// <summary>Собирает весь боевой контент в памяти и связывает его ссылками.</summary>
        /// <remarks>
        /// Порядок — порядок зависимостей: снаряд существует раньше лука, который его выпускает,
        /// зона — раньше снаряда, который её ставит. Собранный граф раскладывает по ассетам
        /// редакторский инструмент, и ссылки переживают раскладку как есть.
        /// </remarks>
        public static CombatCatalogData CreateM5Baseline()
        {
            DamageTypeDefinition physical = Named(DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID), "Physical");

            StatDefinition health = CreateStat(HEALTH_STAT_ID, CombatStatKind.Health, HEALTH_BASE_VALUE, "Health");
            StatDefinition stamina = CreateStat(STAMINA_STAT_ID, CombatStatKind.Stamina, STAMINA_BASE_VALUE, "Stamina");
            StatDefinition moveSpeed = CreateStat(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, MOVE_SPEED, "MoveSpeed");
            StatDefinition damageDealt = CreateStat(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, DAMAGE_MULTIPLIER_BASE, "DamageDealt");
            StatDefinition damageTaken = CreateStat(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, DAMAGE_MULTIPLIER_BASE, "DamageTaken");
            StatDefinition swimSpeedShare = CreateStat(SWIM_SPEED_SHARE_STAT_ID, CombatStatKind.SwimSpeedShare, SWIM_SPEED_SHARE, "SwimSpeedShare");
            StatDefinition maxBreath = CreateStat(MAX_BREATH_STAT_ID, CombatStatKind.MaxBreath, MAX_BREATH_TICKS, "MaxBreath");

            EffectSetDefinition parryStagger = Named(
                EffectSetDefinition.Create(PARRY_STAGGER_EFFECT_SET_ID, new StaggerCombatEffectData(PARRY_STAGGER_TICKS)),
                "ParryStagger"
            );
            EffectSetDefinition gliderHitStagger = Named(
                EffectSetDefinition.Create(GLIDER_HIT_EFFECT_SET_ID, new StaggerCombatEffectData(GLIDER_HIT_STAGGER_TICKS)),
                "GliderHitStagger"
            );

            StatusDefinition burn = CreateBurn(physical);
            StatusDefinition inspiration = CreateInspiration(damageDealt, moveSpeed);
            StatusDefinition markStatus = CreateMarkStatus(damageTaken);
            StatusDefinition leapInvulnerability = CreateInvulnerability(LEAP_INVULNERABILITY_STATUS_ID, LEAP_INVULNERABLE_TICKS, BROKEN_BY_ATTACKING, "LeapInvulnerability");
            StatusDefinition smokeInvulnerability = CreateInvulnerability(SMOKE_INVULNERABILITY_STATUS_ID, SMOKE_SCREEN_INVULNERABLE_TICKS, BROKEN_BY_ATTACKING, "SmokeInvulnerability");
            StatusDefinition invisibility = CreateInvisibility();
            StatusDefinition parryWindow = CreateParryWindow(parryStagger);
            StatusDefinition slow = CreateSlow(moveSpeed);
            StatusDefinition dodgeIframes = CreateInvulnerability(DODGE_IFRAMES_STATUS_ID, DODGE_IFRAME_TICKS, KEPT_WHILE_ATTACKING, "DodgeIframes");
            StatusDefinition spawnProtection = CreateInvulnerability(SPAWN_PROTECTION_STATUS_ID, SPAWN_PROTECTION_TICKS, KEPT_WHILE_ATTACKING, "SpawnProtection");
            StatusDefinition returnHomeShield = CreateInvulnerability(RETURN_HOME_SHIELD_STATUS_ID, RETURN_HOME_SHIELD_TICKS, KEPT_WHILE_ATTACKING, RETURN_HOME_SHIELD_NAME);

            ProjectileDefinition arrow = CreateArrow(physical);
            ProjectileDefinition knife = CreateKnife(physical);
            ZoneDefinition trapZone = CreateTrapZone(physical, slow);
            ZoneDefinition smokeZone = CreateSmokeZone();
            ProjectileDefinition trapDart = CreateTrapDart(trapZone);

            AbilityDefinition kick = CreateKick(physical);
            AbilityDefinition knifeThrow = CreateKnifeThrow(knife);
            AbilityDefinition battleCry = CreateBattleCry(inspiration);
            AbilityDefinition secondWind = CreateSecondWind();
            AbilityDefinition mark = CreateMark(markStatus);
            AbilityDefinition leap = CreateLeap(leapInvulnerability);
            AbilityDefinition smokeScreen = CreateSmokeScreen(smokeInvulnerability, invisibility, smokeZone);
            AbilityDefinition trap = CreateTrap(trapDart);
            AbilityDefinition parry = CreateParry(parryWindow);

            CombatActionDefinition firstStrike = CreateFirstKatanaStrike(physical);
            CombatActionDefinition secondStrike = CreateSecondKatanaStrike(physical);
            CombatActionDefinition thirdStrike = CreateThirdKatanaStrike(physical);
            MeleeWeaponDefinition katana = CreateKatana(firstStrike, secondStrike, thirdStrike);
            CombatActionDefinition bowShot = CreateBowShot(arrow);
            BowWeaponDefinition bow = CreateBow(bowShot);
            CombatActionDefinition wolfBite = CreateWolfBite(physical);
            CombatActionDefinition goblinBowShot = CreateGoblinBowShot(arrow);

            StatusDefinition[] statuses =
            {
                burn,
                inspiration,
                markStatus,
                leapInvulnerability,
                smokeInvulnerability,
                invisibility,
                parryWindow,
                slow,
                dodgeIframes,
                spawnProtection,
                returnHomeShield
            };

            return new CombatCatalogData(
                new[] { kick, knifeThrow, battleCry, secondWind, mark, leap, smokeScreen, trap, parry },
                statuses,
                new[] { health, stamina, moveSpeed, damageDealt, damageTaken, swimSpeedShare, maxBreath },
                new[] { physical },
                new WeaponDefinition[] { katana, bow },
                new[] { arrow, knife, trapDart },
                new[] { trapZone, smokeZone },
                new DodgeDefinition().WithIframeStatus(dodgeIframes),
                new HealthDefinition().WithSpawnProtectionStatus(spawnProtection)
            )
                .WithEffectSets(parryStagger, gliderHitStagger)
                .WithActions(firstStrike, secondStrike, thirdStrike, bowShot, wolfBite, goblinBowShot);
        }

        private static StatDefinition CreateStat(ushort id, CombatStatKind kind, float baseValue, string name)
        {
            return Named(StatDefinition.Create(id, kind, baseValue), name);
        }

        private static ProjectileDefinition CreateArrow(DamageTypeDefinition physical)
        {
            ProjectileDefinition arrow = ProjectileDefinition.Create(
                ARROW_ID,
                ARROW_SPEED,
                ARROW_GRAVITY,
                ARROW_RADIUS,
                new DamageCombatEffectData(ARROW_DAMAGE, physical)
            )
                .WithStraightDistance(ARROW_STRAIGHT_DISTANCE)
                .WithLifetimeTicks(ARROW_LIFETIME_TICKS)
                .WithRestTicks(ARROW_REST_TICKS)
                .WithMaxRestingOnBody(ARROW_MAX_RESTING_ON_BODY)
                .WithMaxSubstep(ARROW_MAX_SUBSTEP)
                .WithLaunchOffset(_arrowLaunchOffset);

            return Named(arrow, "Arrow");
        }

        private static ProjectileDefinition CreateKnife(DamageTypeDefinition physical)
        {
            ProjectileDefinition knife = ProjectileDefinition.Create(
                KNIFE_ID,
                KNIFE_SPEED,
                KNIFE_GRAVITY,
                KNIFE_RADIUS,
                new DamageCombatEffectData(KNIFE_DAMAGE, physical)
            )
                .WithLifetimeTicks(KNIFE_LIFETIME_TICKS)
                .WithMaxSubstep(KNIFE_MAX_SUBSTEP);

            return Named(knife, "Knife");
        }

        private static ZoneDefinition CreateTrapZone(DamageTypeDefinition physical, StatusDefinition slow)
        {
            ZoneDefinition trapZone = ZoneDefinition.Create(
                TRAP_ZONE_ID,
                TRAP_RADIUS,
                TRAP_HEIGHT,
                TRAP_LIFETIME_TICKS,
                TRAP_PERIOD_TICKS
            )
                .WithStayEffects(
                    new DamageCombatEffectData(TRAP_DAMAGE, physical, TRAP_DAMAGE_IS_INDIRECT),
                    new ApplyStatusCombatEffectData(slow)
                );

            return Named(trapZone, "Trap");
        }

        private static ZoneDefinition CreateSmokeZone()
        {
            ZoneDefinition smokeZone = ZoneDefinition.Create(
                SMOKE_ZONE_ID,
                SMOKE_RADIUS,
                SMOKE_HEIGHT,
                SMOKE_SCREEN_INVULNERABLE_TICKS,
                SMOKE_SCREEN_INVULNERABLE_TICKS
            )
                .WithFiresOnSpawn(SMOKE_FIRES_ON_SPAWN)
                .WithSide(CombatTargetSide.Enemies)
                .WithAffectsOwner(SMOKE_AFFECTS_OWNER)
                .WithMaxTargets(CombatRuntimeLimits.TARGET_CAPACITY);

            return Named(smokeZone, "Smoke");
        }

        private static ProjectileDefinition CreateTrapDart(ZoneDefinition trapZone)
        {
            ProjectileDefinition trapDart = ProjectileDefinition.Create(
                TRAP_DART_ID,
                TRAP_DART_SPEED,
                TRAP_DART_GRAVITY,
                TRAP_DART_RADIUS,
                new SpawnZoneCombatEffectData(trapZone)
            )
                .WithLifetimeTicks(TRAP_DART_LIFETIME_TICKS)
                .WithMaxSubstep(TRAP_DART_MAX_SUBSTEP)
                .WithHitsCharacters(TRAP_DART_HITS_CHARACTERS);

            return Named(trapDart, "TrapDart");
        }

        private static StatusDefinition CreateBurn(DamageTypeDefinition physical)
        {
            StatusDefinition burn = StatusDefinition.Create(
                BURN_STATUS_ID,
                BURN_DURATION_TICKS,
                BURN_PERIOD_TICKS,
                new DamageCombatEffectData(BURN_DAMAGE, physical)
            )
                .WithMaxStacks(BURN_MAX_STACKS)
                .WithStackPolicy(StatusStackPolicy.AddStack)
                .WithStackScope(StatusStackScope.PerSource)
                .WithRemoveOnDeath(BURN_REMOVED_ON_DEATH)
                .WithMaximumSourceInstances(BURN_MAX_SOURCES);

            return Named(burn, "Burn");
        }

        private static StatusDefinition CreateInspiration(StatDefinition damageDealt, StatDefinition moveSpeed)
        {
            StatusDefinition inspiration = LastingStatus(INSPIRATION_STATUS_ID, BATTLE_CRY_DURATION_TICKS)
                .WithLastingEffects(
                    new ModifyStatLastingEffectData(damageDealt, NO_ADDITION, BATTLE_CRY_DAMAGE_MULTIPLIER),
                    new ModifyStatLastingEffectData(moveSpeed, NO_ADDITION, BATTLE_CRY_SPEED_MULTIPLIER)
                );

            return Named(inspiration, "Inspiration");
        }

        private static StatusDefinition CreateMarkStatus(StatDefinition damageTaken)
        {
            StatusDefinition mark = LastingStatus(MARK_STATUS_ID, MARK_DURATION_TICKS)
                .WithLastingEffects(new ModifyStatLastingEffectData(damageTaken, NO_ADDITION, MARK_DAMAGE_TAKEN_MULTIPLIER));

            return Named(mark, "Marked");
        }

        private static StatusDefinition CreateInvulnerability(ushort id, int durationTicks, bool isBrokenByAttacking, string name)
        {
            StatusDefinition invulnerability = LastingStatus(id, durationTicks)
                .WithLastingEffects(new InvulnerabilityLastingEffectData(isBrokenByAttacking));

            return Named(invulnerability, name);
        }

        private static StatusDefinition CreateInvisibility()
        {
            StatusDefinition invisibility = LastingStatus(INVISIBILITY_STATUS_ID, SMOKE_SCREEN_INVISIBLE_TICKS)
                .WithLastingEffects(new InvisibilityLastingEffectData());

            return Named(invisibility, "Invisibility");
        }

        private static StatusDefinition CreateParryWindow(EffectSetDefinition reply)
        {
            StatusDefinition parryWindow = LastingStatus(PARRY_STATUS_ID, PARRY_WINDOW_TICKS)
                .WithLastingEffects(new ParryWindowLastingEffectData(reply));

            return Named(parryWindow, "ParryWindow");
        }

        /// <remarks>
        /// Ловушка обновляет замедление каждым своим срабатыванием, и срок чуть длиннее периода:
        /// вышедший из зоны восстанавливает скорость сам, как только статус истечёт.
        /// </remarks>
        private static StatusDefinition CreateSlow(StatDefinition moveSpeed)
        {
            StatusDefinition slow = LastingStatus(SLOW_STATUS_ID, TRAP_SLOW_TICKS)
                .WithLastingEffects(new ModifyStatLastingEffectData(moveSpeed, NO_ADDITION, TRAP_SLOW_MULTIPLIER));

            return Named(slow, "Slow");
        }

        /// <summary>Статус без периодики: только длящиеся эффекты, по экземпляру на источник.</summary>
        private static StatusDefinition LastingStatus(ushort id, int durationTicks)
        {
            return StatusDefinition.Create(id, durationTicks, LASTING_ONLY_PERIOD_TICKS)
                .WithStackPolicy(StatusStackPolicy.RefreshDuration)
                .WithStackScope(StatusStackScope.PerSource)
                .WithMaximumSourceInstances(SINGLE_SOURCE_INSTANCE);
        }

        private static AbilityDefinition CreateKick(DamageTypeDefinition physical)
        {
            CombatHitShapeDefinition kickSector = ForwardSector(KICK_REACH, KICK_ANGLE_DEGREES, KICK_HIT_HEIGHT);

            AbilityDefinition kick = AbilityDefinition.Create(
                KICK_ABILITY_ID,
                new TargetsInVolumeCombatTargetingData(kickSector, KICK_MAX_TARGETS),
                new DamageCombatEffectData(KICK_DAMAGE, physical),
                new KnockbackCombatEffectData(KICK_KNOCKBACK),
                new StaggerCombatEffectData(KICK_STAGGER_TICKS)
            )
                .WithCooldownTicks(KICK_COOLDOWN_TICKS)
                .WithMaxCharges(KICK_CHARGES)
                .WithWindupTicks(KICK_WINDUP_TICKS)
                .WithActiveTicks(KICK_ACTIVE_TICKS)
                .WithRecoveryTicks(KICK_RECOVERY_TICKS);

            return Named(kick, "Kick");
        }

        private static AbilityDefinition CreateKnifeThrow(ProjectileDefinition knife)
        {
            AbilityDefinition knifeThrow = AbilityDefinition.Create(
                KNIFE_THROW_ABILITY_ID,
                new DirectionCombatTargetingData(KNIFE_THROW_DISTANCE),
                new SpawnProjectileCombatEffectData(knife)
            )
                .WithCooldownTicks(KNIFE_THROW_COOLDOWN_TICKS)
                .WithMaxCharges(KNIFE_THROW_CHARGES)
                .WithWindupTicks(KNIFE_THROW_WINDUP_TICKS)
                .WithActiveTicks(KNIFE_THROW_ACTIVE_TICKS)
                .WithRecoveryTicks(KNIFE_THROW_RECOVERY_TICKS);

            return Named(knifeThrow, "KnifeThrow");
        }

        private static AbilityDefinition CreateBattleCry(StatusDefinition inspiration)
        {
            RadialAroundSelfCombatTargetingData alliesAround = new RadialAroundSelfCombatTargetingData(
                BATTLE_CRY_RADIUS,
                CombatRuntimeLimits.TARGET_CAPACITY,
                CombatTargetSide.Allies,
                BATTLE_CRY_INCLUDES_SELF
            );

            AbilityDefinition battleCry = AbilityDefinition.Create(
                BATTLE_CRY_ABILITY_ID,
                alliesAround,
                new ApplyStatusCombatEffectData(inspiration)
            )
                .WithCooldownTicks(BATTLE_CRY_COOLDOWN_TICKS)
                .WithMaxCharges(BATTLE_CRY_CHARGES)
                .WithWindupTicks(BATTLE_CRY_WINDUP_TICKS)
                .WithActiveTicks(BATTLE_CRY_ACTIVE_TICKS)
                .WithRecoveryTicks(BATTLE_CRY_RECOVERY_TICKS);

            return Named(battleCry, "BattleCry");
        }

        private static AbilityDefinition CreateSecondWind()
        {
            AbilityDefinition secondWind = AbilityDefinition.Create(
                SECOND_WIND_ABILITY_ID,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(SECOND_WIND_HEAL),
                new CleanseCombatEffectData()
            )
                .WithCooldownTicks(SECOND_WIND_COOLDOWN_TICKS)
                .WithMaxCharges(SECOND_WIND_CHARGES)
                .WithWindupTicks(SECOND_WIND_WINDUP_TICKS)
                .WithActiveTicks(SECOND_WIND_ACTIVE_TICKS)
                .WithRecoveryTicks(SECOND_WIND_RECOVERY_TICKS);

            return Named(secondWind, "SecondWind");
        }

        private static AbilityDefinition CreateMark(StatusDefinition markStatus)
        {
            AbilityDefinition mark = AbilityDefinition.Create(
                MARK_ABILITY_ID,
                new AimedTargetCombatTargetingData(MARK_REACH),
                new ApplyStatusCombatEffectData(markStatus)
            )
                .WithCooldownTicks(MARK_COOLDOWN_TICKS)
                .WithMaxCharges(MARK_CHARGES)
                .WithWindupTicks(MARK_WINDUP_TICKS)
                .WithActiveTicks(MARK_ACTIVE_TICKS)
                .WithRecoveryTicks(MARK_RECOVERY_TICKS);

            return Named(mark, "Mark");
        }

        private static AbilityDefinition CreateLeap(StatusDefinition leapInvulnerability)
        {
            AbilityDefinition leap = AbilityDefinition.Create(
                LEAP_ABILITY_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(leapInvulnerability)
            )
                .WithCooldownTicks(LEAP_COOLDOWN_TICKS)
                .WithMaxCharges(LEAP_CHARGES)
                .WithWindupTicks(LEAP_WINDUP_TICKS)
                .WithActiveTicks(LEAP_ACTIVE_TICKS)
                .WithRecoveryTicks(LEAP_RECOVERY_TICKS)
                .WithSelfImpulse(new AbilitySelfImpulse(LEAP_SPEED, LEAP_LIFT_SHARE, LEAP_AWAY_FROM_AIM));

            return Named(leap, "Leap");
        }

        private static AbilityDefinition CreateSmokeScreen(
            StatusDefinition smokeInvulnerability,
            StatusDefinition invisibility,
            ZoneDefinition smokeZone
        )
        {
            AbilityDefinition smokeScreen = AbilityDefinition.Create(
                SMOKE_SCREEN_ABILITY_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(smokeInvulnerability),
                new ApplyStatusCombatEffectData(invisibility),
                new SpawnZoneCombatEffectData(smokeZone)
            )
                .WithCooldownTicks(SMOKE_SCREEN_COOLDOWN_TICKS)
                .WithMaxCharges(SMOKE_SCREEN_CHARGES)
                .WithWindupTicks(SMOKE_SCREEN_WINDUP_TICKS)
                .WithActiveTicks(SMOKE_SCREEN_ACTIVE_TICKS)
                .WithRecoveryTicks(SMOKE_SCREEN_RECOVERY_TICKS);

            return Named(smokeScreen, "SmokeScreen");
        }

        private static AbilityDefinition CreateTrap(ProjectileDefinition trapDart)
        {
            AbilityDefinition trap = AbilityDefinition.Create(
                TRAP_ABILITY_ID,
                new DirectionCombatTargetingData(TRAP_THROW_DISTANCE),
                new SpawnProjectileCombatEffectData(trapDart)
            )
                .WithCooldownTicks(TRAP_COOLDOWN_TICKS)
                .WithMaxCharges(TRAP_CHARGES)
                .WithWindupTicks(TRAP_WINDUP_TICKS)
                .WithActiveTicks(TRAP_ACTIVE_TICKS)
                .WithRecoveryTicks(TRAP_RECOVERY_TICKS);

            return Named(trap, "Trap");
        }

        private static AbilityDefinition CreateParry(StatusDefinition parryWindow)
        {
            AbilityDefinition parry = AbilityDefinition.Create(
                PARRY_ABILITY_ID,
                new SelfCombatTargetingData(),
                new ApplyStatusCombatEffectData(parryWindow)
            )
                .WithCooldownTicks(PARRY_COOLDOWN_TICKS)
                .WithMaxCharges(PARRY_CHARGES)
                .WithWindupTicks(PARRY_WINDUP_TICKS)
                .WithActiveTicks(PARRY_ACTIVE_TICKS)
                .WithRecoveryTicks(PARRY_RECOVERY_TICKS);

            return Named(parry, "Parry");
        }

        private static CombatActionDefinition CreateFirstKatanaStrike(DamageTypeDefinition physical)
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(
                KATANA_FIRST_STRIKE_ID,
                KatanaCut(FIRST_KATANA_REACH, FIRST_KATANA_ANGLE_DEGREES, FIRST_KATANA_DAMAGE, physical)
            )
                .WithWindupTicks(FIRST_WINDUP_TICKS)
                .WithActiveTicks(FIRST_ACTIVE_TICKS)
                .WithRecoveryTicks(FIRST_RECOVERY_TICKS)
                .WithFinishTicks(FIRST_FINISH_TICKS)
                .WithHoldRules(new ContinueComboHoldRuleData())
                .WithUsableInWater();

            return Named(strike, "KatanaStrike1");
        }

        private static CombatActionDefinition CreateSecondKatanaStrike(DamageTypeDefinition physical)
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(
                KATANA_SECOND_STRIKE_ID,
                KatanaCut(SECOND_KATANA_REACH, SECOND_KATANA_ANGLE_DEGREES, SECOND_KATANA_DAMAGE, physical)
            )
                .WithWindupTicks(SECOND_WINDUP_TICKS)
                .WithActiveTicks(SECOND_ACTIVE_TICKS)
                .WithRecoveryTicks(SECOND_RECOVERY_TICKS)
                .WithFinishTicks(SECOND_FINISH_TICKS)
                .WithHoldRules(new ContinueComboHoldRuleData())
                .WithUsableInWater();

            return Named(strike, "KatanaStrike2");
        }

        private static CombatActionDefinition CreateThirdKatanaStrike(DamageTypeDefinition physical)
        {
            CombatActionDefinition strike = CombatActionDefinition.Create(
                KATANA_THIRD_STRIKE_ID,
                KatanaCut(THIRD_KATANA_REACH, THIRD_KATANA_ANGLE_DEGREES, THIRD_KATANA_DAMAGE, physical)
            )
                .WithWindupTicks(THIRD_WINDUP_TICKS)
                .WithActiveTicks(THIRD_ACTIVE_TICKS)
                .WithRecoveryTicks(THIRD_RECOVERY_TICKS)
                .WithFinishTicks(THIRD_FINISH_TICKS)
                .WithHoldRules(new ContinueComboHoldRuleData())
                .WithUsableInWater();

            return Named(strike, "KatanaStrike3");
        }

        /// <summary>Рез катаны: всю активную фазу объём удара бьёт каждую цель один раз.</summary>
        private static ActionInstructionData KatanaCut(float reach, float fullAngleDegrees, float damage, DamageTypeDefinition physical)
        {
            return new ActionInstructionData(
                new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                new StrikeVolumeCombatTargetingData(KatanaStrikeShape(reach, fullAngleDegrees)),
                new DamageCombatEffectData(damage, physical)
            );
        }

        private static MeleeWeaponDefinition CreateKatana(
            CombatActionDefinition firstStrike,
            CombatActionDefinition secondStrike,
            CombatActionDefinition thirdStrike
        )
        {
            MeleeWeaponDefinition katana = MeleeWeaponDefinition.Create(
                KATANA_ID,
                new ComboStrike(firstStrike, FIRST_CONTINUE_WINDOW_TICKS),
                new ComboStrike(secondStrike, SECOND_CONTINUE_WINDOW_TICKS),
                new ComboStrike(thirdStrike, THIRD_CONTINUE_WINDOW_TICKS)
            );

            return Named(katana, "Katana");
        }

        /// <summary>Выстрел лука: нажатие натягивает, удержание копит заряд, отпускание отменяет слабый выстрел или выпускает стрелу.</summary>
        private static CombatActionDefinition CreateBowShot(ProjectileDefinition arrow)
        {
            CombatActionDefinition shot = CombatActionDefinition.Create(
                BOW_SHOT_ID,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, BOW_ARROW_DELAY_TICKS),
                    new SelfCombatTargetingData(),
                    new ChargedShotCombatEffectData(
                        arrow,
                        BOW_MIN_SPEED,
                        BOW_MAX_SPEED,
                        BOW_MIN_DAMAGE_MULTIPLIER,
                        BOW_MAX_DAMAGE_MULTIPLIER
                    )
                )
            )
                .WithWindupTicks(BOW_WINDUP_TICKS)
                .WithActiveTicks(BOW_RELEASE_TICKS)
                .WithRecoveryTicks(BOW_RECOVERY_TICKS)
                .WithHoldRules(new ChargeHoldRuleData(BOW_MIN_DRAW_TICKS, BOW_MAX_DRAW_TICKS, BOW_MOVEMENT_MULTIPLIER))
                .WithReleaseRules(
                    new CancelBelowChargeReleaseRuleData(BOW_MIN_DRAW_TICKS),
                    new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active)
                )
                .WithUsableInWater();

            return Named(shot, "BowShot");
        }

        /// <summary>Укус зверя: один раз в начале активной фазы берёт ближайшего врага перед мордой.</summary>
        /// <remarks>
        /// Выбор целей по стороне, а не объём удара, как у катаны: у объёма удара стороны нет, и укус
        /// задел бы зверя из своей стаи. Ловит его парирование так же, как удар игрока.
        /// </remarks>
        private static CombatActionDefinition CreateWolfBite(DamageTypeDefinition physical)
        {
            CombatHitShapeDefinition jaws = ForwardSector(WOLF_BITE_REACH, WOLF_BITE_ANGLE_DEGREES, WOLF_BITE_HEIGHT);

            CombatActionDefinition bite = CombatActionDefinition.Create(
                WOLF_BITE_ID,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, WOLF_BITE_DELAY_TICKS),
                    new TargetsInVolumeCombatTargetingData(jaws, WOLF_BITE_MAX_TARGETS, CombatTargetSide.Enemies),
                    new DamageCombatEffectData(WOLF_BITE_DAMAGE, physical)
                )
            )
                .WithWindupTicks(WOLF_BITE_WINDUP_TICKS)
                .WithActiveTicks(WOLF_BITE_ACTIVE_TICKS)
                .WithRecoveryTicks(WOLF_BITE_RECOVERY_TICKS)
                .WithFinishTicks(WOLF_BITE_FINISH_TICKS)
                .WithUsableInWater();

            return Named(bite, "WolfBite");
        }

        private static CombatActionDefinition CreateGoblinBowShot(ProjectileDefinition arrow)
        {
            CombatActionDefinition shot = CombatActionDefinition.Create(
                GOBLIN_BOW_SHOT_ID,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, 0),
                    new TrackedProjectileCombatTargetingData(arrow)
                        .WithLead(GOBLIN_LEAD_SHARE, GOBLIN_MAX_LEAD_TICKS)
                        .WithBodyAim(GOBLIN_HEAD_AIM_CHANCE, GOBLIN_AIM_OFFSET_SHARE),
                    new SpawnProjectileCombatEffectData(arrow)
                )
            )
                .WithWindupTicks(GOBLIN_DRAW_TICKS)
                .WithActiveTicks(GOBLIN_RELEASE_TICKS)
                .WithRecoveryTicks(GOBLIN_RECOVERY_TICKS)
                .WithFinishTicks(GOBLIN_FINISH_TICKS)
                .WithUsableInWater();

            return Named(shot, "GoblinBowShot");
        }

        private static BowWeaponDefinition CreateBow(CombatActionDefinition shot)
        {
            BowWeaponDefinition bow = BowWeaponDefinition.Create(BOW_ID, shot);

            return Named(bow, "Bow");
        }

        /// <summary>Даёт определению имя, под которым оно ляжет в файл ассета.</summary>
        /// <remarks>
        /// Имя живёт рядом с числами: редакторский инструмент только раскладывает по файлам
        /// то, что собрал этот класс. В хэш имя не входит.
        /// </remarks>
        private static T Named<T>(T definition, string name) where T : CombatDefinition
        {
            definition.name = name;

            return definition;
        }

        /// <summary>Сектор перед исполнителем произвольной высоты: телесные способности бьют не клинком.</summary>
        /// <remarks>
        /// Отдельно от <see cref="KatanaStrikeShape"/>: у катаны высота привязана к росту
        /// персонажа и одинакова у всех ударов, а у пинка и метки своя.
        /// </remarks>
        private static CombatHitShapeDefinition ForwardSector(float distance, float fullAngleDegrees, float height)
        {
            return new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                Vector3.zero,
                distance,
                height,
                fullAngleDegrees * HALF,
                SINGLE_HIT_ZONE,
                NEUTRAL_DAMAGE_MULTIPLIER
            );
        }

        private static CombatHitShapeDefinition KatanaStrikeShape(float distance, float fullAngleDegrees)
        {
            return ForwardSector(distance, fullAngleDegrees, KATANA_HIT_HEIGHT);
        }
    }
}
