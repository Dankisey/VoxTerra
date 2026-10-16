using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Неизменный вход сценария после обновления опор, скорости и общих часов.</summary>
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

        /// <summary>Мгновенная скорость разворота: по ней стопа доворачивается при постановке.</summary>
        public readonly float TurnRate;

        /// <summary>Разворот, который держится: только его можно продлевать на шаг вперёд.</summary>
        public readonly float SteadyTurnRate;

        public readonly LegPairLayout[] Pairs;
        public readonly float SwingSeconds;
        public readonly float SwingShare;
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
            float swingShare,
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
            SwingShare = swingShare;
            GaitPeriod = gaitPeriod;
            World = world;
            Settings = settings;
        }
    }
}
