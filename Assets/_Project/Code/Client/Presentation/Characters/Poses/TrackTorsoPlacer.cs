using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Таз, корпус, шея, голова и плечи по дорожке.</summary>
    /// <remarks>
    /// Корпус наклоняется от таза: поворот таза уносит позвоночник и грудь, а их наклон и скрутка ложатся сверху
    /// с долями <see cref="TorsoTurn"/>. Шея берёт середину между грудью и головой, когда голову ставит дорожка:
    /// голова, оставленная ровно над откинутым корпусом, иначе ломалась бы на одном суставе. Голову, которая
    /// следит за взглядом, дорожка не ставит вовсе, и шея тогда не трогается. Таз с якорем в самом тазу
    /// (<see cref="PoseAnchor.Hips"/>) остаётся, где его поставила поза под ним, — с покачиванием, приседом и наклоном
    /// шагателя, — и только доворачивается: так боковой удар крутит тело, не отбирая его у ходьбы.
    /// </remarks>
    public sealed class TrackTorsoPlacer
    {
        private const float NECK_SHARE = 0.5f;
        private const float FULL_HEIGHT = 1f;
        private const float HIPS_SIDE = 0f;

        private readonly SampledTrack _track;
        private readonly TrackPointFinder _points;

        public TrackTorsoPlacer(SampledTrack track, TrackPointFinder points)
        {
            _track = track;
            _points = points;
        }

        /// <returns><c>false</c> и для костей не корпуса: их ставят другие.</returns>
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
            Quaternion rotation = PartTurn.InBody(frame, _track.HipsTurn, CreatureBone.Hips);
            target = BoneTarget.Place(point, rotation, _track.Weight);

            return true;
        }

        /// <remarks>
        /// Добавка, а не цель от нынешнего поворота кости: цели собираются до того, как кость встанет в покой,
        /// и поворот от неё прибавлял бы скрутку к скрутке прошлого кадра — таз крутился бы волчком.
        /// </remarks>
        private BoneTarget HipsTurnOverPoseBeneath(in PoseFrame frame)
        {
            Quaternion body = frame.RigTransform.rotation;
            Quaternion turnInWorld = body * _track.HipsTurn * Quaternion.Inverse(body);
            Quaternion weightedTurn = Quaternion.Slerp(Quaternion.identity, turnInWorld, _track.Weight);

            return BoneTarget.AddTurn(weightedTurn);
        }

        private bool TryGetSpineTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.Torso.IsPosed == false || TorsoTurn.TryGetShare(bone, out float share) == false)
                return false;

            Quaternion rotation = SpineRotationOf(bone, share, frame);
            target = _track.IsTorsoLowered
                ? BoneTarget.Place(LoweredPointOf(bone, frame), rotation, _track.Weight)
                : BoneTarget.Turn(rotation, _track.Weight);

            return true;
        }

        /// <remarks>В прицеле корпус встаёт на курс прицела и стойки лучника, а не на курс тела.</remarks>
        private Quaternion SpineRotationOf(CreatureBone bone, float share, in PoseFrame frame)
        {
            Quaternion turn = _track.HipsTurn * PartTurn.Of(_track.Torso, share);

            if (_track.Torso.Space != PoseSpace.Aim)
                return PartTurn.InBody(frame, turn, bone);

            Quaternion course = quaternion.RotateY(_points.AimYawOf(frame) + frame.StanceYaw);

            return course * turn * frame.Rig.RestRotationOf(bone);
        }

        private bool TryGetLoweredTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.IsTorsoLowered == false)
                return false;

            target = BoneTarget.Move(LoweredPointOf(bone, frame), _track.Weight);

            return true;
        }

        private bool TryGetNeckTarget(in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.IsHeadPlaced == false)
                return TryGetLoweredTarget(CreatureBone.Neck, frame, out target);

            Quaternion turn = Quaternion.Slerp(_track.ChestTurn, PartTurn.Of(_track.Head, PartTurn.WHOLE), NECK_SHARE);
            Quaternion rotation = PartTurn.InBody(frame, turn, CreatureBone.Neck);
            target = _track.IsTorsoLowered
                ? BoneTarget.Place(LoweredPointOf(CreatureBone.Neck, frame), rotation, _track.Weight)
                : BoneTarget.Turn(rotation, _track.Weight);

            return true;
        }

        private bool TryGetHeadTarget(in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (_track.IsHeadPlaced == false)
                return false;

            Quaternion turn = PartTurn.Of(_track.Head, PartTurn.WHOLE);
            Quaternion rotation = PartTurn.InBody(frame, turn, CreatureBone.Head);
            bool hasOffset = _track.Head.Space == PoseSpace.Body && math.lengthsq(_track.Head.Point) > 0f;
            target = hasOffset
                ? BoneTarget.Place(HeadPointOf(frame), rotation, _track.Weight)
                : BoneTarget.Turn(rotation, _track.Weight);

            return true;
        }

        /// <remarks>Сдвиг от покоя в уже поставленной шее: не накапливается и не качается вместе с поворотом головы.</remarks>
        private Vector3 HeadPointOf(in PoseFrame frame)
        {
            Transform head = frame.Rig.BoneOf(CreatureBone.Head);
            Vector3 rest = head.parent.TransformPoint(frame.Rig.RestLocalPositionOf(CreatureBone.Head));
            Vector3 offset = frame.PosePoint(_track.Head.Point) - frame.PosePoint(Vector3.zero);

            return rest + offset;
        }

        /// <remarks>Челюсть наследует уже собранную голову, включая её покачивание и наклон корпуса.</remarks>
        private bool TryGetJawTarget(in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            PosePartSample jaw = _track.Of(PosePart.Jaw);
            bool hasJawPose = jaw.IsPosed && frame.Rig.BoneOf(CreatureBone.Jaw) != null;

            if (hasJawPose == false)
                return false;

            Quaternion rest = frame.Rig.RestRotationOf(CreatureBone.Jaw);
            Quaternion turnInBone = Quaternion.Inverse(rest) * PartTurn.Of(jaw, PartTurn.WHOLE) * rest;
            Quaternion rotation = frame.Rig.RestLocalRotationOf(CreatureBone.Jaw) * turnInBone;
            target = BoneTarget.TurnInParent(rotation, _track.Weight * jaw.PartWeight);

            return true;
        }

        /// <remarks>Плечо опускается только вдоль корпуса: вбок оно остаётся, иначе сужались бы плечи.</remarks>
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
            target = BoneTarget.Move(parent.TransformPoint(lowered), _track.Weight);

            return true;
        }

        /// <summary>Кость корпуса на укороченном звене: её покой в осях уже поставленного родителя, сжатый по высоте.</summary>
        private Vector3 LoweredPointOf(CreatureBone bone, in PoseFrame frame)
        {
            Transform boneTransform = frame.Rig.BoneOf(bone);

            if (boneTransform == null)
                return Vector3.zero;

            return boneTransform.parent.TransformPoint(frame.Rig.RestLocalPositionOf(bone) * _track.HeightShare);
        }
    }
}
