using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class TrackFootPlacer
    {
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        private readonly SampledTrack _track;
        private readonly TrackPointFinder _points;
        private readonly FootPlacement _walker;
        private readonly BonePlacement _bonePlacement;
        private readonly FootReach _footReach;
        private readonly PartTurn _partTurn;

        public TrackFootPlacer(SampledTrack track, TrackPointFinder points, FootPlacement walker,
            BonePlacement bonePlacementDependency,
            FootReach footReachDependency,
            PartTurn partTurnDependency
        )
        {
            _bonePlacement = bonePlacementDependency;
            _footReach = footReachDependency;
            _partTurn = partTurnDependency;
            _track = track;
            _points = points;
            _walker = walker;
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            switch (bone)
            {
                case CreatureBone.LeftFoot:
                    return TryGetFootTarget(bone, PosePart.LeftFoot, LEFT, frame, out target);

                case CreatureBone.RightFoot:
                    return TryGetFootTarget(bone, PosePart.RightFoot, RIGHT, frame, out target);

                default:
                    target = default(BoneTarget);

                    return false;
            }
        }

        private bool TryGetFootTarget(CreatureBone bone, PosePart part, float side, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            PosePartSample sample = _track.Of(part);

            if (sample.IsPosed == false)
                return false;

            Vector3 point = _points.PointOf(sample, side, frame);

            if (sample.HasReachLimit && TryGetLegRoot(sample, frame, out Vector3 legRoot))
                point = (Vector3)_footReach.WithinJointReach(point, legRoot, frame.Body.LegReach);

            target = new BoneTarget(point, true, FootRotationOf(bone, sample, frame), true, WeightOf(sample), false);

            return true;
        }

        private float WeightOf(in PosePartSample sample)
        {
            float walkerShare = sample.Geometry.YieldsToWalking ? _walker.WalkingShare : 0f;

            return _track.Weight * (1f - walkerShare);
        }

        private bool TryGetLegRoot(in PosePartSample sample, in PoseFrame frame, out Vector3 legRoot)
        {
            if (sample.KeepsWalkerStance)
            {
                legRoot = _walker.Hip;

                return true;
            }

            Transform hips = frame.Rig.BoneOf(CreatureBone.Hips);
            legRoot = hips == null ? Vector3.zero : hips.position;

            return hips != null;
        }

        private Quaternion FootRotationOf(CreatureBone bone, in PosePartSample sample, in PoseFrame frame)
        {
            if (sample.KeepsWalkerStance == false)
                return _partTurn.InBody(frame, _partTurn.Of(sample, PartTurn.WHOLE), bone);

            float walkerYaw = bone == CreatureBone.LeftFoot ? _walker.LeftYaw : _walker.RightYaw;
            float yaw = walkerYaw + math.radians(sample.TwistDegrees);

            return _bonePlacement.TargetRotationOf(frame.Rig, bone, yaw, math.radians(sample.LeanDegrees));
        }
    }
}
