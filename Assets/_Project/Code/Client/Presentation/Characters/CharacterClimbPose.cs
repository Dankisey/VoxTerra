using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Поза на стене: ведёт фазу перехода, путь и направление по стене и порядок постановки частей.</summary>
    /// <remarks>
    /// Ставит позу поверх того, что уже стоит на костях, с весом лазания. Игроку кадр собирает сборщик от покоя;
    /// гоблин пока снимает позу перед кадром сам (<see cref="RestorePose"/>), чтобы добавка не копилась.
    /// </remarks>
    public sealed class CharacterClimbPose : IOverlayPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float HOLD_WEIGHT = 0.05f;
        private const float OPPOSITE_PHASE = 0.5f;
        private const float SAME_PHASE = 0f;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        /// <summary>Шаг тела короче этого за кадр не меняет направление перехвата: висящий не поворачивает цикл.</summary>
        private const float MIN_MOTION_STEP = 0.0005f;

        private const float MOTION_TURN_SECONDS = 0.08f;
        private const float MIN_FEET_GAP = 0.3f;
        private const float MIN_HANDS_GAP = 0.35f;

        /// <summary>За сколько секунд показанная доля перехода догоняет симуляцию: она меняется раз в тик.</summary>
        private const float PROGRESS_FOLLOW_SECONDS = 0.05f;

        private readonly ClimbPoseBones _bones = new ClimbPoseBones();
        private readonly ClimbHoldMemory _memory = new ClimbHoldMemory();
        private readonly ClimbLimbPlacement _limbs;
        private readonly MantlePosePlacer _mantle;
        private readonly OverhangPosePlacer _overhang;

        private ClimbState _climb;
        private float _shownProgress;
        private float _fadeShare;
        private float _pathMeters;

        /// <summary>Единичное направление движения тела по стене, в мире.</summary>
        private Vector3 _motion = Vector3.up;

        private Vector3 _lastRoot;
        private bool _hasLastRoot;
        private bool _hasAppliedPose;

        public CharacterClimbPose()
        {
            _limbs = new ClimbLimbPlacement(_bones, _memory);
            _mantle = new MantlePosePlacer(_bones, _limbs);
            _overhang = new OverhangPosePlacer(_bones);
        }

        public IReadOnlyList<CreatureBone> PlacedBones => ClimbPoseBones.All;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);

        /// <summary>Видна ли поза: есть вес и стена, у которой она стоит.</summary>
        public bool IsShown => Weight > NO_WEIGHT && _climb.Wall != ClimbWallSide.None;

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
                _memory.Forget();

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

            _memory.Tick(deltaTime);
        }

        public void RestorePose(CreatureRigView rig)
        {
            if (_hasAppliedPose == false)
                return;

            _bones.Restore(rig);
            _hasAppliedPose = false;
        }

        /// <summary>Снимает прошлую позу и ставит новую: для того, кто не собирает кадр заново.</summary>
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

            if (IsShown == false)
                return;

            PlaceOnWall(rig, body, shape, settings, world);
            _hasAppliedPose = true;
        }

        public void PlaceOver(in HumanoidPoseFrame frame)
        {
            PlaceOnWall(frame.Rig, frame.Body, frame.Input.Shape, frame.Settings.Body.ClimbPose, frame.World);
        }

        /// <summary>Ставит позу поверх того, что сейчас стоит на костях, без возврата в следующем кадре.</summary>
        /// <remarks>Звать, только пока поза видна (<see cref="IsShown"/>).</remarks>
        public void PlaceOnWall(
            CreatureRigView rig,
            in CharacterProportions body,
            MovementBody shape,
            CharacterClimbPoseSettings settings,
            IWorld world
        )
        {
            _bones.Capture(rig, Weight);

            Vector3 wallDirection = WallFinder.DirectionOf(_climb.Wall);
            bool isMantling = _climb.Mode == ClimbMode.Mantling;
            Vector3 facing = isMantling ? wallDirection : FlatForwardOf(rig.transform.rotation, wallDirection);
            ClimbPoseFrame frame = new ClimbPoseFrame(rig, body, settings, _climb, _shownProgress, facing, shape, world);

            if (isMantling)
                _mantle.Place(frame);
            else
                PlaceClimbing(frame);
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
            _memory.Forget();
        }

        private static Vector3 JointOf(CreatureRigView rig, CreatureBone bone, in ClimbPoseFrame frame)
        {
            Transform joint = rig.BoneOf(bone);

            return joint != null ? joint.position : frame.Root;
        }

        private static Vector3 FlatForwardOf(Quaternion rotation, Vector3 fallback)
        {
            Vector3 forward = rotation * Vector3.forward;
            forward.y = 0f;

            return forward.sqrMagnitude > 0f ? forward.normalized : fallback;
        }

        private void PlaceClimbing(in ClimbPoseFrame frame)
        {
            CreatureRigView rig = frame.Rig;
            CharacterProportions body = frame.Body;
            CharacterClimbPoseSettings settings = frame.Settings;
            float stride = settings.Stride * body.Scale;
            float surgeOffset = ClimbLimbCycle.SurgeOffset(_pathMeters, stride, settings.PlantShare, settings.SurgeHeight * body.Scale);
            Vector3 surge = _motion * surgeOffset;
            float leanBack = OverhangPosePlacer.LeanBackOf(frame);
            float slipLift = OverhangPosePlacer.SlipLiftOf(frame, leanBack);
            bool isPassingOverhang = _climb.Mode == ClimbMode.PassingOverhang;
            float firstLean = isPassingOverhang ? settings.LeanBackDegrees : leanBack;

            // Корпус ставится до поиска опор: досягаемость меряется от настоящих плеч и таза, иначе опора
            // бралась по прикидке и тут же отпускалась по суставу — конечность дёргалась.
            _bones.PlaceTorso(frame, -firstLean, surge + Vector3.up * slipLift);

            float handHeight = body.ShoulderHeight + settings.HandRaise * body.Scale + slipLift;
            float footHeight = settings.FootRaise * body.Scale + slipLift;
            Vector3 leftShoulder = JointOf(rig, CreatureBone.LeftUpperArm, frame);
            Vector3 rightShoulder = JointOf(rig, CreatureBone.RightUpperArm, frame);
            Vector3 hips = JointOf(rig, CreatureBone.Hips, frame);

            ClimbHold leftHand = AimLimb(frame, ClimbPoseBones.LEFT_HAND, LEFT * settings.HandSide, handHeight, SAME_PHASE, leftShoulder);
            ClimbHold rightHand = AimLimb(frame, ClimbPoseBones.RIGHT_HAND, RIGHT * settings.HandSide, handHeight, OPPOSITE_PHASE, rightShoulder);
            ClimbHold leftFoot = AimLimb(frame, ClimbPoseBones.LEFT_FOOT, LEFT * settings.FootSide, footHeight, OPPOSITE_PHASE, hips);
            ClimbHold rightFoot = AimLimb(frame, ClimbPoseBones.RIGHT_FOOT, RIGHT * settings.FootSide, footHeight, SAME_PHASE, hips);

            ClimbLimbPlacement.KeepApart(ref leftHand, ref rightHand, MIN_HANDS_GAP * body.Scale, frame);
            ClimbLimbPlacement.KeepApart(ref leftFoot, ref rightFoot, MIN_FEET_GAP * body.Scale, frame);

            if (isPassingOverhang)
            {
                float lipOutShare = OverhangPosePlacer.LipOutShareOf(frame);
                float lipHold = OverhangPosePlacer.LipHoldWeightOf(frame);
                leftHand = ClimbHold.Between(leftHand, OverhangPosePlacer.OnLipEdge(frame, LEFT), lipHold);
                rightHand = ClimbHold.Between(rightHand, OverhangPosePlacer.OnLipEdge(frame, RIGHT), lipHold);

                Vector3 lift = Vector3.up * OverhangPosePlacer.LiftToReach(frame, leftHand, rightHand, lipOutShare);
                _overhang.PlaceTorsoKeepingHands(frame, leanBack, surge + lift, leftHand, rightHand);
            }

            _bones.TiltHead(frame, settings.HeadUpDegrees);
            OverhangPosePlacer.KeepHeadUnderCeiling(frame);

            _limbs.PlaceHand(frame, ClimbPoseBones.LEFT_HAND, CreatureBone.LeftUpperArm, leftHand);
            _limbs.PlaceHand(frame, ClimbPoseBones.RIGHT_HAND, CreatureBone.RightUpperArm, rightHand);
            _limbs.PlaceFoot(frame, ClimbPoseBones.LEFT_FOOT, leftFoot);
            _limbs.PlaceFoot(frame, ClimbPoseBones.RIGHT_FOOT, rightFoot);
        }

        private ClimbHold AimLimb(in ClimbPoseFrame frame, int index, float side, float height, float phaseShift, Vector3 joint)
        {
            return _limbs.Aim(frame, index, side, height, phaseShift, joint, _pathMeters, _motion);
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
    }
}
