using _Project.Code.Client.Presentation.Combat;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Поза удара на заданной доле фазы: кисть, направление клинка и корпус.</summary>
    public readonly struct StrikeSample
    {
        public readonly float3 Hand;
        public readonly float3 BladeDirection;
        public readonly float BladeRoll;
        public readonly float Lean;
        public readonly float Twist;
        public readonly float HeadPitch;

        /// <summary>Точка ведомой стопы в осях персонажа. Значима только вместе со стороной.</summary>
        public readonly float3 Foot;

        /// <summary>Какую стопу забирает поза. <see cref="StrikeFootSide.None"/> — ни одной.</summary>
        public readonly StrikeFootSide FootSide;

        /// <summary>Точка свободной кисти. Значима только вместе с <see cref="UsesOffHand"/>.</summary>
        public readonly float3 OffHand;

        public readonly bool UsesOffHand;

        /// <summary>Наклон ведомой стопы: плюс — носок вниз, минус — на себя, как у шагателя. Без него пинок бьёт подъёмом.</summary>
        public readonly float FootPitchDegrees;

        public StrikeSample(
            float3 hand,
            float3 bladeDirection,
            float bladeRoll,
            float lean,
            float twist,
            float headPitch,
            float3 foot = default,
            StrikeFootSide footSide = StrikeFootSide.None,
            float footPitchDegrees = 0f,
            float3 offHand = default,
            bool usesOffHand = false
        )
        {
            Hand = hand;
            BladeDirection = bladeDirection;
            BladeRoll = bladeRoll;
            Lean = lean;
            Twist = twist;
            HeadPitch = headPitch;
            Foot = foot;
            FootSide = footSide;
            FootPitchDegrees = footPitchDegrees;
            OffHand = offHand;
            UsesOffHand = usesOffHand;
        }

        /// <summary>Та же поза с признаками всего движения: ведомая нога и вторая кисть.</summary>
        /// <remarks>Признаки принадлежат движению, а не фазе: нога, сменившаяся посреди пинка, — ошибка авторинга.</remarks>
        public StrikeSample WithMotion(StrikeFootSide side, bool usesOffHand)
        {
            return new StrikeSample(
                Hand,
                BladeDirection,
                BladeRoll,
                Lean,
                Twist,
                HeadPitch,
                Foot,
                side,
                FootPitchDegrees,
                OffHand,
                usesOffHand
            );
        }
    }
}
