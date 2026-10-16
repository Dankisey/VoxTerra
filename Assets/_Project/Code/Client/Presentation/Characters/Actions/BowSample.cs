using _Project.Code.Client.Presentation.Characters.Poses;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Actions
{
    /// <summary>Поза лука на заданной доле фазы: обе кисти, ось лука и корпус.</summary>
    public readonly struct BowSample
    {
        public readonly float3 BowHand;
        public readonly float3 StringHand;
        public readonly float3 BowUp;
        public readonly float BowRoll;
        public readonly float Lean;
        public readonly float Twist;
        public readonly float HeadPitch;

        public BowSample(
            float3 bowHand,
            float3 stringHand,
            float3 bowUp,
            float bowRoll,
            float lean,
            float twist,
            float headPitch
        )
        {
            BowHand = bowHand;
            StringHand = stringHand;
            BowUp = bowUp;
            BowRoll = bowRoll;
            Lean = lean;
            Twist = twist;
            HeadPitch = headPitch;
        }

        /// <summary>Лук из выборки дорожки: кисть с луком и его осью, тянущая кисть, корпус и голова.</summary>
        public static BowSample Of(in PosePartSample bowHand, in PosePartSample stringHand, in PosePartSample torso, in PosePartSample head)
        {
            return new BowSample(
                bowHand.Point,
                stringHand.Point,
                bowHand.WeaponDirection,
                bowHand.WeaponRollDegrees,
                torso.LeanDegrees,
                torso.TwistDegrees,
                head.LeanDegrees
            );
        }
    }
}
