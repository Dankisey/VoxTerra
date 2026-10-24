using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class TrackTorsoPlacer
    {
        private const float NECK_SHARE = 0.5f;
        private const float FULL_HEIGHT = 1f;
        private const float HIPS_SIDE = 0f;

        private readonly SampledTrack _track;
        private readonly TrackPointFinder _points;
        private readonly PartTurn _partTurn;
        private readonly TorsoTurn _torsoTurn;

        public TrackTorsoPlacer(SampledTrack track, TrackPointFinder points, PartTurn partTurnDependency, TorsoTurn torsoTurnDependency)
        {
            _partTurn = partTurnDependency;
            _torsoTurn = torsoTurnDependency;
            _track = track;
            _points = points;
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            switch (bone)
            {
                case CreatureBone.Hips:
                    return TryGetHipsTarget(frame, out target);

                case CreatureBone.Spine:
                case CreatureBone.Chest:
                    return TryGetSpineTarget(bone, frame, out target);

                case CreatureBone.UpperChest:
                    return TryGetLoweredTarget(bone, frame, out target);

                case CreatureBone.Neck:
                    return TryGetNeckTarget(frame, out target);

                case CreatureBone.Head:
                    return TryGetHeadTarget(frame, out target);

                case CreatureBone.Jaw:
                    return TryGetJawTarget(frame, out target);

                case CreatureBone.LeftShoulder:
                case CreatureBone.RightShoulder:
                    return TryGetShoulderTarget(bone, frame, out target);

                default:
                    target = default(BoneTarget);

                    return false;
            }
        }

        private bool TryGetHipsTarget(in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            PosePartSample hips = _track.Hips;

            if (hips.IsPosed == false)
                return false;

            if (hips.Geometry.Anchor == PoseAnchor.Hips)
            {
                target = HipsTurnOverPoseBeneath(frame);

                return true;
            }

            Vector3 point = _points.PointOf(hips, HIPS_SIDE, frame);
            Quaternion rotation = _partTurn.InBody(frame, _track.HipsTurn, CreatureBone.Hips);
            target = new BoneTarget(point, true, rotation, true, _track.Weight, false);

            return true;
        }

        // Add the turn without reading the current bone rotation, which still belongs to the previous frame.
        private BoneTarget HipsTurnOverPoseBeneath(in PoseFrame frame)
        {
            Quaternion body = frame.RigTransform.rotation;
            Quaternion turnInWorld = body * _track.HipsTurn * Quaternion.Inverse(body);
            Quaternion weightedTurn = Quaternion.Slerp(Quaternion.identity, turnInWorld, _track.Weight);

            return new BoneTarget(UnityEngine.Vector3.zero, false, weightedTurn, true, BoneTarget.FULL_WEIGHT, true);
        }

        private bool TryGetSpineTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.Torso.IsPosed == false || _torsoTurn.TryGetShare(bone, out float share) == false)
                return false;

            Quaternion rotation = SpineRotationOf(bone, share, frame);
            target = _track.IsTorsoLowered
                ? new BoneTarget(LoweredPointOf(bone, frame), true, rotation, true, _track.Weight, false)
                : new BoneTarget(UnityEngine.Vector3.zero, false, rotation, true, _track.Weight, false);

            return true;
        }

        private Quaternion SpineRotationOf(CreatureBone bone, float share, in PoseFrame frame)
        {
            Quaternion turn = _track.HipsTurn * _partTurn.Of(_track.Torso, share);

            if (_track.Torso.Space != PoseSpace.Aim)
                return _partTurn.InBody(frame, turn, bone);

            Quaternion course = quaternion.RotateY(_points.AimYawOf(frame) + frame.StanceYaw);

            return course * turn * frame.Rig.RestRotationOf(bone);
        }

        private bool TryGetLoweredTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.IsTorsoLowered == false)
                return false;

            target = new BoneTarget(LoweredPointOf(bone, frame), true, UnityEngine.Quaternion.identity, false, _track.Weight, false);

            return true;
        }

        private bool TryGetNeckTarget(in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.IsHeadPlaced == false)
                return TryGetLoweredTarget(CreatureBone.Neck, frame, out target);

            Quaternion turn = Quaternion.Slerp(_track.ChestTurn, _partTurn.Of(_track.Head, PartTurn.WHOLE), NECK_SHARE);
            Quaternion rotation = _partTurn.InBody(frame, turn, CreatureBone.Neck);
            target = _track.IsTorsoLowered
                ? new BoneTarget(LoweredPointOf(CreatureBone.Neck, frame), true, rotation, true, _track.Weight, false)
                : new BoneTarget(UnityEngine.Vector3.zero, false, rotation, true, _track.Weight, false);

            return true;
        }

        private bool TryGetHeadTarget(in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.IsHeadPlaced == false)
                return false;

            Quaternion turn = _partTurn.Of(_track.Head, PartTurn.WHOLE);
            Quaternion rotation = _partTurn.InBody(frame, turn, CreatureBone.Head);
            bool hasOffset = _track.Head.Space == PoseSpace.Body && math.lengthsq(_track.Head.Point) > 0f;
            target = hasOffset
                ? new BoneTarget(HeadPointOf(frame), true, rotation, true, _track.Weight, false)
                : new BoneTarget(UnityEngine.Vector3.zero, false, rotation, true, _track.Weight, false);

            return true;
        }

        private Vector3 HeadPointOf(in PoseFrame frame)
        {
            Transform head = frame.Rig.BoneOf(CreatureBone.Head);
            Vector3 rest = head.parent.TransformPoint(frame.Rig.RestLocalPositionOf(CreatureBone.Head));
            Vector3 offset = frame.PosePoint(_track.Head.Point) - frame.PosePoint(Vector3.zero);

            return rest + offset;
        }

        private bool TryGetJawTarget(in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            PosePartSample jaw = _track.Of(PosePart.Jaw);
            bool hasJawPose = jaw.IsPosed && frame.Rig.BoneOf(CreatureBone.Jaw) != null;

            if (hasJawPose == false)
                return false;

            Quaternion rest = frame.Rig.RestRotationOf(CreatureBone.Jaw);
            Quaternion turnInBone = Quaternion.Inverse(rest) * _partTurn.Of(jaw, PartTurn.WHOLE) * rest;
            Quaternion rotation = frame.Rig.RestLocalRotationOf(CreatureBone.Jaw) * turnInBone;
            target = new BoneTarget(UnityEngine.Vector3.zero, false, rotation, true, _track.Weight * jaw.PartWeight, false, isInParentAxes: true);

            return true;
        }

        private bool TryGetShoulderTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            Transform shoulder = frame.Rig.BoneOf(bone);

            if (_track.IsTorsoLowered == false || shoulder == null)
                return false;

            Transform parent = shoulder.parent;
            Vector3 bodyUp = frame.RigTransform.rotation * _track.ChestTurn * Vector3.up;
            Vector3 localUp = parent.InverseTransformDirection(bodyUp);
            Vector3 rest = frame.Rig.RestLocalPositionOf(bone);
            float restHeight = Vector3.Dot(rest, localUp);
            Vector3 lowered = rest + localUp * (restHeight * (_track.HeightShare - FULL_HEIGHT));
            target = new BoneTarget(parent.TransformPoint(lowered), true, UnityEngine.Quaternion.identity, false, _track.Weight, false);

            return true;
        }

        private Vector3 LoweredPointOf(CreatureBone bone, in PoseFrame frame)
        {
            Transform boneTransform = frame.Rig.BoneOf(bone);

            if (boneTransform == null)
                return Vector3.zero;

            return boneTransform.parent.TransformPoint(frame.Rig.RestLocalPositionOf(bone) * _track.HeightShare);
        }
    }
}
