using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Размеры персонажа, от которых считается вся процедурная анимация: высоты суставов,
    /// вылет конечностей и зазор до торса. Всё в мировых метрах, то есть масштаб уже учтён.
    /// </summary>
    /// <remarks>
    /// <b>Зачем это отдельной структурой.</b> Раньше пределы конечностей были числами
    /// в настройках — «вылет стопы 0.8», — и разъезжались с арматурой молча. У персонажа
    /// таз стоит на 0.3125 м над землёй, а вылету стопы было разрешено 0.8: стопа уезжала
    /// на две с половиной высоты собственной ноги, и снаружи это выглядело как отставание
    /// ног от тела. Теперь пределы <b>выводятся из позы покоя</b> и заданы долями, поэтому
    /// правка пропорций в арматуре тянет их за собой сама.
    ///
    /// <b>Все ограничения считаются от сустава, а не от корня.</b> Стопа — относительно таза,
    /// кисть — относительно плеча. Ограничение, привязанное к корню (то есть к ступням),
    /// разрешает стопе подняться на уровень таза и разрешает кисти влезть в торс: обе
    /// поломки с приёмки вехи M4 приехали ровно отсюда.
    /// </remarks>
    public readonly struct CharacterProportions
    {
        /// <summary>Масштаб модели: отношение высоты формы столкновений к росту арматуры.</summary>
        public readonly float Scale;

        /// <summary>Высота щиколотки над ступнями в позе покоя.</summary>
        public readonly float AnkleHeight;

        /// <summary>Высота сустава таза над ступнями в позе покоя.</summary>
        public readonly float HipHeight;

        /// <summary>Высота плечевого сустава над ступнями в позе покоя.</summary>
        public readonly float ShoulderHeight;

        /// <summary>Отступ плечевого сустава от средней линии тела.</summary>
        public readonly float ShoulderHalfWidth;

        /// <summary>Предельное расстояние от таза до щиколотки.</summary>
        public readonly float LegReach;

        /// <summary>Предельное расстояние от плеча до кисти.</summary>
        public readonly float ArmReach;

        /// <summary>Наименьший отступ кисти от средней линии тела: за него отвечает ширина торса.</summary>
        public readonly float HandClearance;

        /// <summary>Насколько ниже таза обязана оставаться щиколотка. Главное правило ног.</summary>
        public readonly float FootClearance;

        /// <summary>
        /// Полуширина стойки: насколько стопы разведены в стороны от средней линии.
        /// </summary>
        /// <remarks>
        /// Живёт здесь, а не только в настройках, потому что это <b>нижняя граница
        /// поперечного бюджета ноги</b>: стопам запрещено сходиться ближе неё, иначе они
        /// сливаются в одну точку под тазом. Ограничение вылета обязано знать это число,
        /// а масштаб обязан в него войти.
        /// </remarks>
        public readonly float StanceHalfWidth;

        /// <summary>Насколько близко к соседней стопе разрешено ставить стопу.</summary>
        public readonly float MinFootSeparation;

        /// <summary>Насколько далеко вбок от средней линии разрешено уводить стопу.</summary>
        public readonly float MaxFootSideways;

        public CharacterProportions(
            float scale,
            float ankleHeight,
            float hipHeight,
            float shoulderHeight,
            float shoulderHalfWidth,
            float legReach,
            float armReach,
            float handClearance,
            float footClearance,
            float stanceHalfWidth,
            float minFootSeparation,
            float maxFootSideways)
        {
            Scale = scale;
            AnkleHeight = ankleHeight;
            HipHeight = hipHeight;
            ShoulderHeight = shoulderHeight;
            ShoulderHalfWidth = shoulderHalfWidth;
            LegReach = legReach;
            ArmReach = armReach;
            HandClearance = handClearance;
            FootClearance = footClearance;
            StanceHalfWidth = stanceHalfWidth;
            MinFootSeparation = minFootSeparation;
            MaxFootSideways = maxFootSideways;
        }

        /// <summary>Перепад высоты от таза до щиколотки в покое.</summary>
        public float LegDrop => math.max(HipHeight - AnkleHeight, 0f);

        /// <summary>
        /// Собирает пропорции по позе покоя арматуры и долям из настроек.
        /// </summary>
        /// <remarks>
        /// Стороны берутся по модулю: арматура приезжает из Blender с «левыми» костями
        /// в <c>+X</c>, а процедурный слой считает левую сторону как <c>-X</c>. Знак
        /// поэтому задаёт вызывающий код, а отсюда приходит только величина — иначе
        /// пришлось бы чинить зеркальность арматуры, а она чинится в другом месте
        /// и другой ценой.
        /// </remarks>
        public static CharacterProportions Of(CharacterRigView rig, float scale, CharacterAnimationSettings settings)
        {
            float hipHeight = rig.RestHipsPosition.y * scale;
            float ankleHeight = rig.AnkleHeight * scale;
            float shoulderHeight = rig.RestShoulderPosition.y * scale;
            float shoulderHalfWidth = math.abs(rig.RestShoulderPosition.x) * scale;
            float armRestLength = rig.ArmRestLength * scale;

            return From(scale, ankleHeight, hipHeight, shoulderHeight, shoulderHalfWidth, armRestLength, settings);
        }

        /// <summary>
        /// Собирает пропорции по уже пересчитанным в мир размерам арматуры.
        /// </summary>
        /// <remarks>
        /// Отдельно от <see cref="Of"/> ради тестов: арматуры в edit-mode тестах нет, а вот
        /// правила выведения долей и обрезки пределов обязаны быть в точности те же самые —
        /// иначе тест проверяет не то, что бежит в игре.
        /// </remarks>
        public static CharacterProportions From(
            float scale,
            float ankleHeight,
            float hipHeight,
            float shoulderHeight,
            float shoulderHalfWidth,
            float armRestLength,
            CharacterAnimationSettings settings)
        {
            float legReach = hipHeight * settings.Legs.LegReachShare;

            return new CharacterProportions(
                scale,
                ankleHeight,
                hipHeight,
                shoulderHeight,
                shoulderHalfWidth,
                legReach,
                armRestLength * settings.Arms.ArmReachShare,
                settings.Arms.HandClearance * scale,
                hipHeight * settings.Legs.FootClearanceShare,
                settings.Legs.StanceHalfWidth * scale,
                settings.Legs.MinFootSeparation * scale,
                SidewaysLimitOf(legReach, hipHeight - ankleHeight, settings.Legs.MaxFootSideways * scale));
        }

        /// <summary>
        /// Размеры одной пары ног существа: только то, что читает шагатель.
        /// </summary>
        /// <remarks>
        /// У четвероногого плечевой пояс — это тоже пара ног, а не рук, поэтому поля рук
        /// здесь нулевые: их читает только вторичное движение кистей, а у ног его нет.
        /// Правила выведения пределов ног — те же, что у персонажа, и считаются тем же кодом.
        /// </remarks>
        public static CharacterProportions ForLegs(float scale, float ankleHeight, float hipHeight, CharacterAnimationSettings settings)
        {
            return From(scale, ankleHeight, hipHeight, 0f, 0f, 0f, settings);
        }

        /// <summary>
        /// Предел отвода стопы вбок, обрезанный тем, куда нога вообще достаёт.
        /// </summary>
        /// <remarks>
        /// Обрезать обязательно. Настройка задаёт желаемый предел, а ограничение вылета
        /// потом всё равно подтянет стопу к тазу — и если настройка больше поперечного
        /// вылета, то <b>разные</b> точки постановки схлопываются ограничением в одну и ту же.
        /// При ходьбе боком туда попадают обе стопы сразу, и они сливаются в точку. Оставляем
        /// от вылета чуть меньше единицы, чтобы стопа на пределе не упиралась в него намертво.
        /// </remarks>
        private static float SidewaysLimitOf(float legReach, float legDrop, float wanted)
        {
            const float REACH_MARGIN = 0.95f;

            float horizontal = math.sqrt(math.max(legReach * legReach - legDrop * legDrop, 0f));

            return math.min(wanted, horizontal * REACH_MARGIN);
        }
    }
}
