using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Прижимает лазающего игрока к стене и переставляет его кисти и стопы по пройденному пути.</summary>
    /// <remarks>
    /// Снимаемый слой поверх обычной позы, как посадка при прерывании: перед кадром кости возвращаются,
    /// поэтому добавка не копится. Корень, форма и игровое положение от позы не меняются — лазание
    /// целиком считает симуляция, слой лишь читает её состояние.
    /// </remarks>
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

        /// <summary>Шаг тела короче этого за кадр не меняет направление перехвата: висящий не поворачивает цикл.</summary>
        private const float MIN_MOTION_STEP = 0.0005f;

        /// <summary>За сколько секунд направление перехвата догоняет новое направление движения.</summary>
        private const float MOTION_TURN_SECONDS = 0.08f;

        /// <summary>Как далеко кисть без опоры может соскользнуть вниз к краю блока, в метрах.</summary>
        private const float HAND_MAX_DROP = 1f;

        /// <summary>Как далеко кисть без опоры может сдвинуться вдоль стены к телу, в метрах.</summary>
        private const float HAND_MAX_SLIDE = 0.5f;

        /// <summary>Как глубоко за плоскостью стены стопа ищет опору, в метрах: стена под карнизом в блок.</summary>
        private const float FOOT_MAX_DEPTH = 1f;

        /// <summary>С какой доли хвата за боковую стену конечность упирается уже в неё, а не в основную.</summary>
        private const float SIDE_WALL_SHARE = 0.5f;

        /// <summary>С какой доли подъёма при подтягивании передняя стопа уходит со стены на уступ.</summary>
        private const float LEAD_FOOT_START = 0.6f;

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

        private ClimbState _climb;
        private float _fadeShare;
        private float _pathMeters;

        /// <summary>Куда тело движется по стене: X — вдоль неё вправо, Y — вверх. Единичный вектор.</summary>
        private Vector2 _motionOnWall = Vector2.up;
        private Vector3 _lastRoot;
        private bool _hasLastRoot;
        private bool _hasAppliedPose;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);

        /// <summary>Держатся ли руки за стену: оружие на это время убирается.</summary>
        public bool IsHoldingWall => Weight > HOLD_WEIGHT;

        /// <remarks>Последнее состояние у стены запоминается: на отпускании поза гаснет у той же стены.</remarks>
        public void Advance(ClimbState climb, Vector3 rootPosition, float deltaTime, CharacterClimbPoseSettings settings)
        {
            bool isOnWall = climb.Mode != ClimbMode.None;

            if (isOnWall)
                _climb = climb;

            bool isClimbing = isOnWall && climb.Mode != ClimbMode.Mantling;

            if (isClimbing && _hasLastRoot)
            {
                Vector3 step = rootPosition - _lastRoot;
                _pathMeters += step.magnitude;
                FollowMotionOnWall(step, deltaTime);
            }

            if (isOnWall == false)
            {
                _pathMeters = 0f;
                _motionOnWall = Vector2.up;
            }

            _lastRoot = rootPosition;
            _hasLastRoot = true;

            float fadeSeconds = isOnWall ? settings.GrabSeconds : settings.ReleaseSeconds;
            float wantedShare = isOnWall ? FULL_WEIGHT : NO_WEIGHT;
            float fadeStep = math.max(deltaTime, 0f) / fadeSeconds;
            _fadeShare = Mathf.MoveTowards(_fadeShare, wantedShare, fadeStep);
        }

        /// <summary>Возвращает кости, которые слой изменил в прошлом кадре, перед обычной процедурной позой.</summary>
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

        /// <param name="shape">Форма тела: радиус — от ступней до грани стены, высота — для поиска боковой стены угла.</param>
        /// <param name="world">Воксели, по которым конечности ищут опору; <c>null</c> — ставить на плоскость стены без проверки.</param>
        /// <param name="cornerReach">
        /// С какого расстояния до боковой стены вогнутого угла за неё начинают браться, в метрах: то же число,
        /// с которого симуляция доворачивает корпус (<see cref="ClimbSettings.CornerReach"/>).
        /// </param>
        public void Apply(
            CreatureRigView rig,
            in CharacterProportions body,
            MovementBody shape,
            CharacterClimbPoseSettings settings,
            IWorld world,
            float cornerReach
        )
        {
            RestorePose(rig);

            bool hasWall = _climb.Wall != ClimbWallSide.None;

            if (Weight <= NO_WEIGHT || hasWall == false)
                return;

            CapturePose(rig);

            Vector3 root = rig.transform.position;
            Vector3 toWall = ToWallNow(rig.transform);
            Vector3 alongWall = Vector3.Cross(Vector3.up, toWall);
            Quaternion facing = Quaternion.LookRotation(FlatForwardOf(rig.transform, toWall), Vector3.up);
            Vector3 wallFace = root + toWall * shape.Radius;
            WallFrame frame = new WallFrame(root, toWall, alongWall, facing, wallFace, world);

            if (_climb.Mode == ClimbMode.Mantling)
            {
                ApplyMantle(rig, body, settings, frame);
            }
            else
            {
                SideWall leftWall = SideWallAt(frame, LEFT, shape, cornerReach);
                SideWall rightWall = SideWallAt(frame, RIGHT, shape, cornerReach);
                ApplyClimb(rig, body, settings, frame, leftWall, rightWall);
            }

            _hasAppliedPose = true;
        }

        public void Reset(CreatureRigView rig)
        {
            RestorePose(rig);
            _fadeShare = NO_WEIGHT;
            _pathMeters = 0f;
            _motionOnWall = Vector2.up;
            _hasLastRoot = false;
            _climb = default(ClimbState);
        }

        /// <remarks>
        /// Корпус отогнут от стены, голова смотрит вверх: прижатое лицо уходило в блоки. Тело идёт
        /// рывками за руками, кисти и стопы стоят на стене и редко, но резко перехватываются. Корпус
        /// смотрит туда же, куда симуляция повернула тело, — у вогнутого угла в его сторону.
        /// </remarks>
        private void ApplyClimb(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            SideWall leftWall,
            SideWall rightWall
        )
        {
            float stride = settings.Stride * body.Scale;
            Vector3 motion = MotionAcross(frame);
            float surge = ClimbLimbCycle.SurgeOffset(_pathMeters, stride, settings.PlantShare, settings.SurgeHeight * body.Scale);

            PlaceTorso(rig, body, settings, frame, -LeanBackOnWall(settings, frame), motion * surge);
            TiltHead(rig, frame, settings.HeadUpDegrees);

            float handHeight = body.ShoulderHeight + settings.HandRaise * body.Scale;
            float footHeight = settings.FootRaise * body.Scale;
            Vector3 leftHandCycle = motion * LimbOffset(stride, settings, SAME_PHASE);
            Vector3 rightHandCycle = motion * LimbOffset(stride, settings, OPPOSITE_PHASE);
            Vector3 leftFootCycle = motion * LimbOffset(stride, settings, OPPOSITE_PHASE);
            Vector3 rightFootCycle = motion * LimbOffset(stride, settings, SAME_PHASE);

            PlaceLimbOnWall(rig, body, settings, frame, LEFT_HAND, LEFT * settings.HandSide, handHeight, leftHandCycle, leftWall);
            PlaceLimbOnWall(rig, body, settings, frame, RIGHT_HAND, RIGHT * settings.HandSide, handHeight, rightHandCycle, rightWall);
            PlaceLimbOnWall(rig, body, settings, frame, LEFT_FOOT, LEFT * settings.FootSide, footHeight, leftFootCycle, leftWall);
            PlaceLimbOnWall(rig, body, settings, frame, RIGHT_FOOT, RIGHT * settings.FootSide, footHeight, rightFootCycle, rightWall);
        }

        /// <remarks>
        /// Перехват идёт туда, куда тело движется по стене: вверх, вбок или по диагонали. Цикл считает
        /// только длину пути, а направление — отдельно, поэтому при движении вбок конечности
        /// переставляются вбок, а не ходят вверх-вниз, пока тело скользит.
        /// </remarks>
        private void FollowMotionOnWall(Vector3 step, float deltaTime)
        {
            Vector3 toWall = (Vector3)WallFinder.DirectionOf(_climb.Wall);
            Vector3 alongWall = Vector3.Cross(Vector3.up, toWall);
            Vector2 stepOnWall = new Vector2(Vector3.Dot(step, alongWall), step.y);

            if (stepOnWall.magnitude < MIN_MOTION_STEP)
                return;

            float follow = 1f - Mathf.Exp(-math.max(deltaTime, 0f) / MOTION_TURN_SECONDS);
            Vector2 blended = Vector2.Lerp(_motionOnWall, stepOnWall.normalized, follow);

            if (blended.sqrMagnitude > 0f)
                _motionOnWall = blended.normalized;
        }

        /// <summary>Направление движения по стене в мире для этого кадра.</summary>
        private Vector3 MotionAcross(WallFrame frame)
        {
            return frame.AlongWall * _motionOnWall.x + Vector3.up * _motionOnWall.y;
        }

        /// <remarks>
        /// У выгнутого угла стена меняется не сразу, а вместе с поворотом корпуса: кисти ставятся перед
        /// тем, куда тело смотрит сейчас, и проходят диагональ. Иначе они в первый же тик прыгали на новую грань.
        /// </remarks>
        private Vector3 ToWallNow(Transform root)
        {
            Vector3 wallDirection = WallFinder.DirectionOf(_climb.Wall);

            return _climb.Mode == ClimbMode.Shifting ? FlatForwardOf(root, wallDirection) : wallDirection;
        }

        private static Vector3 FlatForwardOf(Transform root, Vector3 fallback)
        {
            Vector3 forward = root.forward;
            forward.y = 0f;

            return forward.sqrMagnitude > 0f ? forward.normalized : fallback;
        }

        /// <summary>Боковая стена вогнутого угла с этой стороны тела: где она и насколько за неё уже взялись.</summary>
        /// <remarks>Ищется только при лазании: на переходах тело и так меняет стену.</remarks>
        private SideWall SideWallAt(WallFrame frame, float side, MovementBody shape, float cornerReach)
        {
            bool canTakeSideWall = frame.World != null && _climb.Mode == ClimbMode.Climbing && cornerReach > 0f;

            if (canTakeSideWall == false)
                return default(SideWall);

            Vector3 toSide = frame.AlongWall * side;
            ClimbWallSide sideWall = WallFinder.SideOf(toSide);
            bool hasSideWall = ClimbCorners.TryMeasureSideWall(frame.World, frame.Root, sideWall, shape.Radius, shape.Height, cornerReach, out float gap);

            if (hasSideWall == false)
                return default(SideWall);

            float closeness = 1f - gap / cornerReach;
            Vector3 face = frame.Root + toSide * (shape.Radius + gap);

            return new SideWall(toSide, face, Mathf.SmoothStep(0f, 1f, closeness));
        }

        /// <remarks>
        /// Кисти лежат на верху уступа у края всё подтягивание. Сначала тело висит на руках, отогнувшись
        /// и глядя вверх, стопы упираются в стену; по мере подъёма корпус переваливается через край,
        /// передняя стопа закидывается на уступ, а с шагом вперёд за ней встаёт вторая.
        /// </remarks>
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

            float wallDistance = Vector3.Distance(frame.WallFace, frame.Root);
            Vector3 wallFaceAtStart = from + frame.ToWall * wallDistance;
            Vector3 edge = new Vector3(wallFaceAtStart.x, to.y, wallFaceAtStart.z);
            Vector3 handsOnEdge = edge + frame.ToWall * (settings.MantleHandOverEdge * body.Scale);
            Vector3 leftHand = handsOnEdge + frame.AlongWall * (LEFT * settings.MantleHandSide * body.Scale);
            Vector3 rightHand = handsOnEdge + frame.AlongWall * (RIGHT * settings.MantleHandSide * body.Scale);

            PlaceHand(rig, body, LEFT_HAND, CreatureBone.LeftUpperArm, leftHand, frame.ToWall, frame);
            PlaceHand(rig, body, RIGHT_HAND, CreatureBone.RightUpperArm, rightHand, frame.ToWall, frame);

            float feetHeightOnWall = frame.Root.y - from.y + settings.FootRaise * body.Scale;
            Vector3 feetOnWall = wallFaceAtStart - frame.ToWall * (settings.OffWall * body.Scale) + Vector3.up * feetHeightOnWall;
            Vector3 feetOnLedge = edge + frame.ToWall * (settings.MantleFootOverEdge * body.Scale) + Vector3.up * body.AnkleHeight;
            float leadFoot = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LEAD_FOOT_START, 1f, rise));
            float trailFoot = Mathf.SmoothStep(0f, 1f, forward);

            PlaceMantleFoot(rig, body, settings, frame, LEFT_FOOT, LEFT, feetOnWall, feetOnLedge, leadFoot);
            PlaceMantleFoot(rig, body, settings, frame, RIGHT_FOOT, RIGHT, feetOnWall, feetOnLedge, trailFoot);
        }

        /// <remarks>
        /// Под карнизом в блок тело к середине перелезания висит отогнувшись назад и выпрямляется,
        /// подтянувшись на его грань. Под глубоким карнизом оно всё сильнее уходит в горизонталь, пока
        /// не сорвётся. Доля перехода берётся по пройденному телом пути: точный тик знает симуляция.
        /// </remarks>
        private float LeanBackOnWall(CharacterClimbPoseSettings settings, WallFrame frame)
        {
            switch (_climb.Mode)
            {
                case ClimbMode.PassingOverhang:
                    float hang = Mathf.Sin(Mathf.PI * TransitionShare(frame.Root));

                    return Mathf.Lerp(settings.LeanBackDegrees, settings.OverhangLeanBackDegrees, hang);

                case ClimbMode.Slipping:
                    float slip = Mathf.SmoothStep(0f, 1f, TransitionShare(frame.Root));

                    return Mathf.Lerp(settings.LeanBackDegrees, settings.SlipLeanBackDegrees, slip);

                default:
                    return settings.LeanBackDegrees;
            }
        }

        /// <summary>Какую долю пути перехода тело уже прошло: по горизонтали и вертикали вместе.</summary>
        private float TransitionShare(Vector3 root)
        {
            Vector3 from = _climb.TransitionFrom;
            Vector3 to = _climb.TransitionTo;
            float total = HorizontalDistance(from, to) + Mathf.Abs(to.y - from.y);

            if (total <= 0f)
                return 1f;

            float passed = HorizontalDistance(from, root) + Mathf.Abs(root.y - from.y);

            return Mathf.Clamp01(passed / total);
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
            Vector3 sideways = frame.AlongWall * (side * settings.FootSide * body.Scale);
            Vector3 wallFoot = FootholdOrAir(frame, index, onWall + sideways);
            Vector3 target = Vector3.Lerp(wallFoot, onLedge + sideways, share);

            PlaceFoot(rig, body, index, target, frame.ToWall, frame);
        }

        /// <summary>Стопа на стене, если за ней блок, иначе там, где её держит обычная поза в воздухе.</summary>
        private Vector3 FootholdOrAir(WallFrame frame, int index, Vector3 target)
        {
            bool hasFoothold = frame.World == null || WallGrip.HasWallBehind(frame.World, target, frame.ToWall);

            return hasFoothold ? target : _worldPositions[index];
        }

        private void TiltHead(CreatureRigView rig, WallFrame frame, float upDegrees)
        {
            Quaternion lookingUp = frame.Facing * Quaternion.AngleAxis(-upDegrees, Vector3.right);

            Turn(rig, HEAD, lookingUp * rig.RestRotationOf(CreatureBone.Head));
        }

        private float LimbOffset(float stride, CharacterClimbPoseSettings settings, float phaseShift)
        {
            return ClimbLimbCycle.HeightOffset(_pathMeters, phaseShift, stride, settings.PlantShare);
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
            Quaternion leaning = frame.Facing * Quaternion.AngleAxis(leanDegrees, Vector3.right);
            Vector3 hips = frame.Root + Vector3.up * body.HipHeight + surge + frame.ToWall * (settings.HipsToWall * body.Scale);

            Place(rig, HIPS, hips, leaning * rig.RestRotationOf(CreatureBone.Hips));
            Turn(rig, SPINE, leaning * rig.RestRotationOf(CreatureBone.Spine));
            Turn(rig, CHEST, leaning * rig.RestRotationOf(CreatureBone.Chest));
        }

        /// <remarks>
        /// Конечность со стороны вогнутого угла по мере приближения к нему переходит на боковую стену.
        /// Стопа без опоры не трогается: остаётся в позе прыжка, а не упирается в воздух.
        /// </remarks>
        private void PlaceLimbOnWall(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            int index,
            float side,
            float height,
            Vector3 cycleOffset,
            SideWall sideWall
        )
        {
            Vector3 onMainWall = frame.WallFace
                - frame.ToWall * (settings.OffWall * body.Scale)
                + frame.AlongWall * (side * body.Scale)
                + Vector3.up * height
                + cycleOffset;

            bool isOnSideWall = sideWall.Weight >= SIDE_WALL_SHARE;
            Vector3 onSideWall = OnSideWall(onMainWall, sideWall, settings, body, frame);
            Vector3 target = Vector3.Lerp(onMainWall, onSideWall, sideWall.Weight);
            Vector3 toSurface = isOnSideWall ? sideWall.ToSide : frame.ToWall;
            bool isHand = index == LEFT_HAND || index == RIGHT_HAND;

            if (isHand)
            {
                CreatureBone shoulder = index == LEFT_HAND ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;
                Vector3 towardBody = isOnSideWall ? -frame.ToWall : -frame.AlongWall * Mathf.Sign(side);
                Vector3 hold = target;
                bool hasWorld = frame.World != null;

                if (hasWorld)
                    WallGrip.TryFindHandHold(frame.World, target, toSurface, towardBody, HAND_MAX_DROP, HAND_MAX_SLIDE, out hold);

                PlaceHand(rig, body, index, shoulder, hold, toSurface, frame);

                return;
            }

            if (TryFindFoothold(rig, body, frame, target, toSurface, out Vector3 foothold))
                PlaceFoot(rig, body, index, foothold, toSurface, frame);
        }

        /// <summary>Та же точка, перенесённая на боковую стену: у самого угла, чуть отступив от основной стены.</summary>
        /// <remarks>Высота и перехват по высоте сохраняются; вдоль основной стены точка встаёт на грань боковой.</remarks>
        private static Vector3 OnSideWall(
            Vector3 onMainWall,
            SideWall sideWall,
            CharacterClimbPoseSettings settings,
            in CharacterProportions body,
            WallFrame frame
        )
        {
            float pastSideFace = Vector3.Dot(onMainWall - sideWall.Face, sideWall.ToSide) + settings.OffWall * body.Scale;
            Vector3 backFromMainWall = frame.ToWall * (settings.CornerLimbBack * body.Scale);

            return onMainWall - sideWall.ToSide * pastSideFace - backFromMainWall;
        }

        /// <remarks>Нет стены за стопой — она ищет её глубже, в пределах ноги: под карнизом стена отступает на блок.</remarks>
        private static bool TryFindFoothold(
            CreatureRigView rig,
            in CharacterProportions body,
            WallFrame frame,
            Vector3 target,
            Vector3 toSurface,
            out Vector3 foothold
        )
        {
            foothold = target;

            if (frame.World == null || WallGrip.HasWallBehind(frame.World, target, toSurface))
                return true;

            Transform hips = rig.BoneOf(CreatureBone.Hips);
            bool hasDeeperWall = WallGrip.TryFindWallAhead(frame.World, target, toSurface, FOOT_MAX_DEPTH, out foothold);

            return hasDeeperWall && hips != null && Vector3.Distance(foothold, hips.position) <= body.LegReach;
        }

        /// <remarks>Не достающая до цели кисть укорачивает ход вдоль стены, а не отлипает от неё (<see cref="WallLimbReach"/>).</remarks>
        private void PlaceHand(
            CreatureRigView rig,
            in CharacterProportions body,
            int index,
            CreatureBone shoulderBone,
            Vector3 target,
            Vector3 toSurface,
            WallFrame frame
        )
        {
            Transform shoulder = rig.BoneOf(shoulderBone);

            if (shoulder == null)
                return;

            Vector3 limited = WallLimbReach.OnWallWithinReach(target, shoulder.position, body.ArmReach, toSurface);
            Place(rig, index, limited, frame.Facing * rig.RestRotationOf(_bones[index]));
        }

        private void PlaceFoot(CreatureRigView rig, in CharacterProportions body, int index, Vector3 target, Vector3 toSurface, WallFrame frame)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            Vector3 limited = WallLimbReach.OnWallWithinReach(target, hips.position, body.LegReach, toSurface);
            Place(rig, index, limited, frame.Facing * rig.RestRotationOf(_bones[index]));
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

        /// <summary>Стена в мировых осях на этот кадр: откуда считать кисти и стопы.</summary>
        private readonly struct WallFrame
        {
            public readonly Vector3 Root;
            public readonly Vector3 ToWall;
            public readonly Vector3 AlongWall;
            public readonly Quaternion Facing;
            public readonly Vector3 WallFace;
            public readonly IWorld World;

            public WallFrame(Vector3 root, Vector3 toWall, Vector3 alongWall, Quaternion facing, Vector3 wallFace, IWorld world)
            {
                Root = root;
                ToWall = toWall;
                AlongWall = alongWall;
                Facing = facing;
                WallFace = wallFace;
                World = world;
            }
        }

        /// <summary>Боковая стена вогнутого угла с одной стороны тела. Пустая — стены нет или она дальше досягаемости.</summary>
        private readonly struct SideWall
        {
            /// <summary>Единичный вектор от тела к боковой стене.</summary>
            public readonly Vector3 ToSide;

            /// <summary>Точка на плоскости боковой стены.</summary>
            public readonly Vector3 Face;

            /// <summary>Насколько конечность с этой стороны уже перешла на боковую стену, от 0 до 1.</summary>
            public readonly float Weight;

            public SideWall(Vector3 toSide, Vector3 face, float weight)
            {
                ToSide = toSide;
                Face = face;
                Weight = weight;
            }
        }
    }
}
