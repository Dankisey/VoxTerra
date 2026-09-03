namespace _Project.Code.Shared.Combat
{
    /// <summary>Стартовый контент M5. Числа живут здесь, пока не записаны в asset один раз.</summary>
    public static class CombatCatalogDefaults
    {
        private const ushort PHYSICAL_DAMAGE_TYPE_ID = 1;
        private const ushort KATANA_ID = 1;
        private const ushort BOW_ID = 2;
        private const ushort ARROW_ID = 1;
        private const ushort BURN_STATUS_ID = 1;

        private const ushort KATANA_FIRST_ANIMATION_ID = 1;
        private const ushort KATANA_SECOND_ANIMATION_ID = 2;
        private const ushort KATANA_THIRD_ANIMATION_ID = 3;
        private const ushort BOW_DRAW_ANIMATION_ID = 4;
        private const ushort BOW_RELEASE_ANIMATION_ID = 5;
        private const ushort ARROW_IMPACT_ANIMATION_ID = 6;
        private const ushort DODGE_ANIMATION_ID = 7;
        private const ushort DASH_STRIKE_ANIMATION_ID = 8;
        private const ushort SHOCKWAVE_ANIMATION_ID = 9;
        private const ushort HEAL_ANIMATION_ID = 10;

        private const ushort DASH_STRIKE_ABILITY_ID = 1;
        private const ushort SHOCKWAVE_ABILITY_ID = 2;
        private const ushort HEAL_ABILITY_ID = 3;

        private const ushort HEALTH_STAT_ID = 1;
        private const ushort STAMINA_STAT_ID = 2;
        private const ushort MOVE_SPEED_STAT_ID = 3;

        /// <remarks>
        /// <b>Тайминги разложены по правилу «медленный замах, мгновенный рез, короткий отход,
        /// длинная фиксация».</b> Импакт берётся из контраста скоростей, а не из длины удара:
        /// замах читается как намерение, активная фаза проходит за два-три тика, отход
        /// тормозит клинок, а фиксация держит финальную позу — именно она и продаёт вес.
        /// Числа считаны при 30 Гц с расхожего ориентира анимации ближнего боя: полный лёгкий
        /// удар 20–35 кадров при 30 fps, тяжёлый — больше, и окно продолжения открывается
        /// примерно на 70% хвоста. Прежние 4/2/6 давали 12 тиков на весь удар, то есть были
        /// вдвое короче нижней границы, и снаружи читались как отмахивание.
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
        /// В фиксацию последнего удара входит ното: одиннадцать тиков финальная поза просто
        /// стоит, и последние четыре кисть уводит клинок в ножны. Пауза и само убирание
        /// правятся раздельно — доля стояния живёт в каталоге отображения, а общая длина
        /// здесь. Убирать сразу нельзя: импакт не успевает возникнуть, а его уже глушат;
        /// убирать долго тоже нельзя — пауза уже кончилась, и клинок просто едет.
        /// Окно продолжения при этом почти закрыто: перезапуск связки идёт из ножен, и начать
        /// его раньше, чем клинок в них лёг, значит показать телепорт модели.
        /// </remarks>
        private const int THIRD_FINISH_TICKS = 15;

        /// <remarks>
        /// Окно продолжения отсчитывается <b>от конца фиксации</b>, и разница между фиксацией
        /// и окном — это те пять-шесть тиков, которые персонаж обязан простоять в финальной
        /// позе даже при спаме. Меньше — и поза не читается, больше — и связка начинает
        /// ощущаться вязкой. Ждать нажатие обязан буфер
        /// (<see cref="CombatCatalogData.InputBufferTicks"/>), а не окно: широкое окно уже
        /// пробовали, и удары налезали друг на друга.
        /// </remarks>
        private const int FIRST_CONTINUE_WINDOW_TICKS = 13;
        private const int SECOND_CONTINUE_WINDOW_TICKS = 13;
        private const int THIRD_CONTINUE_WINDOW_TICKS = 2;

        private const int BOW_MIN_DRAW_TICKS = 6;
        private const int BOW_MAX_DRAW_TICKS = 30;
        private const int BOW_RELEASE_TICKS = 1;
        private const int BOW_RECOVERY_TICKS = 8;
        private const int ARROW_LIFETIME_TICKS = 90;
        private const int BURN_DURATION_TICKS = 90;
        private const int BURN_PERIOD_TICKS = 15;
        private const int BURN_MAX_STACKS = 10;
        private const int BURN_MAX_SOURCES = 4;
        private const int DASH_STRIKE_COOLDOWN_TICKS = 90;
        private const int SHOCKWAVE_COOLDOWN_TICKS = 150;
        private const int HEAL_COOLDOWN_TICKS = 180;

        /// <remarks>
        /// <b>Фазы способностей разложены по тому же правилу, что и удары катаны</b>, и по той
        /// же причине: прежние умолчания 3/1/6 давали десять тиков на всё действие, то есть
        /// треть секунды, — за это время поза не успевает прочитаться и снаружи выглядит
        /// подёргиванием. Замах у волны самый длинный: клинок обходит тело и уходит за голову,
        /// и этот обход и есть предупреждение противнику. Отход длиннее замаха у всех трёх —
        /// именно он делает способность коммитной.
        /// </remarks>
        private const int DASH_STRIKE_WINDUP_TICKS = 5;
        private const int DASH_STRIKE_ACTIVE_TICKS = 3;
        private const int DASH_STRIKE_RECOVERY_TICKS = 10;
        private const int SHOCKWAVE_WINDUP_TICKS = 9;
        private const int SHOCKWAVE_ACTIVE_TICKS = 2;
        private const int SHOCKWAVE_RECOVERY_TICKS = 12;
        private const int HEAL_WINDUP_TICKS = 7;
        private const int HEAL_ACTIVE_TICKS = 2;
        private const int HEAL_RECOVERY_TICKS = 12;

        /// <remarks>
        /// Досягаемость удара считается от клинка, а не назначается на глаз: у катаны
        /// в 1.84 м кончик уходит от центра персонажа примерно на полтора метра, и конус,
        /// который короче клинка, означал бы меч, проходящий сквозь цель без урона.
        /// Числа сняты с активной фазы <b>процедурного</b> движения удара и закреплены тестом:
        /// Считается только кончик, смотрящий <b>вперёд</b>: занесённый за спину клинок тоже
        /// даёт большой радиус, но конус попадания смотрит вперёд, и мерить по нему нельзя.
        /// </remarks>
        private const float FIRST_KATANA_REACH = 1.98f;
        private const float SECOND_KATANA_REACH = 2.02f;
        private const float THIRD_KATANA_REACH = 2.11f;

        private const float FIRST_KATANA_DAMAGE = 20f;
        private const float SECOND_KATANA_DAMAGE = 25f;
        private const float THIRD_KATANA_DAMAGE = 35f;
        private const float ARROW_DAMAGE = 15f;
        private const float ARROW_SPEED = 30f;
        private const float GRAVITY = -25f;
        private const float ARROW_RADIUS = 0.05f;
        private const float BOW_MOVEMENT_MULTIPLIER = 0.5f;
        private const float BOW_MIN_SPEED = 16f;
        private const float BOW_MAX_SPEED = 30f;
        private const float BOW_MIN_DAMAGE_MULTIPLIER = 0.5f;
        private const float BOW_MAX_DAMAGE_MULTIPLIER = 1f;
        private const float ARROW_MAX_SUBSTEP = 0.5f;
        private const float DASH_STRIKE_DAMAGE = 25f;
        private const float SHOCKWAVE_DAMAGE = 20f;
        private const float HEAL_AMOUNT = 25f;
        private const float BURN_DAMAGE = 2f;
        private const float MAX_AIM_DISTANCE = 8f;
        private const int DASH_STRIKE_CHARGES = 2;
        private const int SHOCKWAVE_CHARGES = 1;
        private const int HEAL_CHARGES = 1;
        private const float SHOCKWAVE_RADIUS = 3f;
        private const float SHOCKWAVE_KNOCKBACK = 8f;
        private const float DASH_STRIKE_DISTANCE = 2.5f;
        private const float DASH_STRIKE_RADIUS = 1.25f;
        private const float MOVE_SPEED = 6f;

        /// <summary>Высота ударного сектора катаны: 1.5 м прежней арматуры, умноженные на 32/27.</summary>
        private const float KATANA_HIT_HEIGHT = 1.7778f;

        /// <summary>
        /// Собирает весь боевой контент в памяти и связывает его ссылками.
        /// </summary>
        /// <remarks>
        /// Порядок здесь — это порядок зависимостей, а не вкусовщина: анимация обязана
        /// существовать раньше удара, который на неё ссылается, снаряд — раньше лука,
        /// который его выпускает. Собранный граф потом раскладывается по ассетам
        /// редакторским инструментом, и ссылки переживают раскладку как есть.
        ///
        /// <b>Числа живут в коде, а ассет остаётся производным.</b> Тогда переезд,
        /// переименование или дробление ассетов не теряет ни одного определения: файлы
        /// собираются заново. Обратный порядок — набрать значения руками в инспекторе
        /// и хранить их только там — ровно то, из-за чего однажды разъехались четыре числа
        /// боя. Подобрал число в инспекторе — перенеси его сюда той же задачей.
        /// </remarks>
        public static CombatCatalogData CreateM5Baseline()
        {
            CombatAnimationDefinition katanaFirst = Named(CombatAnimationDefinition.Create(KATANA_FIRST_ANIMATION_ID), "KatanaFirstStrike");
            CombatAnimationDefinition katanaSecond = Named(CombatAnimationDefinition.Create(KATANA_SECOND_ANIMATION_ID), "KatanaSecondStrike");
            CombatAnimationDefinition katanaThird = Named(CombatAnimationDefinition.Create(KATANA_THIRD_ANIMATION_ID), "KatanaThirdStrike");
            CombatAnimationDefinition bowDraw = Named(CombatAnimationDefinition.Create(BOW_DRAW_ANIMATION_ID), "BowDraw");
            CombatAnimationDefinition bowRelease = Named(CombatAnimationDefinition.Create(BOW_RELEASE_ANIMATION_ID), "BowRelease");
            CombatAnimationDefinition arrowImpact = Named(CombatAnimationDefinition.Create(ARROW_IMPACT_ANIMATION_ID), "ArrowImpact");
            CombatAnimationDefinition dodge = Named(CombatAnimationDefinition.Create(DODGE_ANIMATION_ID), "Dodge");
            CombatAnimationDefinition dashStrikeAnimation = Named(CombatAnimationDefinition.Create(DASH_STRIKE_ANIMATION_ID), "DashStrike");
            CombatAnimationDefinition shockwaveAnimation = Named(CombatAnimationDefinition.Create(SHOCKWAVE_ANIMATION_ID), "Shockwave");
            CombatAnimationDefinition healAnimation = Named(CombatAnimationDefinition.Create(HEAL_ANIMATION_ID), "Heal");

            DamageTypeDefinition physical = Named(DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID), "Physical");

            StatDefinition health = Named(StatDefinition.Create(HEALTH_STAT_ID, CombatStatKind.Health, 100f), "Health");
            StatDefinition stamina = Named(StatDefinition.Create(STAMINA_STAT_ID, CombatStatKind.Stamina, 100f), "Stamina");
            StatDefinition moveSpeed = Named(StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, MOVE_SPEED), "MoveSpeed");

            ProjectileDefinition arrow = Named(ProjectileDefinition.Create(
                ARROW_ID,
                arrowImpact,
                ARROW_SPEED,
                GRAVITY,
                ARROW_RADIUS,
                ARROW_LIFETIME_TICKS,
                ARROW_MAX_SUBSTEP,
                new DamageCombatEffectData(ARROW_DAMAGE, physical)), "Arrow");

            StatusDefinition burn = Named(StatusDefinition.Create(
                BURN_STATUS_ID,
                arrowImpact,
                BURN_DURATION_TICKS,
                BURN_PERIOD_TICKS,
                BURN_MAX_STACKS,
                StatusStackPolicy.AddStack,
                StatusStackScope.PerSource,
                true,
                BURN_MAX_SOURCES,
                new DamageCombatEffectData(BURN_DAMAGE, physical)), "Burn");

            AbilityDefinition dashStrike = Named(AbilityDefinition.Create(
                DASH_STRIKE_ABILITY_ID,
                dashStrikeAnimation,
                DASH_STRIKE_COOLDOWN_TICKS,
                DASH_STRIKE_CHARGES,
                DASH_STRIKE_WINDUP_TICKS,
                DASH_STRIKE_ACTIVE_TICKS,
                DASH_STRIKE_RECOVERY_TICKS,
                new TargetsInVolumeCombatTargetingData(KatanaStrikeShape(DASH_STRIKE_DISTANCE, 80f), 4),
                new DamageCombatEffectData(DASH_STRIKE_DAMAGE, physical)), "DashStrike");

            AbilityDefinition shockwave = Named(AbilityDefinition.Create(
                SHOCKWAVE_ABILITY_ID,
                shockwaveAnimation,
                SHOCKWAVE_COOLDOWN_TICKS,
                SHOCKWAVE_CHARGES,
                SHOCKWAVE_WINDUP_TICKS,
                SHOCKWAVE_ACTIVE_TICKS,
                SHOCKWAVE_RECOVERY_TICKS,
                new RadialAroundSelfCombatTargetingData(SHOCKWAVE_RADIUS),
                new DamageCombatEffectData(SHOCKWAVE_DAMAGE, physical),
                new KnockbackCombatEffectData(SHOCKWAVE_KNOCKBACK)), "Shockwave");

            AbilityDefinition heal = Named(AbilityDefinition.Create(
                HEAL_ABILITY_ID,
                healAnimation,
                HEAL_COOLDOWN_TICKS,
                HEAL_CHARGES,
                HEAL_WINDUP_TICKS,
                HEAL_ACTIVE_TICKS,
                HEAL_RECOVERY_TICKS,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(HEAL_AMOUNT)), "Heal");

            MeleeWeaponDefinition katana = Named(MeleeWeaponDefinition.Create(
                KATANA_ID,
                new CombatActionTiming(
                    katanaFirst,
                    FIRST_WINDUP_TICKS,
                    FIRST_ACTIVE_TICKS,
                    FIRST_RECOVERY_TICKS,
                    FIRST_FINISH_TICKS,
                    FIRST_CONTINUE_WINDOW_TICKS,
                    KatanaStrikeShape(FIRST_KATANA_REACH, 100f),
                    new DamageCombatEffectData(FIRST_KATANA_DAMAGE, physical)),
                new CombatActionTiming(
                    katanaSecond,
                    SECOND_WINDUP_TICKS,
                    SECOND_ACTIVE_TICKS,
                    SECOND_RECOVERY_TICKS,
                    SECOND_FINISH_TICKS,
                    SECOND_CONTINUE_WINDOW_TICKS,
                    KatanaStrikeShape(SECOND_KATANA_REACH, 115f),
                    new DamageCombatEffectData(SECOND_KATANA_DAMAGE, physical)),
                new CombatActionTiming(
                    katanaThird,
                    THIRD_WINDUP_TICKS,
                    THIRD_ACTIVE_TICKS,
                    THIRD_RECOVERY_TICKS,
                    THIRD_FINISH_TICKS,
                    THIRD_CONTINUE_WINDOW_TICKS,
                    KatanaStrikeShape(THIRD_KATANA_REACH, 130f),
                    new DamageCombatEffectData(THIRD_KATANA_DAMAGE, physical))), "Katana");

            BowWeaponDefinition bow = Named(BowWeaponDefinition.Create(
                BOW_ID,
                bowDraw,
                arrow,
                BOW_MIN_DRAW_TICKS,
                BOW_MAX_DRAW_TICKS,
                BOW_MOVEMENT_MULTIPLIER,
                BOW_MIN_SPEED,
                BOW_MAX_SPEED,
                BOW_MIN_DAMAGE_MULTIPLIER,
                BOW_MAX_DAMAGE_MULTIPLIER,
                BOW_RELEASE_TICKS,
                BOW_RECOVERY_TICKS), "Bow");

            return new CombatCatalogData(
                new[] { dashStrike, shockwave, heal },
                new[] { burn },
                new[] { health, stamina, moveSpeed },
                new[] { physical },
                new[]
                {
                    katanaFirst, katanaSecond, katanaThird, bowDraw, bowRelease,
                    arrowImpact, dodge, dashStrikeAnimation, shockwaveAnimation, healAnimation
                },
                new WeaponDefinition[] { katana, bow },
                new[] { arrow },
                DodgeDefinition.Default);
        }

        /// <summary>Даёт определению имя, под которым оно ляжет в файл ассета.</summary>
        /// <remarks>
        /// Имя живёт рядом с числами, а не в редакторском инструменте: инструмент только
        /// раскладывает по файлам то, что собрал этот класс, и придумывать имена ему неоткуда.
        /// В хэш имя не входит — на симуляцию оно не влияет.
        /// </remarks>
        private static T Named<T>(T definition, string name) where T : CombatDefinition
        {
            definition.name = name;

            return definition;
        }

        /// <remarks>
        /// Высота сектора привязана к росту персонажа: при пересборке арматуры с 27 арт-вокселей
        /// на 32 все набранные против тела метры умножились на 32/27, и эта высота вместе с ними.
        /// Число живёт здесь и в ассете боевого каталога; расхождение между ними ловится
        /// сравнением хэшей, а не глазами.
        /// </remarks>
        private static CombatHitShapeDefinition KatanaStrikeShape(float distance, float fullAngleDegrees)
        {
            return new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                new UnityEngine.Vector3(0f, 0f, 0f),
                distance,
                KATANA_HIT_HEIGHT,
                fullAngleDegrees * 0.5f,
                0,
                1f);
        }
    }
}
