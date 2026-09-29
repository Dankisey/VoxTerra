using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Размеры, от которых считается процедурная анимация: высоты суставов, вылет конечностей, зазоры. Метры мира.</summary>
    /// <remarks>
    /// Пределы выводятся из позы покоя и заданы долями: числа в настройках разъезжались с арматурой
    /// молча. Все ограничения считаются от сустава, а не от корня — от корня стопа поднималась к тазу,
    /// а кисть влезала в торс.
    /// </remarks>
    public readonly struct CharacterProportions
    {
        private const float NO_ARM = 0f;

        /// <summary>Сколько от горизонтального вылета оставляет боковой предел: на самом пределе стопа упиралась бы намертво.</summary>
        private const float REACH_MARGIN = 0.95f;

        /// <summary>Отношение высоты формы столкновений к росту арматуры.</summary>
        public readonly float Scale;

        /// <summary>Высота щиколотки над ступнями в позе покоя.</summary>
        public readonly float AnkleHeight;

        /// <summary>Высота сустава таза над ступнями в позе покоя.</summary>
        public readonly float HipHeight;

        public readonly float ShoulderHeight;

        /// <summary>Отступ плечевого сустава от средней линии тела.</summary>
        public readonly float ShoulderHalfWidth;

        /// <summary>Предельное расстояние от таза до щиколотки.</summary>
        public readonly float LegReach;

        /// <summary>Предельное расстояние от плеча до кисти.</summary>
        public readonly float ArmReach;

        /// <summary>Наименьший отступ кисти от средней линии тела.</summary>
        public readonly float HandClearance;

        /// <summary>Насколько ниже таза обязана оставаться щиколотка. Главное правило ног.</summary>
        public readonly float FootClearance;

        /// <summary>Полуширина стойки — нижняя граница поперечного бюджета ноги: ближе стопы сливаются под тазом.</summary>
        public readonly float StanceHalfWidth;

        public readonly float MinFootSeparation;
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
            float maxFootSideways
        )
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

        /// <summary>Пропорции по позе покоя арматуры и долям из настроек.</summary>
        /// <remarks>Стороны по модулю: у арматуры из Blender левые кости в <c>+X</c>, знак ставит вызывающий.</remarks>
        public static CharacterProportions Of(CreatureRigView rig, float scale, CharacterAnimationSettings settings)
        {
            HumanRestSizes rest = HumanRestSizes.Of(rig);
            float hipHeight = rest.HipsPosition.y * scale;
            float ankleHeight = rest.AnkleHeight * scale;
            float shoulderHeight = rest.ShoulderPosition.y * scale;
            float shoulderHalfWidth = math.abs(rest.ShoulderPosition.x) * scale;
            float armRestLength = rest.ArmLength * scale;

            return From(scale, ankleHeight, hipHeight, shoulderHeight, shoulderHalfWidth, armRestLength, settings);
        }

        /// <summary>Пропорции по уже пересчитанным в мир размерам — тот же код, что в игре, но без арматуры, для тестов.</summary>
        public static CharacterProportions From(
            float scale,
            float ankleHeight,
            float hipHeight,
            float shoulderHeight,
            float shoulderHalfWidth,
            float armRestLength,
            CharacterAnimationSettings settings
        )
        {
            LegAnimationSettings legs = settings.Legs;
            ArmAnimationSettings arms = settings.Arms;
            float legReach = hipHeight * legs.LegReachShare;
            float maxFootSideways = SidewaysLimitOf(legReach, hipHeight - ankleHeight, legs.MaxFootSideways * scale);

            return new CharacterProportions(
                scale,
                ankleHeight,
                hipHeight,
                shoulderHeight,
                shoulderHalfWidth,
                legReach,
                armRestLength * arms.ArmReachShare,
                arms.HandClearance * scale,
                hipHeight * legs.FootClearanceShare,
                legs.StanceHalfWidth * scale,
                legs.MinFootSeparation * scale,
                maxFootSideways
            );
        }

        /// <summary>Размеры одной пары ног существа. Поля рук нулевые: у ног вторичного движения кистей нет.</summary>
        public static CharacterProportions ForLegs(float scale, float ankleHeight, float hipHeight, CharacterAnimationSettings settings)
        {
            return From(scale, ankleHeight, hipHeight, NO_ARM, NO_ARM, NO_ARM, settings);
        }

        /// <summary>Предел отвода стопы вбок, обрезанный тем, куда нога вообще достаёт.</summary>
        /// <remarks>
        /// Больше поперечного вылета нельзя: ограничение вылета схлопнуло бы разные точки постановки
        /// в одну, и при ходьбе боком стопы сливались.
        /// </remarks>
        private static float SidewaysLimitOf(float legReach, float legDrop, float wanted)
        {
            float horizontal = math.sqrt(math.max(legReach * legReach - legDrop * legDrop, 0f));

            return math.min(wanted, horizontal * REACH_MARGIN);
        }
    }
}
