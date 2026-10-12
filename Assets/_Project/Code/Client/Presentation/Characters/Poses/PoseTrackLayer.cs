using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Играет дорожку позы: на кость отдаёт цель её части тела на нынешней доле фазы с весом дорожки.</summary>
    /// <remarks>
    /// Корпус наклоняется от таза: поворот таза уносит позвоночник и грудь, а их наклон и скрутка ложатся сверху
    /// с долями <see cref="TorsoTurn"/>. Шея берёт середину между грудью и головой, когда голову ставит дорожка:
    /// голова, оставленная ровно над откинутым корпусом, иначе ломалась бы на одном суставе. Голову, которая
    /// следит за взглядом, слой не ставит вовсе, а отдаёт её наклон движению тела.
    /// </remarks>
    public sealed class PoseTrackLayer : IHumanoidPoseLayer
    {
        private const float NO_WEIGHT = 0f;
        private const float WHOLE_TURN = 1f;
        private const float FULL_HEIGHT = 1f;
        private const float HEIGHT_TOLERANCE = 1e-4f;
        private const float NECK_SHARE = 0.5f;
        private const float GROUND_PROBE_DOWN = 0.5f;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        private readonly PosePartSample[] _samples = new PosePartSample[PoseTrackSampler.PartCount];
        private readonly FootPlacement _walker;

        private PoseTrackHands _hands = PoseTrackHands.Empty;
        private bool _hasReportedBrokenTrack;

        /// <param name="walker">Шагатель: от него стопа в шаге берёт курс и тазовую точку.</param>
        public PoseTrackLayer(HumanoidPoseLayerKind kind, FootPlacement walker)
        {
            Kind = kind;
            _walker = walker;
        }

        public HumanoidPoseLayerKind Kind { get; }

        public float Weight { get; private set; }

        public bool IsShown => Weight > NO_WEIGHT;

        /// <summary>Наклон, который дорожка добавляет к взгляду головы, радианы с весом.</summary>
        public float HeadLookPitch => IsHeadFollowingLook ? math.radians(Head.LeanDegrees) * Weight : 0f;

        private PosePartSample Hips => _samples[(int)PosePart.Hips];

        private PosePartSample Torso => _samples[(int)PosePart.Torso];

        private PosePartSample Head => _samples[(int)PosePart.Head];

        private float HeightShare => Torso.IsPosed ? Torso.HeightShare : FULL_HEIGHT;

        private bool IsTorsoLowered => math.abs(HeightShare - FULL_HEIGHT) > HEIGHT_TOLERANCE;

        private bool IsHeadFollowingLook => Head.IsPosed && Head.Space == PoseSpace.Look;

        private bool IsHeadPlaced => Head.IsPosed && Head.Space != PoseSpace.Look;

        private Quaternion HipsTurn => TurnOf(Hips, WHOLE_TURN);

        private Quaternion ChestTurn => HipsTurn * TurnOf(Torso, TorsoTurn.CHEST_SHARE);

        /// <param name="phaseShare">Доля фазы от нуля до единицы.</param>
        /// <param name="weight">Ноль — дорожка не видна и костей не трогает.</param>
        public void ShowAt(PoseTrack track, int phaseIndex, float phaseShare, float weight, in PoseTrackHands hands)
        {
            Weight = NO_WEIGHT;

            if (weight <= NO_WEIGHT)
                return;

            if (track == null || track.TryGetPhase(phaseIndex, out PoseTrackPhase phase) == false)
            {
                ReportBrokenTrack(track, phaseIndex);

                return;
            }

            PoseTrackSampler.Sample(phase, phaseShare, _samples);
            _hands = hands;
            Weight = math.saturate(weight);
        }

        /// <summary>Ведёт ли видимая дорожка эту часть тела.</summary>
        public bool IsPosed(PosePart part)
        {
            return IsShown && _samples[(int)part].IsPosed;
        }

        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsShown == false)
                return false;

            switch (bone)
            {
                case CreatureBone.Hips:
                    return TryGetHipsTarget(frame, out target);

                case CreatureBone.Spine:
                case CreatureBone.Chest:
                    return TryGetTorsoTarget(bone, frame, out target);

                case CreatureBone.UpperChest:
                    return TryGetLoweredTarget(bone, frame, out target);

                case CreatureBone.Neck:
                    return TryGetNeckTarget(frame, out target);

                case CreatureBone.Head:
                    return TryGetHeadTarget(frame, out target);

                case CreatureBone.LeftShoulder:
                case CreatureBone.RightShoulder:
                    return TryGetShoulderTarget(bone, frame, out target);

                case CreatureBone.LeftHand:
                    return TryGetHandTarget(bone, CreatureBone.LeftUpperArm, LEFT, frame, out target);

                case CreatureBone.RightHand:
                    return TryGetHandTarget(bone, CreatureBone.RightUpperArm, RIGHT, frame, out target);

                case CreatureBone.LeftFoot:
                    return TryGetFootTarget(bone, PosePart.LeftFoot, LEFT, frame, out target);

                case CreatureBone.RightFoot:
                    return TryGetFootTarget(bone, PosePart.RightFoot, RIGHT, frame, out target);

                default:
                    return false;
            }
        }

        private static Quaternion TurnOf(in PosePartSample sample, float share)
        {
            if (sample.IsPosed == false)
                return Quaternion.identity;

            return math.mul(
                quaternion.RotateY(math.radians(sample.TwistDegrees) * share),
                quaternion.RotateX(math.radians(sample.LeanDegrees) * share)
            );
        }

        private static Quaternion InBody(in HumanoidPoseFrame frame, Quaternion turn, CreatureBone bone)
        {
            return frame.RigTransform.rotation * turn * frame.Rig.RestRotationOf(bone);
        }

        /// <remarks>Модель смотрит вверх по своей Y; крен вокруг клинка разворачивает лезвие, иначе катана резала бы плашмя.</remarks>
        private static Quaternion BladeTurnOf(in PosePartSample sample)
        {
            Vector3 direction = sample.WeaponDirection;
            Quaternion aim = Quaternion.FromToRotation(Vector3.up, direction);
            Quaternion roll = Quaternion.AngleAxis(sample.WeaponRollDegrees, direction);

            return roll * aim;
        }

        private void ReportBrokenTrack(PoseTrack track, int phaseIndex)
        {
            if (_hasReportedBrokenTrack)
                return;

            _hasReportedBrokenTrack = true;
            string trackName = track == null ? "no track" : track.name;
            Debug.LogError($"Pose layer {Kind}: {trackName} has no phase {phaseIndex}, the pose is not shown");
        }

        private bool TryGetHipsTarget(in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (Hips.IsPosed == false)
                return false;

            Vector3 point = PointOf(Hips, RIGHT, frame);
            target = BoneTarget.Place(point, InBody(frame, HipsTurn, CreatureBone.Hips), Weight);

            return true;
        }

        private bool TryGetTorsoTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (Torso.IsPosed == false || TorsoTurn.TryGetShare(bone, out float share) == false)
                return false;

            Quaternion rotation = InBody(frame, HipsTurn * TurnOf(Torso, share), bone);
            target = IsTorsoLowered
                ? BoneTarget.Place(LoweredPointOf(bone, frame), rotation, Weight)
                : BoneTarget.Turn(rotation, Weight);

            return true;
        }

        private bool TryGetLoweredTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsTorsoLowered == false)
                return false;

            target = BoneTarget.Move(LoweredPointOf(bone, frame), Weight);

            return true;
        }

        private bool TryGetNeckTarget(in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsHeadPlaced == false)
                return TryGetLoweredTarget(CreatureBone.Neck, frame, out target);

            Quaternion turn = Quaternion.Slerp(ChestTurn, TurnOf(Head, WHOLE_TURN), NECK_SHARE);
            Quaternion rotation = InBody(frame, turn, CreatureBone.Neck);
            target = IsTorsoLowered
                ? BoneTarget.Place(LoweredPointOf(CreatureBone.Neck, frame), rotation, Weight)
                : BoneTarget.Turn(rotation, Weight);

            return true;
        }

        private bool TryGetHeadTarget(in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (IsHeadPlaced == false)
                return false;

            target = BoneTarget.Turn(InBody(frame, TurnOf(Head, WHOLE_TURN), CreatureBone.Head), Weight);

            return true;
        }

        /// <remarks>Плечо опускается только вдоль корпуса: вбок оно остаётся, иначе сужались бы плечи.</remarks>
        private bool TryGetShoulderTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            Transform shoulder = frame.Rig.BoneOf(bone);

            if (IsTorsoLowered == false || shoulder == null)
                return false;

            Transform parent = shoulder.parent;
            Vector3 bodyUp = frame.RigTransform.rotation * ChestTurn * Vector3.up;
            Vector3 localUp = parent.InverseTransformDirection(bodyUp);
            Vector3 rest = frame.Rig.RestLocalPositionOf(bone);
            float restHeight = Vector3.Dot(rest, localUp);
            Vector3 lowered = rest + localUp * (restHeight * (HeightShare - FULL_HEIGHT));
            target = BoneTarget.Move(parent.TransformPoint(lowered), Weight);

            return true;
        }

        private bool TryGetHandTarget(CreatureBone bone, CreatureBone upperArm, float side, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            PosePart part = HandPartOf(bone);
            PosePartSample sample = _samples[(int)part];

            if (sample.IsPosed == false)
                return false;

            Vector3 point = PointOf(sample, side, frame);
            Transform shoulder = frame.Rig.BoneOf(upperArm);

            if (sample.HasReachLimit && shoulder != null)
                point = (Vector3)FootStepper.WithinJointReach(point, shoulder.position, frame.Body.ArmReach);

            target = BoneTarget.Place(point, HandRotationOf(bone, part, sample, frame), Weight);

            return true;
        }

        /// <remarks>Пустая кисть доворачивается по телу: послушная невидимому оружию, она проворачивалась вокруг себя.</remarks>
        private Quaternion HandRotationOf(CreatureBone bone, PosePart part, in PosePartSample sample, in HumanoidPoseFrame frame)
        {
            bool isHoldingWeapon = part == PosePart.WeaponHand && _hands.HoldsWeapon;

            if (isHoldingWeapon == false)
                return InBody(frame, TurnOf(sample, WHOLE_TURN), bone);

            Quaternion weapon = frame.RigTransform.rotation * BladeTurnOf(sample);

            return weapon * Quaternion.Inverse(_hands.WeaponPlacement) * frame.Rig.RestRotationOf(bone);
        }

        private bool TryGetFootTarget(CreatureBone bone, PosePart part, float side, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            PosePartSample sample = _samples[(int)part];

            if (sample.IsPosed == false)
                return false;

            Vector3 point = PointOf(sample, side, frame);

            if (sample.HasReachLimit && TryGetLegRoot(sample, frame, out Vector3 legRoot))
                point = (Vector3)FootStepper.WithinJointReach(point, legRoot, frame.Body.LegReach);

            target = BoneTarget.Place(point, FootRotationOf(bone, sample, frame), Weight);

            return true;
        }

        /// <remarks>
        /// Стопа в шаге меряется от тазовой точки шагателя, а не от кости таза: пинок идёт из стойки, у которой
        /// своя высота, без проседания и покачивания тела.
        /// </remarks>
        private bool TryGetLegRoot(in PosePartSample sample, in HumanoidPoseFrame frame, out Vector3 legRoot)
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

        /// <remarks>Стопа в шаге сохраняет курс, который ей дал шагатель, — с разворотом носка стойки.</remarks>
        private Quaternion FootRotationOf(CreatureBone bone, in PosePartSample sample, in HumanoidPoseFrame frame)
        {
            if (sample.KeepsWalkerStance == false)
                return InBody(frame, TurnOf(sample, WHOLE_TURN), bone);

            float walkerYaw = bone == CreatureBone.LeftFoot ? _walker.LeftYaw : _walker.RightYaw;
            float yaw = walkerYaw + math.radians(sample.TwistDegrees);

            return BonePlacement.TargetRotationOf(frame.Rig, bone, yaw, math.radians(sample.LeanDegrees));
        }

        /// <summary>Часть, которая ведёт кисть: по стороне, если дорожка их называет, иначе по роли.</summary>
        private PosePart HandPartOf(CreatureBone hand)
        {
            PosePart bySide = hand == CreatureBone.LeftHand ? PosePart.LeftHand : PosePart.RightHand;

            if (_samples[(int)bySide].IsPosed)
                return bySide;

            return hand == _hands.WeaponHand ? PosePart.WeaponHand : PosePart.FreeHand;
        }

        /// <param name="side">Сторона части: по ней ищется место стопы в стойке.</param>
        private static Vector3 PointOf(in PosePartSample sample, float side, in HumanoidPoseFrame frame)
        {
            Vector3 authored = sample.Point;

            switch (sample.Space)
            {
                case PoseSpace.Ground:
                    return GroundPointOf(authored, frame);

                case PoseSpace.StanceFoot:
                    return frame.PosePoint(StanceFootOf(side, frame) + authored);

                default:
                    return frame.PosePoint(authored);
            }
        }

        /// <remarks>Земля ищется недалеко вниз от самой точки; не нашлась — высотой служат ступни.</remarks>
        private static Vector3 GroundPointOf(Vector3 authored, in HumanoidPoseFrame frame)
        {
            Vector3 point = frame.PosePoint(authored);

            if (frame.World == null)
                return point;

            float scale = frame.Body.Scale;
            float ground = PairGroundProbe.GroundBelow(frame.World, point, GROUND_PROBE_DOWN * scale, frame.RigTransform.position.y);
            point.y = ground + authored.y * scale;

            return point;
        }

        /// <summary>Место стопы в обычной стойке в осях тела, для обычного роста.</summary>
        private static Vector3 StanceFootOf(float side, in HumanoidPoseFrame frame)
        {
            CharacterProportions body = frame.Body;

            return new Vector3(side * body.StanceHalfWidth / body.Scale, body.AnkleHeight / body.Scale, 0f);
        }

        /// <summary>Кость корпуса на укороченном звене: её покой в осях уже поставленного родителя, сжатый по высоте.</summary>
        private Vector3 LoweredPointOf(CreatureBone bone, in HumanoidPoseFrame frame)
        {
            Transform boneTransform = frame.Rig.BoneOf(bone);

            if (boneTransform == null)
                return Vector3.zero;

            return boneTransform.parent.TransformPoint(frame.Rig.RestLocalPositionOf(bone) * HeightShare);
        }
    }
}
