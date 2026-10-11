using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Общее для всех слоёв в одном кадре: вход, арматура, пропорции и повороты, выведенные до сборки.</summary>
    public readonly struct HumanoidPoseFrame
    {
        public HumanoidPoseFrame(
            in HumanoidPoseInput input,
            CreatureRigView rig,
            in CharacterProportions body,
            float stanceYaw,
            float headPitchOffset,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            Input = input;
            Rig = rig;
            Body = body;
            StanceYaw = stanceYaw;
            HeadPitchOffset = headPitchOffset;
            World = world;
            Settings = settings;
        }

        public HumanoidPoseInput Input { get; }

        public CreatureRigView Rig { get; }

        public CharacterProportions Body { get; }

        /// <summary>Доворот таза и стоп в стойку лучника, радианы.</summary>
        public float StanceYaw { get; }

        /// <summary>Встречный наклон головы из позы действия: держит её горизонтально, когда корпус складывается.</summary>
        public float HeadPitchOffset { get; }

        /// <summary>Воксели, по которым слои ищут опоры.</summary>
        public IWorld World { get; }

        public CharacterAnimationSettings Settings { get; }

        /// <remarks>Оси видимого тела, а не сетевого корня: сглаживание двигает их отдельно.</remarks>
        public Transform RigTransform => Rig.transform;

        public float BodyYaw => MovementStep.YawOf(Rig.transform.rotation);
    }
}
