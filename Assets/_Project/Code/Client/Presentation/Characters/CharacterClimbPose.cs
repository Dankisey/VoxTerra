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

        /// <summary>Какую долю длины ноги свисающая стопа опускается под таз.</summary>
        private const float HANGING_LEG_SHARE = 0.9f;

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

        /// <param name="wallDistance">От ступней до грани стены, в метрах: радиус формы, к которой симуляция прижимает тело.</param>
        /// <param name="world">Воксели, по которым конечности ищут опору; <c>null</c> — ставить на плоскость стены без проверки.</param>
        public void Apply(
            CreatureRigView rig,
            in CharacterProportions body,
            float wallDistance,
            CharacterClimbPoseSettings settings,
            IWorld world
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
            Quaternion facing = Quaternion.LookRotation(toWall, Vector3.up);
            Vector3 wallFace = root + toWall * wallDistance;
            WallFrame frame = new WallFrame(root, toWall, alongWall, facing, wallFace, world);

            if (_climb.Mode == ClimbMode.Mantling)
                ApplyMantle(rig, body, settings, frame);
            else
                ApplyClimb(rig, body, settings, frame);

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
        /// рывками за руками, кисти и стопы стоят на стене и редко, но резко перехватываются.
        /// </remarks>
        private void ApplyClimb(CreatureRigView rig, in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame)
        {
            float stride = settings.Stride * body.Scale;
            Vector3 motion = MotionAcross(frame);
            float surge = ClimbLimbCycle.SurgeOffset(_pathMeters, stride, settings.PlantShare, settings.SurgeHeight * body.Scale);

            PlaceTorso(rig, body, settings, frame, -LeanBackOnWall(settings, frame), motion * surge);
            TiltHead(rig, frame, settings.HeadUpDegrees);

            float handHeight = body.ShoulderHeight + settings.HandRaise * body.Scale;
            float footHeight = settings.FootRaise * body.Scale;

            PlaceLimbOnWall(rig, body, settings, frame, LEFT_HAND, LEFT * settings.HandSide, handHeight, motion * LimbOffset(stride, settings, SAME_PHASE));
            PlaceLimbOnWall(rig, body, settings, frame, RIGHT_HAND, RIGHT * settings.HandSide, handHeight, motion * LimbOffset(stride, settings, OPPOSITE_PHASE));
            PlaceLimbOnWall(rig, body, settings, frame, LEFT_FOOT, LEFT * settings.FootSide, footHeight, motion * LimbOffset(stride, settings, OPPOSITE_PHASE));
            PlaceLimbOnWall(rig, body, settings, frame, RIGHT_FOOT, RIGHT * settings.FootSide, footHeight, motion * LimbOffset(stride, settings, SAME_PHASE));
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
        /// У угла стена меняется не сразу, а вместе с поворотом корпуса: кисти ставятся перед тем, куда
        /// тело смотрит сейчас, и проходят диагональ. Иначе они в первый же тик прыгали на новую грань.
        /// </remarks>
        private Vector3 ToWallNow(Transform root)
        {
            if (_climb.Mode != ClimbMode.Shifting)
                return (Vector3)WallFinder.DirectionOf(_climb.Wall);

            Vector3 facing = root.forward;
            facing.y = 0f;

            return facing.sqrMagnitude > 0f ? facing.normalized : (Vector3)WallFinder.DirectionOf(_climb.Wall);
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

            PlaceHand(rig, body, LEFT_HAND, CreatureBone.LeftUpperArm, leftHand, frame);
            PlaceHand(rig, body, RIGHT_HAND, CreatureBone.RightUpperArm, rightHand, frame);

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
            Vector3 wallFoot = FootholdOrHanging(rig, body, settings, frame, onWall + sideways, side);
            Vector3 target = Vector3.Lerp(wallFoot, onLedge + sideways, share);

            PlaceFoot(rig, body, index, target, frame);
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

        private void PlaceLimbOnWall(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            int index,
            float side,
            float height,
            Vector3 cycleOffset
        )
        {
            Vector3 target = frame.WallFace
                - frame.ToWall * (settings.OffWall * body.Scale)
                + frame.AlongWall * (side * body.Scale)
                + Vector3.up * height
                + cycleOffset;

            bool isHand = index == LEFT_HAND || index == RIGHT_HAND;

            if (isHand)
            {
                CreatureBone shoulder = index == LEFT_HAND ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;
                Vector3 towardBody = -frame.AlongWall * Mathf.Sign(side);
                Vector3 hold = target;
                bool hasWorld = frame.World != null;

                if (hasWorld)
                    WallGrip.TryFindHandHold(frame.World, target, frame.ToWall, towardBody, HAND_MAX_DROP, HAND_MAX_SLIDE, out hold);

                PlaceHand(rig, body, index, shoulder, hold, frame);

                return;
            }

            PlaceFoot(rig, body, index, FootholdOrHanging(rig, body, settings, frame, target, side), frame);
        }

        /// <summary>Стопа на стене, если за ней блок, иначе свисающая под тазом: в воздух она не упирается.</summary>
        private static Vector3 FootholdOrHanging(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterClimbPoseSettings settings,
            WallFrame frame,
            Vector3 target,
            float side
        )
        {
            bool hasFoothold = frame.World == null || WallGrip.HasWallBehind(frame.World, target, frame.ToWall);
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hasFoothold || hips == null)
                return target;

            Vector3 sideways = frame.AlongWall * (Mathf.Sign(side) * settings.FootSide * body.Scale);

            return hips.position + Vector3.down * (body.LegReach * HANGING_LEG_SHARE) + sideways;
        }

        /// <remarks>Не достающая до цели кисть укорачивает ход вдоль стены, а не отлипает от неё (<see cref="WallLimbReach"/>).</remarks>
        private void PlaceHand(CreatureRigView rig, in CharacterProportions body, int index, CreatureBone shoulderBone, Vector3 target, WallFrame frame)
        {
            Transform shoulder = rig.BoneOf(shoulderBone);

            if (shoulder == null)
                return;

            Vector3 limited = WallLimbReach.OnWallWithinReach(target, shoulder.position, body.ArmReach, frame.ToWall);
            Place(rig, index, limited, frame.Facing * rig.RestRotationOf(_bones[index]));
        }

        private void PlaceFoot(CreatureRigView rig, in CharacterProportions body, int index, Vector3 target, WallFrame frame)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            Vector3 limited = WallLimbReach.OnWallWithinReach(target, hips.position, body.LegReach, frame.ToWall);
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
    }
}
