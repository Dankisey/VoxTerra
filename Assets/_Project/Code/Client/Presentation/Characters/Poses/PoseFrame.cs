using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Общий кадр позы; человеческие размеры и ввод присутствуют только у гуманоида.</summary>
    public readonly struct PoseFrame
    {
        public PoseFrame(
            in HumanoidPoseInput input,
            CreatureRigView rig,
            in CharacterProportions body,
            float stanceYaw,
            float headPitchOffset,
            float headBaseYaw,
            IWorld world,
            CharacterAnimationSettings settings,
            float dodgePoseShare = 0f
        )
        {
            Rig = rig;
            World = world;
            Clock = input.Clock;
            HumanData = new HumanoidPoseFrameData(input, body, stanceYaw, headPitchOffset, headBaseYaw, settings, dodgePoseShare);
        }

        public PoseFrame(CreatureRigView rig, IWorld world, in PoseClock clock)
        {
            Rig = rig;
            World = world;
            Clock = clock;
            HumanData = null;
        }

        public CreatureRigView Rig { get; }
        public IWorld World { get; }
        public PoseClock Clock { get; }
        public HumanoidPoseFrameData? HumanData { get; }
        public bool HasHumanoidPose => HumanData.HasValue;

        public HumanoidPoseInput Input => HumanData.Value.Input;
        public CharacterProportions Body => HumanData.Value.Body;
        public CharacterAnimationSettings Settings => HumanData.Value.Settings;
        public float StanceYaw => HumanData.Value.StanceYaw;
        public float HeadPitchOffset => HumanData.Value.HeadPitchOffset;
        public float HeadBaseYaw => HumanData.Value.HeadBaseYaw;
        public float DodgePoseShare => HumanData.Value.DodgePoseShare;

        /// <remarks>Оси видимого тела, а не сетевого корня: сглаживание двигает их отдельно.</remarks>
        public Transform RigTransform => Rig.transform;

        public float BodyYaw => MovementStep.YawOf(RigTransform.rotation);
        public float Scale => HasHumanoidPose ? Body.Scale : RigTransform.lossyScale.y;

        /// <summary>Во сколько раз арматура меньше трансформа тела: у гоблина масштаб внутри арматуры, у игрока — в трансформе.</summary>
        public float ArmatureScale => HasHumanoidPose ? Body.Scale / RigTransform.lossyScale.y : Rig.ArmatureScale;

        /// <summary>Точка позы, заданная для обычного роста в осях тела от ступней, в мире.</summary>
        public Vector3 PosePoint(Vector3 authored)
        {
            return RigTransform.TransformPoint(authored * ArmatureScale);
        }
    }
}
