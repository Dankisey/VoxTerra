using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    /// <summary>Геометрия лука в позе: куда он смотрит, как повёрнут и где нок стрелы.</summary>
    /// <remarks>Поза авторится горизонтальной: на линию выстрела её доворачивает <see cref="BowAim.AimRotationOf"/>.</remarks>
    public static class BowMotion
    {
        /// <summary>Ближе этого кисти считаются сомкнутыми, и лук смотрит вперёд.</summary>
        private const float LOOSE_STRING_LENGTH = 0.2f;

        /// <summary>Дальше этого лук развёрнут на тянущую кисть целиком.</summary>
        private const float FULL_DRAW_LENGTH = 0.5f;

        private const float MIN_DIRECTION_LENGTH = 1e-8f;

        private static readonly float3 Ahead = new float3(0f, 0f, 1f);

        /// <summary>Куда смотрит плоскость лука: чем сильнее натянута тетива, тем сильнее он довёрнут на тянущую кисть.</summary>
        /// <remarks>
        /// Тетиву тянут в плоскости лука. Но в стойке кисти рядом, и короткий вектор между ними смотрит
        /// куда угодно — поэтому доворот растёт с расстоянием между кистями.
        /// </remarks>
        public static float3 AimDirection(in BowSample sample)
        {
            float3 up = sample.BowUp;
            float3 ahead = InPlane(Ahead, up);
            float3 pull = sample.BowHand - sample.StringHand;
            float3 toHand = InPlane(pull, up);

            if (math.lengthsq(toHand) < MIN_DIRECTION_LENGTH)
                return ahead;

            float turn = math.saturate((math.length(pull) - LOOSE_STRING_LENGTH) / (FULL_DRAW_LENGTH - LOOSE_STRING_LENGTH));

            return math.normalize(math.lerp(ahead, toHand, turn));
        }

        /// <summary>Поворот лука в осях персонажа: длинная ось модели вверх, Z вдоль выстрела.</summary>
        public static quaternion WeaponRotation(in BowSample sample)
        {
            float3 aim = AimDirection(sample);
            quaternion look = quaternion.LookRotationSafe(aim, sample.BowUp);

            return math.mul(quaternion.AxisAngle(aim, math.radians(sample.BowRoll)), look);
        }

        /// <summary>Ноль — кисти не заходят в тело.</summary>
        public static float BodyPenetration(in BowSample sample, float scale)
        {
            float bowHand = CharacterBodyVolume.Penetration(sample.BowHand, CharacterBodyVolume.HAND_MARGIN, scale);
            float stringHand = CharacterBodyVolume.Penetration(ArrowNock(sample), CharacterBodyVolume.HAND_MARGIN, scale);

            return math.max(bowHand, stringHand);
        }

        /// <summary>Расстояние между кистями — натяжение на экране, а не сила выстрела: её считает симуляция.</summary>
        public static float DrawLength(in BowSample sample)
        {
            return math.distance(sample.BowHand, sample.StringHand);
        }

        /// <remarks>
        /// Авторская точка задаёт длину и сторону натяжения, а стрела обязана проходить через середину лука: хвост
        /// строится назад от кисти с луком по линии выстрела, и тянущая кисть ставится сюда.
        /// </remarks>
        public static float3 ArrowNock(in BowSample sample)
        {
            return sample.BowHand - AimDirection(sample) * DrawLength(sample);
        }

        private static float3 InPlane(float3 direction, float3 up)
        {
            float3 flattened = direction - up * math.dot(direction, up);

            return math.lengthsq(flattened) < MIN_DIRECTION_LENGTH ? Ahead : math.normalize(flattened);
        }
    }
}
