using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public sealed class CharacterSwimPose : IPartialOverlayPose
    {
        private const float MIN_SECONDS = 0.01f;
        private const float ARMS_BUSY_WEIGHT = 0.5f;
        private const float STILL_SPEED = 0.05f;
        private const float FLAT_DEGREES = 90f;
        private const float HEAD_DOWN_DEGREES = 180f;
        private const int TREAD_PHASE = 0;
        private const int STROKE_PHASE = 1;

        private readonly PoseTrackDraft _draft;
        private CharacterSwimPoseSettings _settings;
        private float _fadeShare;
        private float _actionShare;
        private float _leanDegrees;
        private float _moveShare;
        private float _strokePhase;
        private float _bobPhase;
        private Vector3 _lastRoot;
        private bool _hasLastRoot;
        private readonly MovementStep _movementStep;
        private readonly FootReach _footReach;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly WallLimbReach _wallLimbReach;

        public CharacterSwimPose(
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

        public float Weight => LegsWeight * (1f - math.smoothstep(0f, 1f, _actionShare));
        public float LegsWeight => math.smoothstep(0f, 1f, _fadeShare);
        public bool IsStroking => Weight > ARMS_BUSY_WEIGHT;
        public bool IsShown => LegsWeight > 0f;
        public IReadOnlyList<CreatureBone> PlacedBones => _draft.PlacedBones;
        public PoseTrack Track => _settings?.Track;
        public float MainCycle => _strokePhase;
        public float SecondaryCycle => _bobPhase;
        public float Blend => _moveShare;
        public int FirstPhase => TREAD_PHASE;
        public int SecondPhase => STROKE_PHASE;
        public float MainPeriodSeconds => _settings == null ? 0f : Mathf.Lerp(_settings.TreadSeconds, _settings.StrokeSeconds, _moveShare);
        public float SecondaryPeriodSeconds => _settings?.BobSeconds ?? 0f;

        public void Advance(
            bool isSwimming,
            bool isDead,
            float actionWeight,
            Vector3 root,
            Quaternion rotation,
            bool isHeadUnderWater,
            float deltaTime,
            CharacterSwimPoseSettings settings
        )
        {
            _settings = settings;

            if (isDead)
            {
                _fadeShare = 0f;

                return;
            }

            float seconds = math.max(deltaTime, 0f);
            float fadeSeconds = isSwimming ? settings.EnterSeconds : settings.ExitSeconds;
            float fadeStep = seconds / math.max(fadeSeconds, MIN_SECONDS);
            float actionStep = seconds / math.max(settings.ActionBlendSeconds, MIN_SECONDS);
            _fadeShare = Mathf.MoveTowards(_fadeShare, isSwimming ? 1f : 0f, fadeStep);
            _actionShare = Mathf.MoveTowards(_actionShare, math.saturate(actionWeight), actionStep);
            Vector3 velocity = MeasureVelocity(root, seconds);
            _moveShare = math.saturate(velocity.magnitude / settings.FullStrokeSpeed);
            float wantedLean = WantedLeanOf(velocity, rotation, isHeadUnderWater, settings);
            float leanStep = math.saturate(seconds / settings.LeanTimeConstant);
            _leanDegrees = Mathf.Lerp(_leanDegrees, wantedLean, leanStep);
            _strokePhase = (_strokePhase + seconds / MainPeriodSeconds) % 1f;
            _bobPhase = (_bobPhase + seconds / SecondaryPeriodSeconds) % 1f;
        }

        public void PlaceOver(in PoseFrame frame)
        {
            PlaceTrack(frame, frame.Settings.Body.SwimPose);
        }

        public void PlaceOver(CreatureRigView rig, in CharacterProportions body, CharacterSwimPoseSettings settings)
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
            _actionShare = 0f;
            _leanDegrees = 0f;
            _hasLastRoot = false;
        }

        private void PlaceTrack(in PoseFrame frame, CharacterSwimPoseSettings settings)
        {
            PoseTrackDraftContext context = new PoseTrackDraftContext
            {
                Track = settings.Track,
                FirstPhase = FirstPhase,
                SecondPhase = SecondPhase,
                Blend = Blend,
                Clocks = new PoseCycleTime(MainCycle, SecondaryCycle),
                Frame = frame,
                PoseRotation = frame.RigTransform.rotation,
                BodyLeanDegrees = _leanDegrees - TreadLeanOf(settings.Track),
                BodyPivot = Vector3.up * settings.BodyPivotHeight,
                BodyWeight = Weight,
                LegsWeight = LegsWeight
            };
            _draft.PlaceOver(context);
        }

        private Vector3 MeasureVelocity(Vector3 root, float seconds)
        {
            Vector3 velocity = _hasLastRoot && seconds > 0f ? (root - _lastRoot) / seconds : Vector3.zero;
            _lastRoot = root;
            _hasLastRoot = true;

            return velocity;
        }

        private float WantedLeanOf(Vector3 velocity, Quaternion rotation, bool isHeadUnderWater, CharacterSwimPoseSettings settings)
        {
            float treadLean = TreadLeanOf(settings.Track);

            if (velocity.magnitude < STILL_SPEED)
                return treadLean;

            Vector3 forward = rotation * Vector3.forward;
            float ahead = Vector3.Dot(new Vector3(velocity.x, 0f, velocity.z), new Vector3(forward.x, 0f, forward.z).normalized);
            float elevation = math.degrees(math.atan2(velocity.y, ahead));
            float alongMotion = math.clamp(FLAT_DEGREES - elevation, 0f, HEAD_DOWN_DEGREES);

            if (isHeadUnderWater == false)
                alongMotion = math.min(alongMotion, settings.SurfaceMaxLeanDegrees);

            return Mathf.Lerp(treadLean, alongMotion, _moveShare);
        }

        private float TreadLeanOf(PoseTrack track)
        {
            if (track == null || track.TryGetPhase(TREAD_PHASE, out PoseTrackPhase phase) == false)
                return 0f;

            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion.Part == PosePart.Hips)
                    return motion.From.LeanDegrees;
            }

            return 0f;
        }
    }
}
