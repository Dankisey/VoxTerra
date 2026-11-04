using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public readonly struct FootPitchFrame
    {
        public FootPitchFrame(float3 hip, float3 forward, float runShare, float legReach)
        {
            Hip = hip;
            Forward = forward;
            RunShare = runShare;
            LegReach = legReach;
        }

        public float3 Hip { get; }
        public float3 Forward { get; }
        public float RunShare { get; }
        public float LegReach { get; }
    }
}
