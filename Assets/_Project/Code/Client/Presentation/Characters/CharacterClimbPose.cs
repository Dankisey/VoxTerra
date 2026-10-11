using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>Снимаемый слой: перед кадром кости возвращаются, поэтому добавка не копится.</remarks>
    public sealed class CharacterClimbPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float HOLD_WEIGHT = 0.05f;
        private const float OPPOSITE_PHASE = 0.5f;
        private const float SAME_PHASE = 0f;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const int HIPS = 0;
        private const int SPINE = 1;
        private const int CHEST = 2;
        private const int LEFT_HAND = 3;
        private const int RIGHT_HAND = 4;
        private const int LEFT_FOOT = 5;
        private const int RIGHT_FOOT = 6;
        private const int HEAD = 7;
        private const int LIMB_COUNT = 4;

        private const float BODY_INSIDE_MARGIN = 0.1f;

        /// <summary>Шаг тела короче этого за кадр не меняет направление перехвата: висящий не поворачивает цикл.</summary>
        private const float MIN_MOTION_STEP = 0.0005f;

        private const float MOTION_TURN_SECONDS = 0.08f;

        /// <summary>Вперёд за плоскость стены, в метрах.</summary>
        private const float HAND_REACH_AHEAD = 0.4f;

        /// <summary>Как далеко вперёд за плоскость стены стопа ищет грань, в метрах: под карнизом стена отступает.</summary>
        private const float FOOT_REACH_AHEAD = 0.6f;

        private const float FOOT_REACH_SHARE = 1f;

        /// <summary>Дальше этого от своего места опора забывается, в метрах: тело ушло рывком, например по reconcile.</summary>
        private const float FORGET_HOLD_DISTANCE = 0.8f;

        /// <summary>Зазор между левой и правой конечностью в самой близкой точке хода вбок, в метрах.</summary>
        private const float NO_CROSS_GAP = 0.05f;

        private const float MIN_FEET_GAP = 0.3f;

        private const float MIN_HANDS_GAP = 0.35f;

        private const float RELEASE_REACH_SHARE = 1.15f;

        private const float SLIP_CEILING_CLEARANCE = 0.1f;

        private const float CEILING_SEARCH_MARGIN = 0.1f;

        /// <summary>Полтолщины корпуса, в метрах: лёжа на спине, грудь выше таза на столько.</summary>
        private const float BODY_HALF_DEPTH = 0.25f;

        private const float REGRAB_SECONDS = 0.12f;

        private const int LEAN_SEARCH_STEPS = 5;

        private const float REACH_TOLERANCE = 0.02f;

        /// <summary>С какой доли выхода из-под карниза тело можно подбросить к кромке: раньше голова зашла бы в него.</summary>
        private const float LIFT_START_OUT_SHARE = 0.85f;

        private const float LIP_REACH_SHARE = 0.3f;

        /// <summary>За сколько секунд показанная доля перехода догоняет симуляцию: она меняется раз в тик.</summary>
        private const float PROGRESS_FOLLOW_SECONDS = 0.05f;

        private const float GRIP_ABOVE_LIP_BOTTOM = 0.05f;

        private const float LEAD_FOOT_START_RISE_SHARE = 0.6f;

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot,
            CreatureBone.Head
        };

        private readonly Vector3[] _localPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _localRotations = new Quaternion[_bones.Length];
        private readonly Vector3[] _worldPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _worldRotations = new Quaternion[_bones.Length];

        /// <summary>Опоры стоящих конечностей в мире: пока конечность стоит, она не едет вместе с телом.</summary>
        private readonly ClimbHold[] _holds = new ClimbHold[LIMB_COUNT];
        private readonly bool[] _hasHolds = new bool[LIMB_COUNT];

        private readonly ClimbHold[] _swingStarts = new ClimbHold[LIMB_COUNT];
        private readonly bool[] _hasSwingStarts = new bool[LIMB_COUNT];

        private readonly Vector3[] _regrabStarts = new Vector3[LIMB_COUNT];
        private readonly float[] _regrabSecondsLeft = new float[LIMB_COUNT];

        private ClimbState _climb;

        private float _shownProgress;
        private float _fadeShare;
        private float _pathMeters;

        /// <summary>Единичное направление движения тела по стене, в мире.</summary>
        private Vector3 _motion = Vector3.up;
        private Vector3 _lastRoot;
        private bool _hasLastRoot;
        private bool _hasAppliedPose;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);

        /// <summary>Держатся ли руки за стену: оружие на это время убирается.</summary>
        public bool IsHoldingWall => Weight > HOLD_WEIGHT;

        /// <remarks>Последнее состояние у стены запоминается: на отпускании поза гаснет у той же стены.</remarks>
        public void Advance(ClimbState climb, Vector3 rootPosition, Quaternion rootRotation, float deltaTime, CharacterClimbPoseSettings settings)
        {
            bool isOnWall = climb.Mode != ClimbMode.None;
            bool isSameTransition = climb.Mode == _climb.Mode && ClimbTransition.IsGoing(climb);
            float progressFollow = 1f - Mathf.Exp(-math.max(deltaTime, 0f) / PROGRESS_FOLLOW_SECONDS);

            _shownProgress = isSameTransition
                ? Mathf.Lerp(_shownProgress, climb.TransitionProgress, progressFollow)
                : climb.TransitionProgress;

            if (isOnWall)
                _climb = climb;

            bool isClimbing = isOnWall && climb.Mode != ClimbMode.Mantling;

            if (isClimbing && _hasLastRoot)
            {
                Vector3 step = rootPosition - _lastRoot;
                _pathMeters += step.magnitude;
                FollowMotion(step, FlatForwardOf(rootRotation, Vector3.forward), deltaTime);
            }

            if (isClimbing == false)
                ForgetHolds();

            if (isOnWall == false)
            {
                _pathMeters = 0f;
                _motion = Vector3.up;
            }

            _lastRoot = rootPosition;
            _hasLastRoot = true;

            float fadeSeconds = isOnWall ? settings.GrabSeconds : settings.ReleaseSeconds;
            float wantedShare = isOnWall ? FULL_WEIGHT : NO_WEIGHT;
            float fadeStep = math.max(deltaTime, 0f) / fadeSeconds;
            _fadeShare = Mathf.MoveTowards(_fadeShare, wantedShare, fadeStep);

            for (int limb = 0; limb < LIMB_COUNT; limb++)
                _regrabSecondsLeft[limb] = math.max(0f, _regrabSecondsLeft[limb] - math.max(deltaTime, 0f));
        }

        public void RestorePose(CreatureRigView rig)
        {
            if (_hasAppliedPose == false)
                return;

            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);

                if (bone != null)
                    bone.SetLocalPositionAndRotation(_localPositions[index], _localRotations[index]);
            }

            _hasAppliedPose = false;
        }

        /// <param name="shape">Форма тела: радиус — от ступней до грани стены, высота — где внутри тела искать опоры.</param>
        /// <param name="world">Воксели, по которым конечности ищут опору; <c>null</c> — ставить на плоскость стены без проверки.</param>
        public void Apply(
            CreatureRigView rig,
            in CharacterProportions body,
            MovementBody shape,
            CharacterClimbPoseSettings settings,
            IWorld world
        )
        {
            RestorePose(rig);

            bool hasWall = _climb.Wall != ClimbWallSide.None;

            if (Weight <= NO_WEIGHT || hasWall == false)
                return;

            CapturePose(rig);

            Vector3 wallDirection = WallFinder.DirectionOf(_climb.Wall);
            bool isMantling = _climb.Mode == ClimbMode.Mantling;
            Vector3 root = rig.transform.position;
            Vector3 facing = isMantling ? wallDirection : FlatForwardOf(rig.transform.rotation, wallDirection);
            WallFrame frame = new WallFrame(root, facing, shape, settings.HandReach * body.Scale, world);

            if (isMantling)
                ApplyMantle(rig, body, settings, frame);
            else
                ApplyClimb(rig, body, settings, frame);

            _hasAppliedPose = true;
        }

        public void Reset(CreatureRigView rig)
        {
            RestorePose(rig);
            _fadeShare = NO_WEIGHT;
            _shownProgress = 0f;
            _pathMeters = 0f;
            _motion = Vector3.up;
            _hasLastRoot = false;
            _climb = default(ClimbState);
            ForgetHolds();
        }

        private void ApplyClimb(CreatureRigView rig, in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame)
        {
            float stride = settings.Stride * body.Scale;
            float surgeOffset = ClimbLimbCycle.SurgeOffset(_pathMeters, stride, settings.PlantShare, settings.SurgeHeight * body.Scale);
            Vector3 surge = _motion * surgeOffset;
            float leanBack = LeanBackOnWall(settings);
            float slipLift = SlipLift(body, settings, frame, leanBack);
            bool isPassingOverhang = _climb.Mode == ClimbMode.PassingOverhang;
            float firstLean = isPassingOverhang ? settings.LeanBackDegrees : leanBack;

            // Корпус ставится до поиска опор: досягаемость меряется от настоящих плеч и таза, иначе опора
            // бралась по прикидке и тут же отпускалась по суставу — конечность дёргалась.
            PlaceTorso(rig, body, settings, frame, -firstLean, surge + Vector3.up * slipLift);

            float handHeight = body.ShoulderHeight + settings.HandRaise * body.Scale + slipLift;
            float footHeight = settings.FootRaise * body.Scale + slipLift;
            Vector3 leftShoulder = JointOf(rig, CreatureBone.LeftUpperArm, frame);
            Vector3 rightShoulder = JointOf(rig, CreatureBone.RightUpperArm, frame);
            Vector3 hips = JointOf(rig, CreatureBone.Hips, frame);

            ClimbHold leftHand = AimLimb(body, settings, frame, LEFT_HAND, LEFT * settings.HandSide, handHeight, SAME_PHASE, leftShoulder);
            ClimbHold rightHand = AimLimb(body, settings, frame, RIGHT_HAND, RIGHT * settings.HandSide, handHeight, OPPOSITE_PHASE, rightShoulder);
            ClimbHold leftFoot = AimLimb(body, settings, frame, LEFT_FOOT, LEFT * settings.FootSide, footHeight, OPPOSITE_PHASE, hips);
            ClimbHold rightFoot = AimLimb(body, settings, frame, RIGHT_FOOT, RIGHT * settings.FootSide, footHeight, SAME_PHASE, hips);

            KeepApart(ref leftHand, ref rightHand, MIN_HANDS_GAP * body.Scale, frame);
            KeepApart(ref leftFoot, ref rightFoot, MIN_FEET_GAP * body.Scale, frame);

            if (isPassingOverhang)
            {
                float lipOutShare = LipOutShare(frame.Root);
                float lipHold = LipHoldWeight();
                leftHand = ClimbHold.Between(leftHand, OnLipEdge(body, settings, frame, LEFT), lipHold);
                rightHand = ClimbHold.Between(rightHand, OnLipEdge(body, settings, frame, RIGHT), lipHold);

                Vector3 lift = Vector3.up * LiftToReach(rig, body, frame, leftHand, rightHand, lipOutShare);
                PlaceTorsoKeepingHands(rig, body, settings, frame, leanBack, surge + lift, leftHand, rightHand);
            }

            TiltHead(rig, frame, settings.HeadUpDegrees);
            KeepHeadUnderCeiling(rig, body, frame);

            PlaceHand(rig, body, LEFT_HAND, CreatureBone.LeftUpperArm, leftHand, frame);
            PlaceHand(rig, body, RIGHT_HAND, CreatureBone.RightUpperArm, rightHand, frame);
            PlaceFoot(rig, body, LEFT_FOOT, leftFoot, frame);
            PlaceFoot(rig, body, RIGHT_FOOT, rightFoot, frame);
        }

        private void KeepHeadUnderCeiling(CreatureRigView rig, in CharacterProportions body, WallFrame frame)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);
            Transform hips = rig.BoneOf(CreatureBone.Hips);
            bool hasBones = head != null && hips != null && frame.World != null;

            if (hasBones == false)
                return;

            float headSize = (CharacterRigConstants.RIG_HEIGHT - rig.RestPositionOf(CreatureBone.Head).y) * body.Scale;
            Vector3 headUp = head.rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Head)) * Vector3.up;
            float headTopRise = Mathf.Max(0f, headUp.y * headSize);
            float searchHeight = headTopRise + SLIP_CEILING_CLEARANCE * body.Scale + CEILING_SEARCH_MARGIN;
            bool hasCeiling = VoxelRaycast.TryFirstSolid(frame.World, head.position, Vector3.up, searchHeight, out float ceilingDistance);

            if (hasCeiling == false)
                return;

            float sink = headTopRise + SLIP_CEILING_CLEARANCE * body.Scale - ceilingDistance;

            if (sink > 0f)
                hips.position -= Vector3.up * sink;
        }

        private static Vector3 JointOf(CreatureRigView rig, CreatureBone bone, WallFrame frame)
        {
            Transform joint = rig.BoneOf(bone);

            return joint != null ? joint.position : frame.Root;
        }

        /// <remarks>Под глубоким карнизом коробка симуляции остаётся внизу, и из неё кисти не достали бы до его нижней грани.</remarks>
        private float SlipLift(in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame, float leanBackDegrees)
        {
            if (_climb.Mode != ClimbMode.Slipping)
                return 0f;

            float lean = leanBackDegrees * Mathf.Deg2Rad;
            float lipBottom = _climb.TransitionFrom.y + frame.Height;
            float headTopAboveHips = (CharacterRigConstants.RIG_HEIGHT * body.Scale - body.HipHeight) * Mathf.Cos(lean);
            float chestAboveHips = BODY_HALF_DEPTH * body.Scale * Mathf.Sin(lean);
            float highestTop = Mathf.Max(headTopAboveHips, chestAboveHips);
            float highestHips = lipBottom - SLIP_CEILING_CLEARANCE * body.Scale - highestTop;

            return Mathf.Max(0f, highestHips - frame.HipsAt(body, settings).y);
        }

        private ClimbHold AimLimb(
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            int index,
            float side,
            float height,
            float phaseShift,
            Vector3 joint
        )
        {
            ClimbHold aim = AimLimbOnCycle(body, settings, frame, index, side, height, phaseShift, joint);
            int limb = index - LEFT_HAND;

            if (_regrabSecondsLeft[limb] <= 0f)
                return aim;

            float regrab = FULL_WEIGHT - _regrabSecondsLeft[limb] / REGRAB_SECONDS;
            ClimbHold released = new ClimbHold(_regrabStarts[limb], aim.ToSurface);

            return ClimbHold.Between(released, aim, Mathf.SmoothStep(0f, 1f, regrab));
        }

        private ClimbHold AimLimbOnCycle(
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            int index,
            float side,
            float height,
            float phaseShift,
            Vector3 joint
        )
        {
            int limb = index - LEFT_HAND;
            float stride = settings.Stride * body.Scale;
            float cycleOffset = ClimbLimbCycle.HeightOffset(_pathMeters, phaseShift, stride, settings.PlantShare);
            float stanceSide = StanceSide(side * body.Scale, stride * settings.PlantShare, frame);
            Vector3 start = frame.Root + Vector3.up * height + frame.Right * stanceSide + _motion * cycleOffset;
            bool hasNewHold = TryFindHold(body, settings, frame, index, start, joint, out ClimbHold newHold);
            ClimbHold aim = hasNewHold ? newHold : WithoutHold(frame, index);

            bool isHoldLost = _hasHolds[limb] && Vector3.Distance(_holds[limb].Point, start) > FORGET_HOLD_DISTANCE;

            if (isHoldLost)
                _hasHolds[limb] = false;

            if (ClimbLimbCycle.IsPlanted(_pathMeters, phaseShift, stride, settings.PlantShare))
            {
                if (_hasHolds[limb] == false && hasNewHold)
                {
                    _holds[limb] = newHold;
                    _hasHolds[limb] = true;
                }

                _hasSwingStarts[limb] = false;

                return _hasHolds[limb] ? _holds[limb] : aim;
            }

            if (_hasHolds[limb])
            {
                _swingStarts[limb] = _holds[limb];
                _hasSwingStarts[limb] = true;
                _hasHolds[limb] = false;
            }

            if (_hasSwingStarts[limb] == false)
                return aim;

            float swing = ClimbLimbCycle.SwingShare(_pathMeters, phaseShift, stride, settings.PlantShare);

            return ClimbHold.Between(_swingStarts[limb], aim, Mathf.SmoothStep(0f, 1f, swing));
        }

        private float StanceSide(float side, float plantedTravel, WallFrame frame)
        {
            float sideways = Mathf.Abs(Vector3.Dot(_motion, frame.Right));
            float apart = Mathf.Max(Mathf.Abs(side), plantedTravel * 0.5f + NO_CROSS_GAP) * Mathf.Sign(side);

            return Mathf.Lerp(side, apart, sideways);
        }

        private bool TryFindHold(
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            int index,
            Vector3 start,
            Vector3 joint,
            out ClimbHold hold
        )
        {
            float offWall = settings.OffWall * body.Scale;

            if (frame.World == null)
            {
                hold = new ClimbHold(start + frame.Facing * (frame.Radius - offWall), frame.Facing);

                return true;
            }

            Vector3 wallDirection = WallFinder.DirectionOf(_climb.Wall);
            Vector3 fromWallDirection = WallFinder.DirectionOf(_climb.FromWall);

            hold = default(ClimbHold);

            float sideSign = Mathf.Sign(Vector3.Dot(start - frame.Root, frame.Right));
            Vector3 aroundTheEdge = (frame.Facing - frame.Right * sideSign).normalized;

            return TryFindHoldAhead(body, settings, frame, index, start, joint, frame.Facing, out hold)
                || TryFindHoldAhead(body, settings, frame, index, start, joint, wallDirection, out hold)
                || TryFindHoldAhead(body, settings, frame, index, start, joint, fromWallDirection, out hold)
                || TryFindHoldAhead(body, settings, frame, index, start, joint, aroundTheEdge, out hold);
        }

        private bool TryFindHoldAhead(
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            int index,
            Vector3 start,
            Vector3 joint,
            Vector3 forward,
            out ClimbHold hold
        )
        {
            hold = default(ClimbHold);

            if (forward.sqrMagnitude <= 0f)
                return false;

            float offWall = settings.OffWall * body.Scale;
            Vector3 bodyCenter = frame.BodyCenterAt(start.y);
            bool isHand = index == LEFT_HAND || index == RIGHT_HAND;

            if (isHand)
            {
                Vector3 towardBody = frame.Root - start;
                towardBody.y = 0f;
                towardBody = towardBody.normalized;

                bool hasHandHold = ClimbHoldFinder.TryFindHandHold(
                    frame.World,
                    bodyCenter,
                    start,
                    forward,
                    towardBody,
                    frame.Radius + HAND_REACH_AHEAD,
                    offWall,
                    out hold
                );

                return hasHandHold && Vector3.Distance(hold.Point, joint) <= frame.HandReach;
            }

            bool hasFoothold = ClimbHoldFinder.TryFindFootHold(
                frame.World,
                bodyCenter,
                start,
                forward,
                frame.Radius + FOOT_REACH_AHEAD,
                offWall,
                out hold
            );

            return hasFoothold && Vector3.Distance(hold.Point, joint) <= body.LegReach * FOOT_REACH_SHARE;
        }

        private ClimbHold WithoutHold(WallFrame frame, int index)
        {
            return new ClimbHold(_worldPositions[index], frame.Facing);
        }

        private static void KeepApart(ref ClimbHold left, ref ClimbHold right, float minGap, WallFrame frame)
        {
            Vector3 between = right.Point - left.Point;
            float distance = between.magnitude;

            if (distance >= minGap)
                return;

            Vector3 apart = distance > MIN_MOTION_STEP ? between / distance : frame.Right;
            float push = (minGap - distance) * 0.5f;

            left = new ClimbHold(left.Point - AlongSurface(apart, left.ToSurface, frame) * push, left.ToSurface);
            right = new ClimbHold(right.Point + AlongSurface(apart, right.ToSurface, frame) * push, right.ToSurface);
        }

        private static Vector3 AlongSurface(Vector3 direction, Vector3 toSurface, WallFrame frame)
        {
            Vector3 along = Vector3.ProjectOnPlane(direction, toSurface);

            return along.sqrMagnitude > MIN_MOTION_STEP ? along.normalized : Vector3.ProjectOnPlane(frame.Right, toSurface).normalized;
        }

        /// <remarks>Направление ведётся отдельно от длины пути, в мире: при смене стены у угла оно поворачивается плавно.</remarks>
        private void FollowMotion(Vector3 step, Vector3 facing, float deltaTime)
        {
            Vector3 stepOnWall = step - facing * Vector3.Dot(step, facing);

            if (stepOnWall.magnitude < MIN_MOTION_STEP)
                return;

            float follow = 1f - Mathf.Exp(-math.max(deltaTime, 0f) / MOTION_TURN_SECONDS);
            Vector3 blended = Vector3.Lerp(_motion, stepOnWall.normalized, follow);

            if (blended.sqrMagnitude > 0f)
                _motion = blended.normalized;
        }

        private void ForgetHolds()
        {
            for (int limb = 0; limb < LIMB_COUNT; limb++)
            {
                _hasHolds[limb] = false;
                _hasSwingStarts[limb] = false;
                _regrabSecondsLeft[limb] = 0f;
            }
        }

        private static Vector3 FlatForwardOf(Quaternion rotation, Vector3 fallback)
        {
            Vector3 forward = rotation * Vector3.forward;
            forward.y = 0f;

            return forward.sqrMagnitude > 0f ? forward.normalized : fallback;
        }

        private void ApplyMantle(CreatureRigView rig, in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame)
        {
            Vector3 from = _climb.TransitionFrom;
            Vector3 to = _climb.TransitionTo;
            float rise = Mathf.InverseLerp(from.y, to.y, frame.Root.y);
            Vector2 flatFrom = new Vector2(from.x, from.z);
            Vector2 flatTo = new Vector2(to.x, to.z);
            Vector2 flatRoot = new Vector2(frame.Root.x, frame.Root.z);
            float forward = Mathf.InverseLerp(0f, Vector2.Distance(flatFrom, flatTo), Vector2.Distance(flatFrom, flatRoot));
            float lean = Mathf.Lerp(-settings.LeanBackDegrees, settings.MantleLeanDegrees, Mathf.SmoothStep(0f, 1f, rise));

            PlaceTorso(rig, body, settings, frame, lean, Vector3.zero);
            TiltHead(rig, frame, settings.HeadUpDegrees * (1f - rise));

            Vector3 wallFaceAtStart = from + frame.Facing * frame.Radius;
            Vector3 edge = new Vector3(wallFaceAtStart.x, to.y, wallFaceAtStart.z);
            Vector3 handsOnEdge = edge + frame.Facing * (settings.MantleHandOverEdge * body.Scale);
            Vector3 leftHand = handsOnEdge + frame.Right * (LEFT * settings.MantleHandSide * body.Scale);
            Vector3 rightHand = handsOnEdge + frame.Right * (RIGHT * settings.MantleHandSide * body.Scale);

            PlaceHand(rig, body, LEFT_HAND, CreatureBone.LeftUpperArm, new ClimbHold(leftHand, frame.Facing), frame);
            PlaceHand(rig, body, RIGHT_HAND, CreatureBone.RightUpperArm, new ClimbHold(rightHand, frame.Facing), frame);

            float feetHeightOnWall = frame.Root.y - from.y + settings.FootRaise * body.Scale;
            Vector3 feetOnWall = wallFaceAtStart - frame.Facing * (settings.OffWall * body.Scale) + Vector3.up * feetHeightOnWall;
            Vector3 feetOnLedge = edge + frame.Facing * (settings.MantleFootOverEdge * body.Scale) + Vector3.up * body.AnkleHeight;
            float leadFoot = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LEAD_FOOT_START_RISE_SHARE, 1f, rise));
            float trailFoot = Mathf.SmoothStep(0f, 1f, forward);

            PlaceMantleFoot(rig, body, settings, frame, LEFT_FOOT, LEFT, feetOnWall, feetOnLedge, leadFoot);
            PlaceMantleFoot(rig, body, settings, frame, RIGHT_FOOT, RIGHT, feetOnWall, feetOnLedge, trailFoot);
        }

        private float LeanBackOnWall(CharacterClimbPoseSettings settings)
        {
            switch (_climb.Mode)
            {
                case ClimbMode.PassingOverhang:
                    float hang = Mathf.Sin(Mathf.PI * _shownProgress);

                    return Mathf.Lerp(settings.LeanBackDegrees, settings.OverhangLeanBackDegrees, hang);

                case ClimbMode.Slipping:
                    float slip = Mathf.SmoothStep(0f, 1f, _shownProgress);

                    return Mathf.Lerp(settings.LeanBackDegrees, settings.SlipLeanBackDegrees, slip);

                default:
                    return settings.LeanBackDegrees;
            }
        }

        /// <remarks>Руки коротки: сильно отогнутое тело держалось бы за воздух.</remarks>
        private void PlaceTorsoKeepingHands(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            float leanBack,
            Vector3 surge,
            ClimbHold leftHand,
            ClimbHold rightHand
        )
        {
            PlaceTorso(rig, body, settings, frame, -leanBack, surge);

            if (AreHandsWithinReach(rig, frame, leftHand, rightHand))
                return;

            float reachable = settings.LeanBackDegrees;
            float unreachable = leanBack;

            for (int step = 0; step < LEAN_SEARCH_STEPS; step++)
            {
                float middle = (reachable + unreachable) * 0.5f;
                PlaceTorso(rig, body, settings, frame, -middle, surge);

                if (AreHandsWithinReach(rig, frame, leftHand, rightHand))
                    reachable = middle;
                else
                    unreachable = middle;
            }

            PlaceTorso(rig, body, settings, frame, -reachable, surge);
        }

        private static bool AreHandsWithinReach(CreatureRigView rig, WallFrame frame, ClimbHold leftHand, ClimbHold rightHand)
        {
            return IsWithinReach(rig.BoneOf(CreatureBone.LeftUpperArm), leftHand, frame.HandReach)
                && IsWithinReach(rig.BoneOf(CreatureBone.RightUpperArm), rightHand, frame.HandReach);
        }

        private float LipHoldWeight()
        {
            if (_climb.Mode != ClimbMode.PassingOverhang)
                return NO_WEIGHT;

            bool isGoingUp = _climb.TransitionTo.y >= _climb.TransitionFrom.y;
            float pastShare = isGoingUp ? _shownProgress : FULL_WEIGHT - _shownProgress;

            return Mathf.SmoothStep(0f, 1f, pastShare / LIP_REACH_SHARE);
        }

        private static bool IsWithinReach(Transform joint, ClimbHold hold, float reach)
        {
            return joint == null || Vector3.Distance(joint.position, hold.Point) <= reach + REACH_TOLERANCE;
        }

        /// <summary>Насколько тело на перелезании через карниз вышло из-под него: 0 — у стены, 1 — перед его гранью.</summary>
        private float LipOutShare(Vector3 root)
        {
            if (_climb.Mode != ClimbMode.PassingOverhang)
                return NO_WEIGHT;

            LipEnds(out Vector3 underLip, out Vector3 onLipFace);
            float across = HorizontalDistance(underLip, onLipFace);

            return across > 0f ? Mathf.Clamp01(HorizontalDistance(underLip, root) / across) : FULL_WEIGHT;
        }

        /// <remarks>
        /// Руки коротки: выйдя из-под карниза, тело ещё ниже его кромки, и кисти висели бы под ней в воздухе.
        /// Рывок подбрасывает тело к кромке раньше коробки симуляции — ровно настолько, чтобы кисти достали,
        /// и не выше передней грани карниза, куда тело и так придёт.
        /// </remarks>
        private float LiftToReach(
            CreatureRigView rig,
            in CharacterProportions body,
            WallFrame frame,
            ClimbHold leftHand,
            ClimbHold rightHand,
            float lipOutShare
        )
        {
            LipEnds(out _, out Vector3 onLipFace);
            float outOfTheLip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LIFT_START_OUT_SHARE, FULL_WEIGHT, lipOutShare));
            float remainingRise = Mathf.Max(0f, onLipFace.y - frame.Root.y) * outOfTheLip;
            float leftLift = LiftForReach(rig.BoneOf(CreatureBone.LeftUpperArm), leftHand, frame.HandReach);
            float rightLift = LiftForReach(rig.BoneOf(CreatureBone.RightUpperArm), rightHand, frame.HandReach);

            return Mathf.Min(Mathf.Max(leftLift, rightLift), remainingRise);
        }

        /// <summary>Насколько поднять сустав, чтобы конечность достала опору; сбоку недостающее подъёмом не добрать.</summary>
        private static float LiftForReach(Transform joint, ClimbHold hold, float reach)
        {
            if (joint == null)
                return 0f;

            Vector3 offset = hold.Point - joint.position;
            float horizontal = new Vector2(offset.x, offset.z).magnitude;

            if (horizontal >= reach)
                return 0f;

            float allowedHeight = Mathf.Sqrt(reach * reach - horizontal * horizontal);

            return Mathf.Max(0f, offset.y - allowedHeight);
        }

        /// <summary>Концы перелезания в какую бы сторону оно ни шло: под карнизом у стены и на его передней грани.</summary>
        private void LipEnds(out Vector3 underLip, out Vector3 onLipFace)
        {
            bool isGoingUp = _climb.TransitionTo.y >= _climb.TransitionFrom.y;
            underLip = isGoingUp ? _climb.TransitionFrom : _climb.TransitionTo;
            onLipFace = isGoingUp ? _climb.TransitionTo : _climb.TransitionFrom;
        }

        /// <remarks>Где кромка, знает сам переход: на передней грани карниза стоит его верхний конец, а нижний упирается макушкой в нижнюю грань.</remarks>
        private ClimbHold OnLipEdge(in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame, float side)
        {
            LipEnds(out Vector3 underLip, out Vector3 onLipFace);
            float lipFace = Vector3.Dot(onLipFace - frame.Root, frame.Facing) + frame.Radius - settings.OffWall * body.Scale;
            float lipBottom = underLip.y + frame.Height;
            Vector3 point = frame.Root + frame.Facing * lipFace + frame.Right * (side * settings.HandSide * body.Scale);
            point.y = lipBottom + GRIP_ABOVE_LIP_BOTTOM;

            return new ClimbHold(point, frame.Facing);
        }

        private static float HorizontalDistance(Vector3 from, Vector3 to)
        {
            return Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
        }

        private void PlaceMantleFoot(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            int index,
            float side,
            Vector3 onWall,
            Vector3 onLedge,
            float share
        )
        {
            Vector3 sideways = frame.Right * (side * settings.FootSide * body.Scale);
            Vector3 wallFoot = FootholdOrAir(frame, index, onWall + sideways);
            Vector3 target = Vector3.Lerp(wallFoot, onLedge + sideways, share);

            PlaceFoot(rig, body, index, new ClimbHold(target, frame.Facing), frame);
        }

        private Vector3 FootholdOrAir(WallFrame frame, int index, Vector3 target)
        {
            bool hasFoothold = frame.World == null || WallGrip.HasWallBehind(frame.World, target, frame.Facing);

            return hasFoothold ? target : _worldPositions[index];
        }

        private void TiltHead(CreatureRigView rig, WallFrame frame, float upDegrees)
        {
            Quaternion lookingUp = frame.Rotation * Quaternion.AngleAxis(-upDegrees, Vector3.right);

            Turn(rig, HEAD, lookingUp * rig.RestRotationOf(CreatureBone.Head));
        }

        /// <param name="leanDegrees">Плюс — к стене, минус — от неё.</param>
        /// <param name="surge">Отставание или рывок тела относительно ровного хода по стене, в метрах.</param>
        private void PlaceTorso(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            float leanDegrees,
            Vector3 surge
        )
        {
            Quaternion leaning = frame.Rotation * Quaternion.AngleAxis(leanDegrees, Vector3.right);
            Vector3 hips = frame.HipsAt(body, settings) + surge;

            Place(rig, HIPS, hips, leaning * rig.RestRotationOf(CreatureBone.Hips));
            Turn(rig, SPINE, leaning * rig.RestRotationOf(CreatureBone.Spine));
            Turn(rig, CHEST, leaning * rig.RestRotationOf(CreatureBone.Chest));
        }

        /// <remarks>Не достающая до опоры кисть укорачивает ход вдоль грани, а не отлипает от неё (<see cref="WallLimbReach"/>).</remarks>
        private void PlaceHand(CreatureRigView rig, in CharacterProportions body, int index, CreatureBone shoulderBone, ClimbHold hold, WallFrame frame)
        {
            Transform shoulder = rig.BoneOf(shoulderBone);

            if (shoulder == null)
                return;

            Vector3 limited = WallLimbReach.OnWallWithinReach(hold.Point, shoulder.position, frame.HandReach, hold.ToSurface);
            ReleaseIfOutOfReach(index, hold.Point, shoulder.position, frame.HandReach, limited);
            Place(rig, index, limited, frame.Rotation * rig.RestRotationOf(_bones[index]));
        }

        private void PlaceFoot(CreatureRigView rig, in CharacterProportions body, int index, ClimbHold hold, WallFrame frame)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            Vector3 limited = WallLimbReach.OnWallWithinReach(hold.Point, hips.position, body.LegReach, hold.ToSurface);
            ReleaseIfOutOfReach(index, hold.Point, hips.position, body.LegReach, limited);
            Place(rig, index, limited, frame.Rotation * rig.RestRotationOf(_bones[index]));
        }

        /// <remarks>Тело ушло от опоры, например за ребро угла: не дотягиваясь, конечность скользила бы по продолжению грани в пустоту.</remarks>
        private void ReleaseIfOutOfReach(int index, Vector3 hold, Vector3 joint, float reach, Vector3 placed)
        {
            int limb = index - LEFT_HAND;
            bool isOutOfReach = Vector3.Distance(hold, joint) > reach * RELEASE_REACH_SHARE;

            if (isOutOfReach == false || _hasHolds[limb] == false)
                return;

            _hasHolds[limb] = false;
            _regrabStarts[limb] = placed;
            _regrabSecondsLeft[limb] = REGRAB_SECONDS;
        }

        private void CapturePose(CreatureRigView rig)
        {
            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);

                if (bone == null)
                    continue;

                _localPositions[index] = bone.localPosition;
                _localRotations[index] = bone.localRotation;
                _worldPositions[index] = bone.position;
                _worldRotations[index] = bone.rotation;
            }
        }

        private void Place(CreatureRigView rig, int index, Vector3 position, Quaternion rotation)
        {
            Transform bone = rig.BoneOf(_bones[index]);

            if (bone == null)
                return;

            bone.SetPositionAndRotation(
                Vector3.Lerp(_worldPositions[index], position, Weight),
                Quaternion.Slerp(_worldRotations[index], rotation, Weight)
            );
        }

        private void Turn(CreatureRigView rig, int index, Quaternion rotation)
        {
            Transform bone = rig.BoneOf(_bones[index]);

            if (bone != null)
                bone.rotation = Quaternion.Slerp(_worldRotations[index], rotation, Weight);
        }

        private readonly struct WallFrame
        {
            public readonly Vector3 Root;

            /// <summary>Курс тела по горизонтали, единичный вектор: лицом к стене, у угла — в угол.</summary>
            public readonly Vector3 Facing;

            public readonly Vector3 Right;
            public readonly Quaternion Rotation;
            public readonly float Radius;
            public readonly float Height;

            /// <summary>Как далеко кисть может быть от плеча: дальше кости.</summary>
            public readonly float HandReach;

            public readonly IWorld World;

            public WallFrame(Vector3 root, Vector3 facing, MovementBody shape, float handReach, IWorld world)
            {
                Root = root;
                Facing = facing;
                Right = Vector3.Cross(Vector3.up, facing);
                Rotation = Quaternion.LookRotation(facing, Vector3.up);
                Radius = shape.Radius;
                Height = shape.Height;
                HandReach = handReach;
                World = world;
            }

            /// <summary>Таз без рывка: над ступнями, сдвинут к стене.</summary>
            public Vector3 HipsAt(in CharacterProportions body, CharacterClimbPoseSettings settings)
            {
                return Root + Vector3.up * body.HipHeight + Facing * (settings.HipsToWall * body.Scale);
            }

            public Vector3 BodyCenterAt(float height)
            {
                float inside = Mathf.Clamp(height, Root.y + BODY_INSIDE_MARGIN, Root.y + Height - BODY_INSIDE_MARGIN);

                return new Vector3(Root.x, inside, Root.z);
            }
        }
    }
}
