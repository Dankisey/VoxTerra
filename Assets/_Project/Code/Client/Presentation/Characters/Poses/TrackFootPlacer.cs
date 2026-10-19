using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Стопы по дорожке: от тела, от стойки или в шаге, как у пинка; поднятая ради веса — только стоя.</summary>
    /// <remarks>
    /// Стопа в шаге меряется от тазовой точки шагателя, а не от кости таза, и сохраняет его курс: пинок идёт из
    /// стойки, у которой своя высота без проседания и покачивания тела, и разворот носка.
    /// </remarks>
    public sealed class TrackFootPlacer
    {
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        private readonly SampledTrack _track;
        private readonly TrackPointFinder _points;
        private readonly FootPlacement _walker;

        public TrackFootPlacer(SampledTrack track, TrackPointFinder points, FootPlacement walker)
        {
            _track = track;
            _points = points;
            _walker = walker;
        }

        /// <returns><c>false</c> и для костей не стоп: их ставят другие.</returns>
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
                point = (Vector3)FootStepper.WithinJointReach(point, legRoot, frame.Body.LegReach);

            target = BoneTarget.Place(point, FootRotationOf(bone, sample, frame), WeightOf(sample));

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
                return PartTurn.InBody(frame, PartTurn.Of(sample, PartTurn.WHOLE), bone);

            float walkerYaw = bone == CreatureBone.LeftFoot ? _walker.LeftYaw : _walker.RightYaw;
            float yaw = walkerYaw + math.radians(sample.TwistDegrees);

            return BonePlacement.TargetRotationOf(frame.Rig, bone, yaw, math.radians(sample.LeanDegrees));
        }
    }
}
