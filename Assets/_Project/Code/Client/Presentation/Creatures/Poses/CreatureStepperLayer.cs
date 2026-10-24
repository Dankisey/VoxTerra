using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using UnityEngine;
using Unity.Mathematics;
using _Project.Code.Client.Presentation.Creatures;

namespace _Project.Code.Client.Presentation.Creatures.Poses
{
    public sealed class CreatureStepperLayer : IPoseLayer
    {
        private readonly CreatureBody _body;
        private readonly BonePlacement _bonePlacement;
        private readonly WallPawPlacement _wallPawPlacement;

        public CreatureStepperLayer(CreatureBody body, BonePlacement bonePlacementDependency, WallPawPlacement wallPawPlacementDependency)
        {
            _bonePlacement = bonePlacementDependency;
            _wallPawPlacement = wallPawPlacementDependency;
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
            bool hasWall = frame.World != null && _wallPawPlacement.TryMoveOutOfWall(
                frame.World, target.Position, _body.Root.transform.position, out point, out isLeaning
            );

            if (hasWall == false)
                return true;

            if (isLeaning)
            {
                int leg = _body.Feet.LegOf(bone);
                Quaternion rotation = _bonePlacement.TargetRotationOf(frame.Rig, bone, _body.Feet.FootYawOf(leg), WallPawPlacement.WALL_PITCH);
                target = new BoneTarget(point, true, rotation, true, BoneTarget.FULL_WEIGHT, false);
            }
            else
            {
                target = new BoneTarget(point, true, target.Rotation, true, BoneTarget.FULL_WEIGHT, false);
            }

            return true;
        }
    }
}
