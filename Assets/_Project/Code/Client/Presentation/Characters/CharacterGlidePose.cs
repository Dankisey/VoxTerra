using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>
    /// Где висит крыло, слой сообщает наружу: его модель ставит <see cref="CharacterView"/>, а кисти берутся
    /// за ту же перекладину.
    /// </remarks>
    public sealed class CharacterGlidePose : IOverlayPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float BAR_HOLD_WEIGHT = 0.5f;
        private const float ONE_CYCLE = 1f;
        private const float HALF_CYCLE = 0.5f;
        private const float FULL_TURN = 2f * math.PI;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;

        private const int HIPS = 0;
        private const int SPINE = 1;
        private const int CHEST = 2;
        private const int NECK = 3;
        private const int HEAD = 4;
        private const int LEFT_HAND = 5;
        private const int RIGHT_HAND = 6;
        private const int LEFT_FOOT = 7;
        private const int RIGHT_FOOT = 8;

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.Neck,
            CreatureBone.Head,
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot
        };

        private readonly Vector3[] _localPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _localRotations = new Quaternion[_bones.Length];
        private readonly Vector3[] _worldPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _worldRotations = new Quaternion[_bones.Length];

        private float _fadeShare;
        private float _pitchDegrees;
        private float _bankDegrees;
        private float _swayPhase;
        private bool _hasAppliedPose;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare);

        /// <summary>Руки держат перекладину: оружие на это время визуально убрано.</summary>
        public bool IsHoldingBar => Weight > BAR_HOLD_WEIGHT;

        /// <summary>Середина крыла в мире после последней постановки.</summary>
        public Vector3 WingPosition { get; private set; }

        public Quaternion WingRotation { get; private set; } = Quaternion.identity;

        public bool IsShown => Weight > NO_WEIGHT;

        public IReadOnlyList<CreatureBone> PlacedBones => _bones;

        public void Advance(GlideState glide, bool isDead, float deltaTime, CharacterGlidePoseSettings settings)
        {
            if (isDead)
            {
                _fadeShare = NO_WEIGHT;

                return;
            }

            float frameSeconds = math.max(deltaTime, 0f);
            float fadeSeconds = glide.IsOpen ? settings.EnterSeconds : settings.ExitSeconds;
            float fadeStep = frameSeconds / math.max(fadeSeconds, MIN_SECONDS);
            _fadeShare = Mathf.MoveTowards(_fadeShare, glide.IsOpen ? FULL_WEIGHT : NO_WEIGHT, fadeStep);

            // Сложенный планер держит последние углы: иначе крыло, складываясь, выпрямлялось бы рывком.
            if (glide.IsOpen)
            {
                float angleStep = math.saturate(frameSeconds / settings.AngleTimeConstant);
                _pitchDegrees = Mathf.Lerp(_pitchDegrees, math.degrees(glide.Pitch), angleStep);
                _bankDegrees = Mathf.Lerp(_bankDegrees, math.degrees(glide.Bank), angleStep);
            }

            _swayPhase = (_swayPhase + frameSeconds / settings.SwaySeconds) % ONE_CYCLE;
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

        /// <remarks>Корпус — до кистей и стоп: они дети таза, и сдвинутый после таз унёс бы их.</remarks>
        public void Apply(CreatureRigView rig, in CharacterProportions body, CharacterGlidePoseSettings settings)
        {
            RestorePose(rig);

            if (IsShown == false)
                return;

            PlaceOver(rig, body, settings);
            _hasAppliedPose = true;
        }

        public void PlaceOver(in HumanoidPoseFrame frame)
        {
            PlaceOver(frame.Rig, frame.Body, frame.Settings.Body.GlidePose);
        }

        /// <summary>Ставит позу поверх того, что сейчас стоит на костях, без возврата в следующем кадре.</summary>
        /// <remarks>Корпус — до кистей и стоп: они дети таза, и сдвинутый после таз унёс бы их.</remarks>
        public void PlaceOver(CreatureRigView rig, in CharacterProportions body, CharacterGlidePoseSettings settings)
        {
            CapturePose(rig);

            Transform root = rig.transform;
            Quaternion glider = GliderRotationOf(root.rotation);
            Quaternion lean = glider * Quaternion.AngleAxis(settings.ProneLeanDegrees, Vector3.right);
            Quaternion leanInRoot = Quaternion.Inverse(root.rotation) * lean;
            float headLean = settings.ProneLeanDegrees * (FULL_WEIGHT - settings.HeadUpShare);
            Quaternion headTurn = glider * Quaternion.AngleAxis(headLean, Vector3.right);
            Quaternion neckTurn = Quaternion.Slerp(lean, headTurn, HALF_CYCLE);
            Vector3 pivot = Vector3.up * settings.BodyPivotHeight;

            WingPosition = root.TransformPoint(pivot) + glider * Vector3.up * (settings.WingAbovePivot * body.Scale);
            WingRotation = glider;

            PlaceHips(rig, root, pivot, leanInRoot, lean);
            Turn(rig, SPINE, lean * rig.RestRotationOf(CreatureBone.Spine));
            Turn(rig, CHEST, lean * rig.RestRotationOf(CreatureBone.Chest));
            Turn(rig, NECK, neckTurn * rig.RestRotationOf(CreatureBone.Neck));
            Turn(rig, HEAD, headTurn * rig.RestRotationOf(CreatureBone.Head));
            PlaceHand(rig, body, settings, LEFT_HAND, CreatureBone.LeftUpperArm, LEFT, lean);
            PlaceHand(rig, body, settings, RIGHT_HAND, CreatureBone.RightUpperArm, RIGHT, lean);
            PlaceFoot(rig, body, settings, LEFT_FOOT, LEFT, lean);
            PlaceFoot(rig, body, settings, RIGHT_FOOT, RIGHT, lean);
        }

        public void Reset(CreatureRigView rig)
        {
            RestorePose(rig);
            _fadeShare = NO_WEIGHT;
        }

        public Vector3 BarGripOf(float side, float scale, CharacterGlidePoseSettings settings)
        {
            Vector3 grip = new Vector3(side * settings.BarHalfWidth, -settings.BarBelowWing, settings.BarForward);

            return WingPosition + WingRotation * (grip * scale);
        }

        /// <remarks>В Unity поворот вокруг «вправо» на плюс опускает нос, вокруг «вперёд» на плюс поднимает правое крыло.</remarks>
        private Quaternion GliderRotationOf(Quaternion heading)
        {
            Quaternion noseUp = Quaternion.AngleAxis(-_pitchDegrees, Vector3.right);
            Quaternion rightWingDown = Quaternion.AngleAxis(-_bankDegrees, Vector3.forward);

            return heading * noseUp * rightWingDown;
        }

        private void PlaceHips(CreatureRigView rig, Transform root, Vector3 pivot, Quaternion leanInRoot, Quaternion lean)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);

            if (hips == null)
                return;

            Vector3 restHips = rig.RestPositionOf(CreatureBone.Hips);
            Vector3 target = root.TransformPoint(pivot + leanInRoot * (restHips - pivot));

            hips.SetPositionAndRotation(
                Vector3.Lerp(_worldPositions[HIPS], target, Weight),
                Quaternion.Slerp(_worldRotations[HIPS], lean * rig.RestRotationOf(CreatureBone.Hips), Weight)
            );
        }

        private void PlaceHand(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterGlidePoseSettings settings,
            int index,
            CreatureBone shoulderBone,
            float side,
            Quaternion lean
        )
        {
            Transform shoulder = rig.BoneOf(shoulderBone);
            Transform hand = rig.BoneOf(_bones[index]);

            if (shoulder == null || hand == null)
                return;

            Vector3 grip = BarGripOf(side, body.Scale, settings);
            Vector3 reachable = (Vector3)FootStepper.WithinJointReach(grip, shoulder.position, settings.HandReach * body.Scale);
            Quaternion rotation = lean * rig.RestRotationOf(_bones[index]);

            hand.SetPositionAndRotation(
                Vector3.Lerp(_worldPositions[index], reachable, Weight),
                Quaternion.Slerp(_worldRotations[index], rotation, Weight)
            );
        }

        private void PlaceFoot(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterGlidePoseSettings settings,
            int index,
            float side,
            Quaternion lean
        )
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);
            Transform foot = rig.BoneOf(_bones[index]);

            if (hips == null || foot == null)
                return;

            Vector3 alongLegs = lean * Vector3.down;
            Vector3 right = lean * Vector3.right;
            Vector3 belly = lean * Vector3.forward;
            float cycle = FULL_TURN * (_swayPhase + (side > 0f ? HALF_CYCLE : 0f));
            Vector3 target = hips.position
                + alongLegs * (body.LegReach * settings.LegLengthShare)
                + right * (side * body.StanceHalfWidth)
                + belly * (settings.LegSway * body.Scale * math.sin(cycle));
            Vector3 reachable = (Vector3)FootStepper.WithinJointReach(target, hips.position, body.LegReach);
            Quaternion rotation = lean * Quaternion.AngleAxis(settings.PointDegrees, Vector3.right) * rig.RestRotationOf(_bones[index]);

            foot.SetPositionAndRotation(
                Vector3.Lerp(_worldPositions[index], reachable, Weight),
                Quaternion.Slerp(_worldRotations[index], rotation, Weight)
            );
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

        private void Turn(CreatureRigView rig, int index, Quaternion rotation)
        {
            Transform bone = rig.BoneOf(_bones[index]);

            if (bone != null)
                bone.rotation = Quaternion.Slerp(_worldRotations[index], rotation, Weight);
        }
    }
}
