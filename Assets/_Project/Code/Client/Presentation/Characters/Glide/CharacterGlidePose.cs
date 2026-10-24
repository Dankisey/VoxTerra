using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;

namespace _Project.Code.Client.Presentation.Characters.Glide
{
    public sealed class CharacterGlidePose : IPartialOverlayPose
    {
        private const float MIN_SECONDS = 0.01f;
        private const float BAR_HOLD_WEIGHT = 0.5f;
        private const int GLIDE_PHASE = 0;

        private readonly PoseTrackDraft _draft;
        private CharacterGlidePoseSettings _settings;
        private float _fadeShare;
        private float _pitchDegrees;
        private float _bankDegrees;
        private float _swayPhase;
        private readonly MovementStep _movementStep;
        private readonly FootReach _footReach;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly WallLimbReach _wallLimbReach;

        public CharacterGlidePose(
            MovementStep movementStepDependency,
            FootReach footReachDependency,
            PosePartGeometryFactory posePartGeometryFactoryDependency,
            PoseTrackSampler poseTrackSamplerDependency,
            WallLimbReach wallLimbReachDependency
        )
        {
            _footReach = footReachDependency;
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _wallLimbReach = wallLimbReachDependency;
            _movementStep = movementStepDependency;
            _draft = new PoseTrackDraft(
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );
        }

        public float Weight => math.smoothstep(0f, 1f, _fadeShare);
        public bool IsHoldingBar => Weight > BAR_HOLD_WEIGHT;

        public Vector3 WingPosition { get; private set; }
        public Quaternion WingRotation { get; private set; } = Quaternion.identity;
        public float ModelScale { get; private set; } = 1f;
        public bool IsShown => Weight > 0f;
        public IReadOnlyList<CreatureBone> PlacedBones => _draft.PlacedBones;
        public PoseTrack Track => _settings?.Track;
        public float MainCycle => _swayPhase;
        public float SecondaryCycle => 0f;
        public float Blend => 0f;
        public int FirstPhase => GLIDE_PHASE;
        public int SecondPhase => GLIDE_PHASE;
        public float MainPeriodSeconds => _settings?.SwaySeconds ?? 0f;
        public float SecondaryPeriodSeconds => 0f;

        public void Advance(GlideState glide, bool isDead, float deltaTime, CharacterGlidePoseSettings settings)
        {
            _settings = settings;

            if (isDead)
            {
                _fadeShare = 0f;

                return;
            }

            float seconds = math.max(deltaTime, 0f);
            float fadeSeconds = glide.IsOpen ? settings.EnterSeconds : settings.ExitSeconds;
            _fadeShare = Mathf.MoveTowards(_fadeShare, glide.IsOpen ? 1f : 0f, seconds / math.max(fadeSeconds, MIN_SECONDS));

            if (glide.IsOpen)
            {
                float angleStep = math.saturate(seconds / settings.AngleTimeConstant);
                _pitchDegrees = Mathf.Lerp(_pitchDegrees, math.degrees(glide.Pitch), angleStep);
                _bankDegrees = Mathf.Lerp(_bankDegrees, math.degrees(glide.Bank), angleStep);
            }

            _swayPhase = (_swayPhase + seconds / settings.SwaySeconds) % 1f;
        }

        public void PlaceOver(in PoseFrame frame)
        {
            PlaceTrack(frame, frame.Settings.Body.GlidePose);
        }

        public void PlaceOver(CreatureRigView rig, in CharacterProportions body, CharacterGlidePoseSettings settings)
        {
            PoseFrame frame = new PoseFrame(
                input: default, rig: rig, body: body,
                stanceYaw: 0f,
                headPitchOffset: 0f,
                headBaseYaw: 0f,
                world: null,
                settings: null,
                movementStepDependency: _movementStep
            );
            PlaceTrack(frame, settings);
        }

        public bool TryGetPointSpace(PosePartMotion motion, out PoseAnchorSpace space)
        {
            return _draft.TryGetPointSpace(motion, out space);
        }

        public bool IsPosed(CreatureBone bone)
        {
            return _draft.IsPosed(bone);
        }

        public void Reset()
        {
            _fadeShare = 0f;
        }

        public Vector3 BarGripOf(float side, float scale, CharacterGlidePoseSettings settings)
        {
            GliderModel model = settings.Model;

            if (model == null || model.HasGrips == false)
                return WingPosition;

            Vector3 grip = side < 0f ? model.LeftGripPoint : model.RightGripPoint;

            return WingPosition + WingRotation * (grip * scale);
        }

        private void PlaceTrack(in PoseFrame frame, CharacterGlidePoseSettings settings)
        {
            Quaternion noseUp = Quaternion.AngleAxis(-_pitchDegrees, Vector3.right);
            Quaternion rightWingDown = Quaternion.AngleAxis(-_bankDegrees, Vector3.forward);
            Quaternion glider = frame.RigTransform.rotation * noseUp * rightWingDown;
            Vector3 pivot = Vector3.up * settings.BodyPivotHeight;
            WingPosition = frame.RigTransform.TransformPoint(pivot) + glider * Vector3.up * (settings.WingAbovePivot * frame.Body.Scale);
            WingRotation = glider;
            ModelScale = frame.Body.Scale;
            PoseTrackDraftContext context = new PoseTrackDraftContext
            {
                Track = settings.Track,
                FirstPhase = FirstPhase,
                SecondPhase = SecondPhase,
                Blend = Blend,
                Clocks = new PoseCycleTime(MainCycle, SecondaryCycle),
                Frame = frame,
                PoseRotation = glider,
                BodyPivot = pivot,
                GliderLeftGrip = BarGripOf(-1f, frame.Body.Scale, settings),
                GliderRightGrip = BarGripOf(1f, frame.Body.Scale, settings),
                HasGliderGrips = settings.Model != null && settings.Model.HasGrips,
                BodyWeight = Weight,
                LegsWeight = Weight
            };
            _draft.PlaceOver(context);
        }
    }
}
