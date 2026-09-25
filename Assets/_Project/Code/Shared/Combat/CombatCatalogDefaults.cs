namespace _Project.Code.Shared.Combat
{
    /// <summary>Стартовый контент M5. Числа живут здесь, пока не записаны в asset один раз.</summary>
    public static class CombatCatalogDefaults
    {
        private const ushort PHYSICAL_DAMAGE_TYPE_ID = 1;
        private const ushort KATANA_ID = 1;
        private const ushort BOW_ID = 2;
        private const ushort ARROW_ID = 1;
        private const ushort KNIFE_ID = 2;
        private const ushort TRAP_DART_ID = 3;
        private const ushort BURN_STATUS_ID = 1;

        private const ushort KICK_ABILITY_ID = 1;
        private const ushort KNIFE_THROW_ABILITY_ID = 2;
        private const ushort BATTLE_CRY_ABILITY_ID = 3;
        private const ushort SECOND_WIND_ABILITY_ID = 4;
        private const ushort MARK_ABILITY_ID = 5;
        private const ushort LEAP_ABILITY_ID = 6;
        private const ushort SMOKE_SCREEN_ABILITY_ID = 7;
        private const ushort TRAP_ABILITY_ID = 8;
        private const ushort TRAP_ZONE_ID = 1;
        private const ushort SMOKE_ZONE_ID = 2;
        private const ushort PARRY_ABILITY_ID = 9;

        private const ushort HEALTH_STAT_ID = 1;
        private const ushort STAMINA_STAT_ID = 2;
        private const ushort MOVE_SPEED_STAT_ID = 3;
        private const ushort DAMAGE_DEALT_STAT_ID = 4;
        private const ushort DAMAGE_TAKEN_STAT_ID = 5;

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
        private const int KICK_COOLDOWN_TICKS = 120;
        private const int KNIFE_THROW_COOLDOWN_TICKS = 60;
        private const int BATTLE_CRY_COOLDOWN_TICKS = 450;
        private const int SECOND_WIND_COOLDOWN_TICKS = 600;
        private const int MARK_COOLDOWN_TICKS = 240;
        private const int LEAP_COOLDOWN_TICKS = 240;
        private const int SMOKE_SCREEN_COOLDOWN_TICKS = 360;
        private const int TRAP_COOLDOWN_TICKS = 300;
        private const int PARRY_COOLDOWN_TICKS = 180;

        /// <remarks>
        /// <b>Фазы способностей разложены по тому же правилу, что и удары катаны</b>, и по той
        /// же причине: прежние умолчания 3/1/6 давали десять тиков на всё действие, то есть
        /// треть секунды, — за это время поза не успевает прочитаться и снаружи выглядит
        /// подёргиванием. Замах у волны самый длинный: клинок обходит тело и уходит за голову,
        /// и этот обход и есть предупреждение противнику. Отход длиннее замаха у всех трёх —
        /// именно он делает способность коммитной.
        /// </remarks>
        private const int KICK_WINDUP_TICKS = 5;
        private const int KICK_ACTIVE_TICKS = 2;
        private const int KICK_RECOVERY_TICKS = 12;
        private const int KNIFE_THROW_WINDUP_TICKS = 6;
        private const int KNIFE_THROW_ACTIVE_TICKS = 1;
        private const int KNIFE_THROW_RECOVERY_TICKS = 10;
        private const int BATTLE_CRY_WINDUP_TICKS = 8;
        private const int BATTLE_CRY_ACTIVE_TICKS = 1;
        private const int BATTLE_CRY_RECOVERY_TICKS = 14;
        private const int SECOND_WIND_WINDUP_TICKS = 7;
        private const int SECOND_WIND_ACTIVE_TICKS = 1;
        private const int SECOND_WIND_RECOVERY_TICKS = 14;
        private const int MARK_WINDUP_TICKS = 5;
        private const int MARK_ACTIVE_TICKS = 1;
        private const int MARK_RECOVERY_TICKS = 9;

        /// <remarks>
        /// У скачка замах короткий: это движение спасения, и длинное предупреждение обесценило
        /// бы его. Отход длинный, потому что персонаж всё это время ещё летит.
        /// </remarks>
        private const int LEAP_WINDUP_TICKS = 4;
        private const int LEAP_ACTIVE_TICKS = 1;
        private const int LEAP_RECOVERY_TICKS = 12;
        private const int SMOKE_SCREEN_WINDUP_TICKS = 4;
        private const int SMOKE_SCREEN_ACTIVE_TICKS = 1;
        private const int SMOKE_SCREEN_RECOVERY_TICKS = 11;
        private const int TRAP_WINDUP_TICKS = 6;
        private const int TRAP_ACTIVE_TICKS = 1;
        private const int TRAP_RECOVERY_TICKS = 12;

        /// <remarks>
        /// Замах короткий — это ответ на чужой удар, — но не короче шести тиков: за три
        /// персонаж выбрасывал клинок перед собой за десятую долю секунды, и снаружи это
        /// читалось не движением, а телепортацией кисти. Окно от этого открывается на 0.2 с
        /// после нажатия вместо 0.1.
        /// </remarks>
        private const int PARRY_WINDUP_TICKS = 6;
        private const int PARRY_ACTIVE_TICKS = 1;

        /// <remarks>
        /// Отход держит стойку ровно столько, сколько открыто окно: персонаж стоит с клинком
        /// перед собой, пока парирование работает, и опускает его, когда оно кончилось.
        /// Разойдутся эти два числа — и поза перестанет означать состояние.
        ///
        /// Число подобрано так, чтобы активная фаза плюс отход накрыли всё окно: 1 + 29 = 30.
        /// <b>Стоит поза не сама по себе, а долей стояния внутри отхода</b> (<c>HoldShare</c>
        /// в <c>Parry.asset</c>): без неё отход — это одна длинная интерполяция от стойки
        /// к покою, и снаружи она читается как медленно уползающая рука, а не как защита.
        /// Доля и длина отхода ходят парой: возврат занимает оставшиеся от доли тики, и сейчас
        /// это 0.2 от 29, то есть те же шесть тиков.
        /// </remarks>
        private const int PARRY_RECOVERY_TICKS = 29;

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
        private const float BURN_DAMAGE = 2f;
        private const float MOVE_SPEED = 6f;
        private const float DAMAGE_MULTIPLIER_BASE = 1f;

        private const float KNIFE_DAMAGE = 18f;
        private const float KNIFE_SPEED = 24f;
        private const float KNIFE_GRAVITY = -9f;
        private const float KNIFE_RADIUS = 0.05f;
        private const int KNIFE_LIFETIME_TICKS = 60;
        private const float KNIFE_MAX_SUBSTEP = 0.5f;

        /// <remarks>
        /// Досягаемость пинка выводится из ноги, но совпадать с ней не обязана. Стопа уходит
        /// вперёд на 0.87 м — дальше не пускает длина ноги при стопе ниже таза, — и накрыть
        /// конус обязан чуть больше, а не меньше: цель с полушириной 0.4 засчитывается своим
        /// объёмом, и конус, обрезанный по самой стопе, дал бы пинок, проходящий сквозь
        /// стоящего вплотную. Разрыв держится в узде тестом: видимое движение обязано
        /// покрывать не меньше 60% конуса. Высота сектора ниже, чем у катаны: пинают в корпус,
        /// а не по голове.
        /// </remarks>
        private const float KICK_REACH = 1.4f;
        private const float KICK_ANGLE_DEGREES = 70f;
        private const float KICK_HIT_HEIGHT = 1.4f;
        private const float KICK_DAMAGE = 10f;
        /// <remarks>
        /// Отталкивание у пинка самое сильное в наборе, и это его смысл: у класса с луком
        /// это способ разорвать дистанцию, а не добавка к урону. При <c>KnockbackKeptPerTick</c>
        /// 0.75 импульс в 23 м/с уносит цель примерно на три метра.
        /// </remarks>
        private const float KICK_KNOCKBACK = 23f;
        private const int KICK_STAGGER_TICKS = 12;
        private const int KICK_MAX_TARGETS = 2;
        private const int KICK_CHARGES = 1;

        private const int KNIFE_THROW_CHARGES = 2;

        /// <remarks>
        /// <b>Это дальность прицела, а не предел броска.</b> Нож летит, пока во что-нибудь
        /// не воткнётся, и восемь метров тут когда-то означали «точку где-то впереди», которую
        /// никто не читал. С тех пор как снаряд летит в точку под перекрестием, число стало
        /// важным: близкая точка означает, что за ней нож уходит в сторону от луча прицела —
        /// он пересекает его и продолжает вбок, и на двадцати метрах это уже метр вправо.
        /// Двадцать пять метров держат линию броска почти параллельной лучу и при этом лежат
        /// внутри того, куда нож вообще долетает.
        /// </remarks>
        private const float KNIFE_THROW_DISTANCE = 25f;

        /// <remarks>
        /// Клич слышно на восемь метров — примерно длина боевой площадки. Множители держатся
        /// десять секунд: короче, и союзник не успевает ими воспользоваться, длиннее — и клич
        /// перестаёт быть моментом, ради которого его берегут.
        /// </remarks>
        private const float BATTLE_CRY_RADIUS = 8f;
        private const int BATTLE_CRY_DURATION_TICKS = 300;
        private const float BATTLE_CRY_DAMAGE_MULTIPLIER = 1.2f;
        private const float BATTLE_CRY_SPEED_MULTIPLIER = 1.15f;
        private const int BATTLE_CRY_CHARGES = 1;

        private const float SECOND_WIND_HEAL = 35f;
        private const int SECOND_WIND_CHARGES = 1;

        /// <remarks>
        /// Метка ставится узким сектором на всю дистанцию прицела: это выбор одной цели
        /// взглядом, и попадает она в ближайшего, а не в первого по номеру.
        /// </remarks>
        private const float MARK_REACH = 12f;
        private const float MARK_ANGLE_DEGREES = 16f;
        private const float MARK_HIT_HEIGHT = 2.4f;
        private const int MARK_DURATION_TICKS = 240;
        private const float MARK_DAMAGE_TAKEN_MULTIPLIER = 1.3f;
        private const int MARK_CHARGES = 1;

        /// <remarks>
        /// Толчок себе задан скоростью, а не расстоянием: дальше персонажа несёт та же
        /// арифметика движения, что и после отбрасывания, — импульс гаснет по
        /// <c>KnockbackKeptPerTick</c> и складывается с гравитацией. Вертикаль отдельным
        /// числом, иначе высота прыжка зависела бы от наклона взгляда.
        ///
        /// <b>Отскок идёт назад от прицела, а не вперёд.</b> Это уход, а не сближение:
        /// им разрывают дистанцию, продолжая смотреть на противника, и потому он достался
        /// классу с луком. Вертикали в нём вдвое меньше прежнего — высокий прыжок отдавал
        /// прыжком через препятствие, а не отскоком.
        ///
        /// <b>Скачок подбрасывает высоко, и это требование пользователя от 2026-09-24.</b>
        /// Прежний плоский уход при 32 м/с и доле 0.12 поднимал всего на 0.36 м — со стороны
        /// он читался рывком по земле, а не прыжком.
        ///
        /// <b>Высота и дальность считаются из этих двух чисел, а не задаются отдельно.</b>
        /// В воздухе горизонталь не затухает (см. <c>MovementStep.ImpulseKeptAfterTick</c>),
        /// поэтому подъём равен <c>speed · lift</c>, полёт длится <c>2 · speed · lift / |g|</c>,
        /// апогей равен <c>(speed · lift)² / (2 · |g|)</c>, а уносит за полёт
        /// <c>2 · lift · speed² / |g|</c>. При 14 м/с и доле 0.75 это 10.5 м/с вверх, 25 тиков
        /// в воздухе, апогей 2.2 м и около 11.8 м назад.
        ///
        /// Дальность при этом сохранена прежней нарочно: её уже смотрели глазами, и менять
        /// две вещи разом значило бы не понять, какая из них не та. Хочется дальше — поднимай
        /// скорость, но помни, что от неё дальность растёт квадратично, а высота линейно.
        ///
        /// Кадры неуязвимости тут не украшение: без них отскок опаздывает ровно на тот удар,
        /// от которого его и нажимают. Двенадцать тиков — 0.4 секунды, то есть половина
        /// подъёма; дальше игрок уже уязвим и в воздухе.
        /// </remarks>
        private const float LEAP_SPEED = 14f;
        private const float LEAP_LIFT_SHARE = 0.75f;
        private const int LEAP_INVULNERABLE_TICKS = 12;
        private const int LEAP_CHARGES = 1;

        /// <remarks>
        /// <b>Шестьдесят тиков — ровно две секунды.</b> Рывок спасает от одного удара, в который
        /// надо попасть вовремя; дым — от связки, и за это платят самым долгим откатом в наборе.
        /// Прежние 24 тика человек не успевал прочитать как «меня не берут».
        ///
        /// Ровно столько же живёт облако и ровно столько же горит белая обводка на персонаже:
        /// картинка обязана кончаться там же, где кончается защита, иначе она врёт про механику.
        /// </remarks>
        private const int SMOKE_SCREEN_INVULNERABLE_TICKS = 60;

        /// <remarks>
        /// <b>Невидимость живёт в пятнадцать раз дольше неуязвимости — 900 тиков, полминуты.</b>
        /// Это не продолжение защиты, а другое состояние: из боя выходят и уходят. Кончается
        /// оно обычно не сроком, а первым же уроном в любую сторону
        /// (<c>ApplyDamageSystem.RevealBothSides</c>), поэтому длинный срок не ломает бой —
        /// он даёт уйти и вернуться.
        /// </remarks>
        private const int SMOKE_SCREEN_INVISIBLE_TICKS = 900;
        private const int SMOKE_SCREEN_CHARGES = 1;

        /// <remarks>
        /// Ловушка стоит десять секунд и бьёт раз в полсекунды — двадцать срабатываний,
        /// если в ней стоять всё это время, чего никто не делает. Она не про урон, а про
        /// то, чтобы через неё не пошли: замедление вдвое держится ровно до следующего тика
        /// зоны, поэтому вышедший из неё восстанавливает скорость сам собой.
        /// </remarks>
        private const float TRAP_RADIUS = 2f;
        private const float TRAP_HEIGHT = 2f;
        private const int TRAP_LIFETIME_TICKS = 300;
        private const int TRAP_PERIOD_TICKS = 15;
        private const float TRAP_DAMAGE = 6f;
        private const float TRAP_SLOW_MULTIPLIER = 0.5f;
        private const int TRAP_SLOW_TICKS = 18;
        private const int TRAP_CHARGES = 2;

        /// <remarks>
        /// <b>Ловушка не ставится в точку под прицелом, а бросается.</b> Она летит обычным
        /// снарядом и превращается в зону там, куда упала (<c>AdvanceProjectilesSystem</c>
        /// выпускает эффекты попадания и без цели). Так у постановки появляется видимый полёт,
        /// а у зоны — честное место: раньше она возникала из воздуха в десяти метрах, и снаружи
        /// это не читалось вовсе.
        ///
        /// Дальность задана не числом, а бросковой дугой: при 16 м/с и тяжести −16 из груди
        /// персонаж кладёт её примерно в шести метрах перед собой, а прицелом вверх добрасывает
        /// дальше. Тяжесть заметно больше нуля нарочно — дуга обязана читаться как бросок под
        /// ноги, а не как выстрел. Число targeting остаётся лишь ради точки, в которую смотрит
        /// направление, и на полёт не влияет.
        /// </remarks>
        private const float TRAP_THROW_DISTANCE = 10f;
        private const float TRAP_DART_SPEED = 16f;
        private const float TRAP_DART_GRAVITY = -16f;
        private const float TRAP_DART_RADIUS = 0.1f;
        private const int TRAP_DART_LIFETIME_TICKS = 90;
        private const float TRAP_DART_MAX_SUBSTEP = 0.5f;

        /// <remarks>
        /// <b>Облако дыма — это зона без эффектов, и живёт она ровно столько, сколько
        /// неуязвимость.</b> Механика дыма — 24 тика неуязвимости самому себе, и на экране
        /// её нечем было увидеть: «не успел» и «не работает» выглядели одинаково. Облако
        /// и есть индикатор окна, поэтому срок жизни у него общий с ним, а не «на глаз
        /// подольше»: игрок обязан читать по картинке, когда защита кончилась.
        ///
        /// Зоной, а не клиентской вспышкой, — потому что путь у зон уже есть целиком:
        /// сервер рассылает её появление всем, кто видит исполнителя, и зрители видят облако
        /// там, где оно стоит, а не там, где сейчас стоит сам исполнитель. Эффектов у неё нет
        /// ни одного: дым ничего не делает, он показывает.
        /// </remarks>
        private const float SMOKE_RADIUS = 2.5f;
        private const float SMOKE_HEIGHT = 2.5f;

        /// <remarks>
        /// Окно в тридцать тиков — секунда, и открывается оно только в активной фазе, то есть
        /// через 0.2 с после нажатия. До этого пробовали восемнадцать тиков и десять, и оба
        /// раза человек не успевал: с задержкой сети и реакцией окно закрывалось раньше, чем
        /// прилетал чужой удар. Ловит оно <b>один</b> удар и сразу закрывается, поэтому
        /// длинное окно не превращается в блок.
        ///
        /// <b>На время проверки тут стояло 150 тиков.</b> Проверять парирование пользователь
        /// может только один, в двух окнах, и за секунду не успеть переключиться и ударить.
        /// Понадобится снова — растягивать надо вместе с отходом, иначе стойка опустится
        /// раньше, чем закроется окно.
        /// </remarks>
        private const int PARRY_WINDOW_TICKS = 30;
        private const int PARRY_STAGGER_TICKS = 30;
        private const int PARRY_CHARGES = 1;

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
            DamageTypeDefinition physical = Named(DamageTypeDefinition.Create(PHYSICAL_DAMAGE_TYPE_ID), "Physical");

            StatDefinition health = Named(StatDefinition.Create(HEALTH_STAT_ID, CombatStatKind.Health, 100f), "Health");
            StatDefinition stamina = Named(StatDefinition.Create(STAMINA_STAT_ID, CombatStatKind.Stamina, 100f), "Stamina");
            StatDefinition moveSpeed = Named(StatDefinition.Create(MOVE_SPEED_STAT_ID, CombatStatKind.MoveSpeed, MOVE_SPEED), "MoveSpeed");
            StatDefinition damageDealt = Named(
                StatDefinition.Create(DAMAGE_DEALT_STAT_ID, CombatStatKind.DamageDealt, DAMAGE_MULTIPLIER_BASE),
                "DamageDealt");
            StatDefinition damageTaken = Named(
                StatDefinition.Create(DAMAGE_TAKEN_STAT_ID, CombatStatKind.DamageTaken, DAMAGE_MULTIPLIER_BASE),
                "DamageTaken");

            ProjectileDefinition arrow = Named(ProjectileDefinition.Create(
                ARROW_ID,
                ARROW_SPEED,
                GRAVITY,
                ARROW_RADIUS,
                ARROW_LIFETIME_TICKS,
                ARROW_MAX_SUBSTEP,
                new DamageCombatEffectData(ARROW_DAMAGE, physical)), "Arrow");

            ProjectileDefinition knife = Named(ProjectileDefinition.Create(
                KNIFE_ID,
                KNIFE_SPEED,
                KNIFE_GRAVITY,
                KNIFE_RADIUS,
                KNIFE_LIFETIME_TICKS,
                KNIFE_MAX_SUBSTEP,
                new DamageCombatEffectData(KNIFE_DAMAGE, physical)), "Knife");

            ZoneDefinition trapZone = Named(ZoneDefinition.Create(
                TRAP_ZONE_ID,
                TRAP_RADIUS,
                TRAP_HEIGHT,
                TRAP_LIFETIME_TICKS,
                TRAP_PERIOD_TICKS,
                new DamageCombatEffectData(TRAP_DAMAGE, physical, true),
                new ModifyStatCombatEffectData(moveSpeed, 0f, TRAP_SLOW_MULTIPLIER, TRAP_SLOW_TICKS)), "Trap");

            ZoneDefinition smokeZone = Named(ZoneDefinition.Create(
                SMOKE_ZONE_ID,
                SMOKE_RADIUS,
                SMOKE_HEIGHT,
                SMOKE_SCREEN_INVULNERABLE_TICKS,
                SMOKE_SCREEN_INVULNERABLE_TICKS,
                false,
                CombatTargetSide.Enemies,
                false,
                CombatRuntimeLimits.TARGET_CAPACITY), "Smoke");

            ProjectileDefinition trapDart = Named(ProjectileDefinition.Create(
                TRAP_DART_ID,
                TRAP_DART_SPEED,
                TRAP_DART_GRAVITY,
                TRAP_DART_RADIUS,
                TRAP_DART_LIFETIME_TICKS,
                TRAP_DART_MAX_SUBSTEP,
                false,
                new SpawnZoneCombatEffectData(trapZone)), "TrapDart");

            StatusDefinition burn = Named(StatusDefinition.Create(
                BURN_STATUS_ID,
                BURN_DURATION_TICKS,
                BURN_PERIOD_TICKS,
                BURN_MAX_STACKS,
                StatusStackPolicy.AddStack,
                StatusStackScope.PerSource,
                true,
                BURN_MAX_SOURCES,
                new DamageCombatEffectData(BURN_DAMAGE, physical)), "Burn");

            AbilityDefinition kick = Named(AbilityDefinition.Create(
                KICK_ABILITY_ID,
                KICK_COOLDOWN_TICKS,
                KICK_CHARGES,
                KICK_WINDUP_TICKS,
                KICK_ACTIVE_TICKS,
                KICK_RECOVERY_TICKS,
                new TargetsInVolumeCombatTargetingData(
                    ForwardSector(KICK_REACH, KICK_ANGLE_DEGREES, KICK_HIT_HEIGHT),
                    KICK_MAX_TARGETS),
                new DamageCombatEffectData(KICK_DAMAGE, physical),
                new KnockbackCombatEffectData(KICK_KNOCKBACK),
                new StaggerCombatEffectData(KICK_STAGGER_TICKS)), "Kick");

            AbilityDefinition knifeThrow = Named(AbilityDefinition.Create(
                KNIFE_THROW_ABILITY_ID,
                KNIFE_THROW_COOLDOWN_TICKS,
                KNIFE_THROW_CHARGES,
                KNIFE_THROW_WINDUP_TICKS,
                KNIFE_THROW_ACTIVE_TICKS,
                KNIFE_THROW_RECOVERY_TICKS,
                new DirectionCombatTargetingData(KNIFE_THROW_DISTANCE),
                new SpawnProjectileCombatEffectData(knife)), "KnifeThrow");

            AbilityDefinition battleCry = Named(AbilityDefinition.Create(
                BATTLE_CRY_ABILITY_ID,
                BATTLE_CRY_COOLDOWN_TICKS,
                BATTLE_CRY_CHARGES,
                BATTLE_CRY_WINDUP_TICKS,
                BATTLE_CRY_ACTIVE_TICKS,
                BATTLE_CRY_RECOVERY_TICKS,
                new RadialAroundSelfCombatTargetingData(
                    BATTLE_CRY_RADIUS,
                    CombatRuntimeLimits.TARGET_CAPACITY,
                    CombatTargetSide.Allies,
                    true),
                new ModifyStatCombatEffectData(
                    damageDealt,
                    0f,
                    BATTLE_CRY_DAMAGE_MULTIPLIER,
                    BATTLE_CRY_DURATION_TICKS),
                new ModifyStatCombatEffectData(
                    moveSpeed,
                    0f,
                    BATTLE_CRY_SPEED_MULTIPLIER,
                    BATTLE_CRY_DURATION_TICKS)), "BattleCry");

            AbilityDefinition secondWind = Named(AbilityDefinition.Create(
                SECOND_WIND_ABILITY_ID,
                SECOND_WIND_COOLDOWN_TICKS,
                SECOND_WIND_CHARGES,
                SECOND_WIND_WINDUP_TICKS,
                SECOND_WIND_ACTIVE_TICKS,
                SECOND_WIND_RECOVERY_TICKS,
                new SelfCombatTargetingData(),
                new HealCombatEffectData(SECOND_WIND_HEAL),
                new CleanseCombatEffectData()), "SecondWind");

            AbilityDefinition mark = Named(AbilityDefinition.Create(
                MARK_ABILITY_ID,
                MARK_COOLDOWN_TICKS,
                MARK_CHARGES,
                MARK_WINDUP_TICKS,
                MARK_ACTIVE_TICKS,
                MARK_RECOVERY_TICKS,
                new TargetsInVolumeCombatTargetingData(
                    ForwardSector(MARK_REACH, MARK_ANGLE_DEGREES, MARK_HIT_HEIGHT),
                    1),
                new ModifyStatCombatEffectData(
                    damageTaken,
                    0f,
                    MARK_DAMAGE_TAKEN_MULTIPLIER,
                    MARK_DURATION_TICKS)), "Mark");

            AbilityDefinition leap = Named(AbilityDefinition.Create(
                LEAP_ABILITY_ID,
                LEAP_COOLDOWN_TICKS,
                LEAP_CHARGES,
                LEAP_WINDUP_TICKS,
                LEAP_ACTIVE_TICKS,
                LEAP_RECOVERY_TICKS,
                new AbilitySelfImpulse(LEAP_SPEED, LEAP_LIFT_SHARE, true),
                new SelfCombatTargetingData(),
                new GrantInvulnerabilityCombatEffectData(LEAP_INVULNERABLE_TICKS)), "Leap");

            AbilityDefinition smokeScreen = Named(AbilityDefinition.Create(
                SMOKE_SCREEN_ABILITY_ID,
                SMOKE_SCREEN_COOLDOWN_TICKS,
                SMOKE_SCREEN_CHARGES,
                SMOKE_SCREEN_WINDUP_TICKS,
                SMOKE_SCREEN_ACTIVE_TICKS,
                SMOKE_SCREEN_RECOVERY_TICKS,
                new SelfCombatTargetingData(),
                new GrantInvulnerabilityCombatEffectData(SMOKE_SCREEN_INVULNERABLE_TICKS),
                new GrantInvisibilityCombatEffectData(SMOKE_SCREEN_INVISIBLE_TICKS),
                new SpawnZoneCombatEffectData(smokeZone)), "SmokeScreen");

            AbilityDefinition trap = Named(AbilityDefinition.Create(
                TRAP_ABILITY_ID,
                TRAP_COOLDOWN_TICKS,
                TRAP_CHARGES,
                TRAP_WINDUP_TICKS,
                TRAP_ACTIVE_TICKS,
                TRAP_RECOVERY_TICKS,
                new DirectionCombatTargetingData(TRAP_THROW_DISTANCE),
                new SpawnProjectileCombatEffectData(trapDart)), "Trap");

            AbilityDefinition parry = Named(AbilityDefinition.Create(
                PARRY_ABILITY_ID,
                PARRY_COOLDOWN_TICKS,
                PARRY_CHARGES,
                PARRY_WINDUP_TICKS,
                PARRY_ACTIVE_TICKS,
                PARRY_RECOVERY_TICKS,
                new SelfCombatTargetingData(),
                new GrantParryCombatEffectData(PARRY_WINDOW_TICKS, PARRY_STAGGER_TICKS)), "Parry");

            MeleeWeaponDefinition katana = Named(MeleeWeaponDefinition.Create(
                KATANA_ID,
                new CombatActionTiming(
                    FIRST_WINDUP_TICKS,
                    FIRST_ACTIVE_TICKS,
                    FIRST_RECOVERY_TICKS,
                    FIRST_FINISH_TICKS,
                    FIRST_CONTINUE_WINDOW_TICKS,
                    KatanaStrikeShape(FIRST_KATANA_REACH, 100f),
                    new DamageCombatEffectData(FIRST_KATANA_DAMAGE, physical)),
                new CombatActionTiming(
                    SECOND_WINDUP_TICKS,
                    SECOND_ACTIVE_TICKS,
                    SECOND_RECOVERY_TICKS,
                    SECOND_FINISH_TICKS,
                    SECOND_CONTINUE_WINDOW_TICKS,
                    KatanaStrikeShape(SECOND_KATANA_REACH, 115f),
                    new DamageCombatEffectData(SECOND_KATANA_DAMAGE, physical)),
                new CombatActionTiming(
                    THIRD_WINDUP_TICKS,
                    THIRD_ACTIVE_TICKS,
                    THIRD_RECOVERY_TICKS,
                    THIRD_FINISH_TICKS,
                    THIRD_CONTINUE_WINDOW_TICKS,
                    KatanaStrikeShape(THIRD_KATANA_REACH, 130f),
                    new DamageCombatEffectData(THIRD_KATANA_DAMAGE, physical))), "Katana");

            BowWeaponDefinition bow = Named(BowWeaponDefinition.Create(
                BOW_ID,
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
                new[] { kick, knifeThrow, battleCry, secondWind, mark, leap, smokeScreen, trap, parry },
                new[] { burn },
                new[] { health, stamina, moveSpeed, damageDealt, damageTaken },
                new[] { physical },
                new WeaponDefinition[] { katana, bow },
                new[] { arrow, knife, trapDart },
                new[] { trapZone, smokeZone },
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
        /// <summary>Сектор перед исполнителем произвольной высоты: телесные способности бьют не клинком.</summary>
        /// <remarks>
        /// Отдельно от <see cref="KatanaStrikeShape"/> потому, что высота там привязана
        /// к росту персонажа и одинакова у всех ударов катаны, а у пинка и метки она своя:
        /// пинают в корпус, а метку ставят на цель целиком.
        /// </remarks>
        private static CombatHitShapeDefinition ForwardSector(float distance, float fullAngleDegrees, float height)
        {
            return new CombatHitShapeDefinition(
                CombatHitShapeType.YawSector,
                new UnityEngine.Vector3(0f, 0f, 0f),
                distance,
                height,
                fullAngleDegrees * 0.5f,
                0,
                1f);
        }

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
