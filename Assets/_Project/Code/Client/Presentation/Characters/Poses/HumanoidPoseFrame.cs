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
            float headBaseYaw,
            IWorld world,
            CharacterAnimationSettings settings,
            float dodgePoseShare = 0f
        )
        {
            Input = input;
            Rig = rig;
            Body = body;
            StanceYaw = stanceYaw;
            HeadPitchOffset = headPitchOffset;
            HeadBaseYaw = headBaseYaw;
            World = world;
            Settings = settings;
            DodgePoseShare = dodgePoseShare;
        }

        public HumanoidPoseInput Input { get; }

        public CreatureRigView Rig { get; }

        public CharacterProportions Body { get; }

        /// <summary>Доворот таза и стоп в стойку лучника, радианы.</summary>
        public float StanceYaw { get; }

        /// <summary>Встречный наклон головы из позы действия: держит её горизонтально, когда корпус складывается.</summary>
        public float HeadPitchOffset { get; }

        /// <summary>Курс, от которого голова отсчитывает поворот к взгляду: с луком — курс прицела, иначе курс тела.</summary>
        public float HeadBaseYaw { get; }

        /// <summary>Воксели, по которым слои ищут опоры.</summary>
        public IWorld World { get; }

        public CharacterAnimationSettings Settings { get; }

        /// <summary>Свежая доля позы рывка: движение тела уже продвинуто после шагателя.</summary>
        public float DodgePoseShare { get; }

        /// <remarks>Оси видимого тела, а не сетевого корня: сглаживание двигает их отдельно.</remarks>
        public Transform RigTransform => Rig.transform;

        public float BodyYaw => MovementStep.YawOf(Rig.transform.rotation);

        /// <summary>Во сколько раз арматура меньше трансформа тела: у гоблина масштаб внутри арматуры, у игрока — в трансформе.</summary>
        public float ArmatureScale => Body.Scale / Rig.transform.lossyScale.y;

        /// <summary>Точка позы, заданная для обычного роста в осях тела от ступней, в мире.</summary>
        public Vector3 PosePoint(Vector3 authored)
        {
            return Rig.transform.TransformPoint(authored * ArmatureScale);
        }
    }
}
