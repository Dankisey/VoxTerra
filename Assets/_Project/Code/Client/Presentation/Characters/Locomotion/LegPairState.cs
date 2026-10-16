using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Общая память двух ног и их пояса; порядком обновления владеет шагатель.</summary>
    internal struct LegPairState
    {
        public FootState LeftFoot;
        public FootState RightFoot;
        public float3 LeftHome;
        public float3 RightHome;
        public bool IsLeftSteppedOutOfTurn;
        public bool IsRightSteppedOutOfTurn;

        public float3 Hip;
        public float3 Root;
        public float3 PreviousRoot;
        public float3 Velocity;
        public float Height;
        public float SupportShift;
        public bool IsHopping;
        public bool IsLanding;
    }
}
