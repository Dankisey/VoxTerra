using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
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

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot
        };

        private readonly Vector3[] _localPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _localRotations = new Quaternion[_bones.Length];
        private readonly Vector3[] _worldPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _worldRotations = new Quaternion[_bones.Length];

        private ClimbState _climb;
        private float _fadeShare;
        private float _pathMeters;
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

            bool isClimbing = climb.Mode == ClimbMode.Climbing;

            if (isClimbing && _hasLastRoot)
                _pathMeters += Vector3.Distance(rootPosition, _lastRoot);

            if (isOnWall == false)
                _pathMeters = 0f;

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
        public void Apply(CreatureRigView rig, in CharacterProportions body, float wallDistance, CharacterClimbPoseSettings settings)
        {
            RestorePose(rig);

            bool hasWall = _climb.Wall != ClimbWallSide.None;

            if (Weight <= NO_WEIGHT || hasWall == false)
                return;

            CapturePose(rig);

            Vector3 root = rig.transform.position;
            Vector3 toWall = (Vector3)WallFinder.DirectionOf(_climb.Wall);
            Vector3 alongWall = Vector3.Cross(Vector3.up, toWall);
            Quaternion facing = Quaternion.LookRotation(toWall, Vector3.up);
            Vector3 wallFace = root + toWall * wallDistance;
            WallFrame frame = new WallFrame(root, toWall, alongWall, facing, wallFace);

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
            _hasLastRoot = false;
            _climb = default(ClimbState);
        }

        private void ApplyClimb(CreatureRigView rig, in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame)
        {
            PlaceTorso(rig, body, settings, frame, settings.LeanDegrees);

            float stride = settings.Stride * body.Scale;
            float handHeight = body.ShoulderHeight + settings.HandRaise * body.Scale;
            float footHeight = settings.FootRaise * body.Scale;

            PlaceLimbOnWall(rig, body, settings, frame, LEFT_HAND, LEFT * settings.HandSide, handHeight, LimbOffset(stride, settings, SAME_PHASE));
            PlaceLimbOnWall(rig, body, settings, frame, RIGHT_HAND, RIGHT * settings.HandSide, handHeight, LimbOffset(stride, settings, OPPOSITE_PHASE));
            PlaceLimbOnWall(rig, body, settings, frame, LEFT_FOOT, LEFT * settings.FootSide, footHeight, LimbOffset(stride, settings, OPPOSITE_PHASE));
            PlaceLimbOnWall(rig, body, settings, frame, RIGHT_FOOT, RIGHT * settings.FootSide, footHeight, LimbOffset(stride, settings, SAME_PHASE));
        }

        /// <remarks>
        /// Кисти лежат на верху уступа у самого края всё подтягивание, а корпус наклоняется к ним: тело
        /// поднимают руки. Стопы остаются у обычного шагателя — он поджимает их в воздухе и ставит на уступ.
        /// </remarks>
        private void ApplyMantle(CreatureRigView rig, in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame)
        {
            PlaceTorso(rig, body, settings, frame, settings.MantleLeanDegrees);

            float ledgeTop = _climb.MantleTo.y;
            Vector3 edge = new Vector3(frame.WallFace.x, ledgeTop, frame.WallFace.z) + frame.ToWall * (settings.MantleHandOverEdge * body.Scale);
            Vector3 leftHand = edge + frame.AlongWall * (LEFT * settings.MantleHandSide * body.Scale);
            Vector3 rightHand = edge + frame.AlongWall * (RIGHT * settings.MantleHandSide * body.Scale);

            PlaceHand(rig, body, LEFT_HAND, CreatureBone.LeftUpperArm, leftHand, frame.Facing);
            PlaceHand(rig, body, RIGHT_HAND, CreatureBone.RightUpperArm, rightHand, frame.Facing);
        }

        private float LimbOffset(float stride, CharacterClimbPoseSettings settings, float phaseShift)
        {
            return ClimbLimbCycle.HeightOffset(_pathMeters, phaseShift, stride, settings.PlantShare);
        }

        private void PlaceTorso(CreatureRigView rig, in CharacterProportions body, CharacterClimbPoseSettings settings, WallFrame frame, float leanDegrees)
        {
            Quaternion leaning = frame.Facing * Quaternion.AngleAxis(leanDegrees, Vector3.right);
            Vector3 hips = frame.Root + Vector3.up * body.HipHeight + frame.ToWall * (settings.HipsToWall * body.Scale);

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
            float cycleOffset
        )
        {
            Vector3 target = frame.WallFace
                - frame.ToWall * (settings.OffWall * body.Scale)
                + frame.AlongWall * (side * body.Scale)
                + Vector3.up * (height + cycleOffset);

            bool isHand = index == LEFT_HAND || index == RIGHT_HAND;

            if (isHand)
            {
                CreatureBone shoulder = index == LEFT_HAND ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;
                PlaceHand(rig, body, index, shoulder, target, frame.Facing);

                return;
            }

            PlaceFoot(rig, body, index, target, frame.Facing);
        }

        private void PlaceHand(CreatureRigView rig, in CharacterProportions body, int index, CreatureBone shoulderBone, Vector3 target, Quaternion facing)
        {
            Transform shoulder = rig.BoneOf(shoulderBone);

            if (shoulder == null)
                return;

            Vector3 limited = (Vector3)FootStepper.WithinJointReach(target, shoulder.position, body.ArmReach);
            Place(rig, index, limited, facing * rig.RestRotationOf(_bones[index]));
        }

        private void PlaceFoot(CreatureRigView rig, in CharacterProportions body, int index, Vector3 target, Quaternion facing)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            Vector3 limited = (Vector3)FootStepper.WithinJointReach(target, hips.position, body.LegReach);
            Place(rig, index, limited, facing * rig.RestRotationOf(_bones[index]));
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

            public WallFrame(Vector3 root, Vector3 toWall, Vector3 alongWall, Quaternion facing, Vector3 wallFace)
            {
                Root = root;
                ToWall = toWall;
                AlongWall = alongWall;
                Facing = facing;
                WallFace = wallFace;
            }
        }
    }
}
