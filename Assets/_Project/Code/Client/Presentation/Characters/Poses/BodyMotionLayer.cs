using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class BodyMotionLayer : IPoseLayer
    {
        private const float NO_PITCH = 0f;

        private readonly HumanoidPose _pose;
        private readonly CharacterAnimationSettings _settings;
        private readonly BonePlacement _bonePlacement;

        public BodyMotionLayer(HumanoidPose pose, CharacterAnimationSettings settings, BonePlacement bonePlacementDependency)
        {
            _bonePlacement = bonePlacementDependency;
            _pose = pose;
            _settings = settings;
        }

        public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

        public void Advance(in HumanoidPoseInput input, Transform rigTransform, in CharacterProportions body, float headTurnOffset)
        {
            FootPlacement feet = _pose.Feet;
            float2 look = new float2(input.Look.x - headTurnOffset, input.Look.y);

            _pose.Body.Update(
                rigTransform.position,
                rigTransform.rotation,
                look,
                input.Action.IsCombatMode,
                feet.BodyVelocity,
                feet.GaitPhase,
                input.IsAirborne,
                body,
                input.Clock.DeltaTime,
                _settings,
                input.Action.IsDodging,
                input.Action.DodgeYaw
            );
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            switch (bone)
            {
                case CreatureBone.Hips:
                    target = HipsTarget(frame);

                    return true;

                case CreatureBone.LeftHand:
                    target = HandTarget(bone, _pose.Body.LeftHand, frame);

                    return true;

                case CreatureBone.RightHand:
                    target = HandTarget(bone, _pose.Body.RightHand, frame);

                    return true;

                case CreatureBone.Head:
                    target = HeadTarget(frame);

                    return true;

                default:
                    target = default(BoneTarget);

                    return false;
            }
        }

        private BoneTarget HipsTarget(in PoseFrame frame)
        {
            BodyMotion body = _pose.Body;
            Vector3 restPosition = frame.RigTransform.TransformPoint(frame.Rig.RestPositionOf(CreatureBone.Hips));
            quaternion orientation = math.mul(
                quaternion.RotateY(frame.BodyYaw + frame.StanceYaw),
                math.mul(quaternion.RotateX(body.Lean), quaternion.RotateZ(body.Roll))
            );
            Vector3 position = restPosition - new Vector3(0f, body.HipDrop, 0f);
            Quaternion rotation = math.mul(orientation, frame.Rig.RestRotationOf(CreatureBone.Hips));

            return new BoneTarget(position, true, rotation, true, BoneTarget.FULL_WEIGHT, false);
        }

        private BoneTarget HandTarget(CreatureBone bone, float3 bodyPoint, in PoseFrame frame)
        {
            float3 point = bodyPoint;
            bool hasGuard = _pose.Equipment.TryGetGuard(out Vector3 guardLocal, out CreatureBone holdingBone);

            if (hasGuard && holdingBone == bone)
                point = frame.PosePoint(guardLocal);

            Quaternion rotation = _bonePlacement.TargetRotationOf(frame.Rig, bone, frame.BodyYaw, NO_PITCH);

            return new BoneTarget((Vector3)point, true, rotation, true, BoneTarget.FULL_WEIGHT, false);
        }

        // Match camera yaw-then-pitch order to avoid sideways head tilt when looking up.
        private BoneTarget HeadTarget(in PoseFrame frame)
        {
            BodyMotion body = _pose.Body;
            float yaw = frame.HeadBaseYaw + body.HeadYaw;
            float pitch = body.HeadPitch + frame.HeadPitchOffset;
            quaternion orientation = math.mul(quaternion.RotateY(yaw), quaternion.RotateX(pitch));
            Quaternion rotation = math.mul(orientation, frame.Rig.RestRotationOf(CreatureBone.Head));

            return new BoneTarget(UnityEngine.Vector3.zero, false, rotation, true, BoneTarget.FULL_WEIGHT, false);
        }
    }
}
