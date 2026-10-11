using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Стопы там, где их держит шагатель; в рывке задняя отстаёт.</summary>
    /// <remarks>Курс стопы — от шагателя, а не от корпуса: опорная стопа держит курс, с которым встала, иначе выглядит приклеенной.</remarks>
    public sealed class StepperLayer : IHumanoidPoseLayer
    {
        private readonly FootPlacement _feet;
        private readonly BodyMotion _body;
        private readonly CharacterAnimationSettings _settings;

        public StepperLayer(FootPlacement feet, BodyMotion body, CharacterAnimationSettings settings)
        {
            _feet = feet;
            _body = body;
            _settings = settings;
        }

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.Stepper;

        /// <param name="rotation">Поворот тела с доворотом в стойку лучника: стопы считаются в нём.</param>
        public void Advance(in HumanoidPoseInput input, float3 root, quaternion rotation, in CharacterProportions body, IWorld world)
        {
            float deltaTime = input.Clock.DeltaTime;

            if (input.IsSteppingUp)
            {
                _feet.UpdateSteppingUp(root, rotation, body, input.StepUpDirection, deltaTime, world, _settings);

                return;
            }

            _feet.Update(root, rotation, body, input.IsGrounded, deltaTime, world, _settings);
        }

        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool isLeft = bone == CreatureBone.LeftFoot;

            if (isLeft == false && bone != CreatureBone.RightFoot)
                return false;

            float dodgeTrail = _settings.Pose.DodgeFootTrail * frame.Body.Scale;
            float3 foot = isLeft ? _feet.LeftFoot : _feet.RightFoot;
            float3 position = DodgePose.TrailingFoot(foot, frame.Input.Action.DodgeYaw, _body.DodgePoseShare, dodgeTrail);
            float yaw = isLeft ? _feet.LeftYaw : _feet.RightYaw;
            float pitch = isLeft ? _feet.LeftPitch : _feet.RightPitch;
            Quaternion rotation = BonePlacement.TargetRotationOf(frame.Rig, bone, yaw, pitch);
            target = BoneTarget.Place((Vector3)position, rotation, BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}
