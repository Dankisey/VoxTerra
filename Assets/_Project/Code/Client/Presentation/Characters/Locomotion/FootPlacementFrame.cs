using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal readonly struct FootPlacementFrame
    {
        public readonly float3 Root;
        public readonly float3 Velocity;
        public readonly float BodySpeed;
        public readonly float PreviousBodySpeed;
        public readonly float DeltaTime;
        public readonly CharacterProportions TimingBody;
        public readonly quaternion Rotation;
        public readonly float BodyYaw;

        public readonly float TurnRate;

        public readonly float SteadyTurnRate;

        public readonly LegPairLayout[] Pairs;
        public readonly float SwingSeconds;
        public readonly StrideShape Stride;
        public readonly float SwingArcHeight;
        public readonly float GaitPeriod;
        public readonly IWorld World;
        public readonly CharacterAnimationSettings Settings;

        public FootPlacementFrame(
            float3 root,
            float3 velocity,
            float bodySpeed,
            float previousBodySpeed,
            float deltaTime,
            CharacterProportions timingBody,
            quaternion rotation,
            float bodyYaw,
            float turnRate,
            float steadyTurnRate,
            LegPairLayout[] pairs,
            float swingSeconds,
            StrideShape stride,
            float swingArcHeight,
            float gaitPeriod,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            Root = root;
            Velocity = velocity;
            BodySpeed = bodySpeed;
            PreviousBodySpeed = previousBodySpeed;
            DeltaTime = deltaTime;
            TimingBody = timingBody;
            Rotation = rotation;
            BodyYaw = bodyYaw;
            TurnRate = turnRate;
            SteadyTurnRate = steadyTurnRate;
            Pairs = pairs;
            SwingSeconds = swingSeconds;
            Stride = stride;
            SwingArcHeight = swingArcHeight;
            GaitPeriod = gaitPeriod;
            World = world;
            Settings = settings;
        }
    }
}
