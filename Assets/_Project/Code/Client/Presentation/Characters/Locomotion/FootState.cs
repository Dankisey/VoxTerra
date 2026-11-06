using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public struct FootState
    {
        public float3 Position;

        public float3 SwingFrom;
        public float3 SwingTo;
        public float SwingFromYaw;
        public float SwingToYaw;

        public float SwingSeconds;

        public float ArcHeight;

        public float SwingProgress;

        public float SecondsSinceStep;

        public bool IsLanding;

        public bool IsOverLedge;

        public float SwingFromPitch;

        public float Yaw;

        public FootMode Mode;

        public float3 Rendered;

        public float SettleHeight;

        public float RenderedYaw;

        public float Pitch;

        public float TakeoffStretch;

        public float TakeoffForward;

        public float3 SwingFromHome;

        public float3 SwingBend;

        public bool IsWaitingToLift;

        public bool HasDeclinedLift;

        public bool IsAwaitingFirstStep;
    }
}
