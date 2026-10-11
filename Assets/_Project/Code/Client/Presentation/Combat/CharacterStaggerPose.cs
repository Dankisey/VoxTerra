using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Плавно сажает ошеломлённого персонажа на землю. Корень, форма и симуляция не меняются.</summary>
    public sealed class CharacterStaggerPose : IOverlayPose
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float HAND_SUPPORT_WEIGHT = 0.05f;
        private const float GROUND_PROBE_DOWN = 0.5f;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const float NECK_LEAN_SHARE = 0.5f;
        private const int HIPS = 0;
        private const int SPINE = 1;
        private const int CHEST = 2;
        private const int HEAD = 3;
        private const int LEFT_HAND = 4;
        private const int RIGHT_HAND = 5;
        private const int LEFT_FOOT = 6;
        private const int RIGHT_FOOT = 7;
        private const int NECK = 8;
        private const int UPPER_CHEST = 9;
        private const int LEFT_SHOULDER = 10;
        private const int RIGHT_SHOULDER = 11;

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.Head,
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot,
            CreatureBone.Neck,
            CreatureBone.UpperChest,
            CreatureBone.LeftShoulder,
            CreatureBone.RightShoulder
        };

        private readonly Vector3[] _localPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _localRotations = new Quaternion[_bones.Length];
        private readonly Vector3[] _worldPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _worldRotations = new Quaternion[_bones.Length];

        private float _fadeShare;
        private float _actionWeight;
        private bool _isGrounded;
        private bool _hasAppliedPose;

        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare) * (FULL_WEIGHT - _actionWeight);
        public bool IsSupportingGround => _isGrounded && Weight > HAND_SUPPORT_WEIGHT;

        public bool IsShown => Weight > NO_WEIGHT;

        public IReadOnlyList<CreatureBone> PlacedBones => _bones;

        public void Advance(
            bool isStaggered,
            bool isGrounded,
            bool isDead,
            float actionWeight,
            float deltaTime,
            CharacterStaggerPoseSettings settings
        )
        {
            _isGrounded = isGrounded;
            _actionWeight = isStaggered ? NO_WEIGHT : math.saturate(actionWeight);

            if (isDead)
            {
                _fadeShare = NO_WEIGHT;

                return;
            }

            bool isSitting = isStaggered && isGrounded;
            float wantedShare = isSitting ? FULL_WEIGHT : NO_WEIGHT;
            float fadeSeconds = isSitting ? settings.SitDownSeconds : settings.StandUpSeconds;
            float frameSeconds = math.max(deltaTime, 0f);
            float fadeStep = frameSeconds / math.max(fadeSeconds, MIN_SECONDS);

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

                if (bone == null)
                    continue;

                bone.SetLocalPositionAndRotation(_localPositions[index], _localRotations[index]);
            }

            _hasAppliedPose = false;
        }

        /// <summary>Сидячая добавка после обычных рук/стоп и отдачи; круговое движение головы накладывается позже.</summary>
        public void Apply(CreatureRigView rig, in CharacterProportions body, CharacterStaggerPoseSettings settings, IWorld world)
        {
            RestorePose(rig);

            if (IsShown == false)
                return;

            PlaceOver(rig, body, settings, world);
            _hasAppliedPose = true;
        }

        public void PlaceOver(in HumanoidPoseFrame frame)
        {
            PlaceOver(frame.Rig, frame.Body, frame.Settings.Body.StaggerPose, frame.World);
        }

        /// <summary>Ставит посадку поверх того, что сейчас стоит на костях, без возврата в следующем кадре.</summary>
        public void PlaceOver(CreatureRigView rig, in CharacterProportions body, CharacterStaggerPoseSettings settings, IWorld world)
        {
            CapturePose(rig);

            Transform root = rig.transform;
            Quaternion reclined = root.rotation * Quaternion.AngleAxis(-settings.BackLeanDegrees, Vector3.right);
            Quaternion neckRotation = root.rotation * Quaternion.AngleAxis(-settings.BackLeanDegrees * NECK_LEAN_SHARE, Vector3.right);
            Vector3 hipTarget = root.TransformPoint(new Vector3(0f, settings.SeatHeight, -settings.SeatBack));

            Place(rig, HIPS, hipTarget, reclined * rig.RestRotationOf(CreatureBone.Hips));
            Turn(rig, SPINE, reclined * rig.RestRotationOf(CreatureBone.Spine));
            Turn(rig, CHEST, reclined * rig.RestRotationOf(CreatureBone.Chest));
            Turn(rig, NECK, neckRotation * rig.RestRotationOf(CreatureBone.Neck));
            Turn(rig, HEAD, root.rotation * rig.RestRotationOf(CreatureBone.Head));
            CrouchTorso(rig, settings, reclined * Vector3.up);
            PlaceHand(rig, body, settings, world, LEFT_HAND, CreatureBone.LeftUpperArm, LEFT);
            PlaceHand(rig, body, settings, world, RIGHT_HAND, CreatureBone.RightUpperArm, RIGHT);
            PlaceFoot(rig, body, settings, LEFT_FOOT, LEFT);
            PlaceFoot(rig, body, settings, RIGHT_FOOT, RIGHT);
        }

        public void Reset(CreatureRigView rig)
        {
            RestorePose(rig);
            _fadeShare = NO_WEIGHT;
            _actionWeight = NO_WEIGHT;
            _isGrounded = false;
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

        private void CrouchTorso(CreatureRigView rig, CharacterStaggerPoseSettings settings, Vector3 bodyUp)
        {
            float heightShare = Mathf.Lerp(FULL_WEIGHT, settings.TorsoHeightShare, Weight);

            CompressBoneOffset(rig, SPINE, heightShare);
            CompressBoneOffset(rig, CHEST, heightShare);
            CompressBoneOffset(rig, UPPER_CHEST, heightShare);
            CompressBoneOffset(rig, NECK, heightShare);
            LowerShoulder(rig, LEFT_SHOULDER, heightShare, bodyUp);
            LowerShoulder(rig, RIGHT_SHOULDER, heightShare, bodyUp);
        }

        private void LowerShoulder(CreatureRigView rig, int index, float heightShare, Vector3 bodyUp)
        {
            Transform shoulder = rig.BoneOf(_bones[index]);

            if (shoulder == null)
                return;

            Vector3 localUp = shoulder.parent.InverseTransformDirection(bodyUp);
            Vector3 offset = _localPositions[index];
            float verticalOffset = Vector3.Dot(offset, localUp);

            shoulder.localPosition = offset + localUp * (verticalOffset * (heightShare - FULL_WEIGHT));
        }

        private void CompressBoneOffset(CreatureRigView rig, int index, float heightShare)
        {
            Transform bone = rig.BoneOf(_bones[index]);

            if (bone != null)
                bone.localPosition = _localPositions[index] * heightShare;
        }

        private void PlaceHand(
            CreatureRigView rig,
            in CharacterProportions body,
            CharacterStaggerPoseSettings settings,
            IWorld world,
            int index,
            CreatureBone shoulderBone,
            float side
        )
        {
            Transform shoulder = rig.BoneOf(shoulderBone);
            Transform hand = rig.BoneOf(_bones[index]);

            if (shoulder == null || hand == null)
                return;

            Transform root = rig.transform;
            Vector3 target = root.TransformPoint(new Vector3(side * settings.HandSide, settings.HandHeight, -settings.HandBack));

            if (world != null)
            {
                float ground = PairGroundProbe.GroundBelow(world, target, GROUND_PROBE_DOWN * body.Scale, root.position.y);

                target.y = ground + settings.HandHeight * body.Scale;
            }

            Vector3 blended = Vector3.Lerp(_worldPositions[index], target, Weight);
            Vector3 limited = (Vector3)FootStepper.WithinJointReach(blended, shoulder.position, body.ArmReach);
            Quaternion rotation = root.rotation * rig.RestRotationOf(_bones[index]);

            hand.SetPositionAndRotation(limited, Quaternion.Slerp(_worldRotations[index], rotation, Weight));
        }

        private void PlaceFoot(CreatureRigView rig, in CharacterProportions body, CharacterStaggerPoseSettings settings, int index, float side)
        {
            Transform hips = rig.BoneOf(CreatureBone.Hips);
            Transform foot = rig.BoneOf(_bones[index]);

            if (hips == null || foot == null)
                return;

            Transform root = rig.transform;
            float stanceSide = body.StanceHalfWidth / body.Scale;
            float ankleHeight = body.AnkleHeight / body.Scale;
            Vector3 target = root.TransformPoint(new Vector3(side * stanceSide, ankleHeight, settings.FootForward));
            Vector3 blended = Vector3.Lerp(_worldPositions[index], target, Weight);
            Vector3 limited = (Vector3)FootStepper.WithinJointReach(blended, hips.position, body.LegReach);
            Quaternion rotation = root.rotation * rig.RestRotationOf(_bones[index]);

            foot.SetPositionAndRotation(limited, Quaternion.Slerp(_worldRotations[index], rotation, Weight));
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
    }
}
