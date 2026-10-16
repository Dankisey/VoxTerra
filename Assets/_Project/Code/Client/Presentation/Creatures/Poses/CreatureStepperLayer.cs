using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    /// <summary>Тот же сценарий шагателя; попавшую в стену лапу выдвигает к корню тела.</summary>
    public sealed class CreatureStepperLayer : IPoseLayer
    {
        private readonly CreatureBody _body;

        public CreatureStepperLayer(CreatureBody body)
        {
            _body = body;
        }

        public PoseLayerKind Kind => PoseLayerKind.Stepper;

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool areLegsFlown = _body.HasWings && (_body.Pose.IsGrounded == false || _body.IsFlightRequested);

            if (areLegsFlown)
                return false;

            if (_body.Feet.TryGetTarget(bone, frame, out target) == false)
                return false;

            float3 point = default(float3);
            bool isLeaning = false;
            bool hasWall = frame.World != null && WallPawPlacement.TryMoveOutOfWall(
                frame.World, target.Position, _body.Root.transform.position, out point, out isLeaning
            );

            if (hasWall == false)
                return true;

            if (isLeaning)
            {
                int leg = _body.Feet.LegOf(bone);
                Quaternion rotation = BonePlacement.TargetRotationOf(frame.Rig, bone, _body.Feet.FootYawOf(leg), WallPawPlacement.WALL_PITCH);
                target = BoneTarget.Place(point, rotation, BoneTarget.FULL_WEIGHT);
            }
            else
            {
                target = BoneTarget.Place(point, target.Rotation, BoneTarget.FULL_WEIGHT);
            }

            return true;
        }
    }
}
