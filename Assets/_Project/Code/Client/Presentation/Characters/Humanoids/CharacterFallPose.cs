using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public sealed class CharacterFallPose : IPartialOverlayPose
    {
        private const float MIN_SECONDS = 0.01f;
        private const int FALL_PHASE = 0;

        private readonly PoseTrackDraft _draft;
        private CharacterFallPoseSettings _settings;
        private float _fadeShare;
        private float _actionShare;
        private float _swayPhase;
        private readonly MovementStep _movementStep;

        public CharacterFallPose(
            MovementStep movementStepDependency,
            FootReach footReachDependency,
            PosePartGeometryFactory posePartGeometryFactoryDependency,
            PoseTrackSampler poseTrackSamplerDependency,
            WallLimbReach wallLimbReachDependency
        )
        {
            _movementStep = movementStepDependency;
            _draft = new PoseTrackDraft(
                footReachDependency: footReachDependency,
                posePartGeometryFactoryDependency: posePartGeometryFactoryDependency,
                poseTrackSamplerDependency: poseTrackSamplerDependency,
                wallLimbReachDependency: wallLimbReachDependency
            );
        }

        public float Weight => LegsWeight * (1f - math.smoothstep(0f, 1f, _actionShare));
        public float LegsWeight => math.smoothstep(0f, 1f, _fadeShare);
        public bool IsShown => LegsWeight > 0f && Track != null;
        public IReadOnlyList<CreatureBone> PlacedBones => _draft.PlacedBones;
        public PoseTrack Track => _settings?.Track;
        public float MainCycle => _swayPhase;
        public float SecondaryCycle => 0f;
        public float Blend => 0f;
        public int FirstPhase => FALL_PHASE;
        public int SecondPhase => FALL_PHASE;
        public float MainPeriodSeconds => _settings?.SwaySeconds ?? 0f;
        public float SecondaryPeriodSeconds => 0f;

        public void Advance(bool isInFreeAir, bool isDead, float verticalSpeed, float actionWeight, float deltaTime, CharacterFallPoseSettings settings)
        {
            _settings = settings;

            if (isDead)
            {
                _fadeShare = 0f;

                return;
            }

            float seconds = math.max(deltaTime, 0f);
            float riseShare = math.saturate(verticalSpeed / settings.FullRiseSpeed);
            float targetShare = isInFreeAir ? 1f - riseShare : 0f;
            float fadeSeconds = targetShare > _fadeShare ? settings.EnterSeconds : settings.ExitSeconds;
            float actionStep = seconds / math.max(settings.ActionBlendSeconds, MIN_SECONDS);
            _fadeShare = Mathf.MoveTowards(_fadeShare, targetShare, seconds / math.max(fadeSeconds, MIN_SECONDS));
            _actionShare = Mathf.MoveTowards(_actionShare, math.saturate(actionWeight), actionStep);
            _swayPhase = (_swayPhase + seconds / settings.SwaySeconds) % 1f;
        }

        public void PlaceOver(in PoseFrame frame)
        {
            PlaceTrack(frame, frame.Settings.Body.FallPose);
        }

        public void PlaceOver(CreatureRigView rig, in CharacterProportions body, CharacterFallPoseSettings settings)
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
        }

        private void PlaceTrack(in PoseFrame frame, CharacterFallPoseSettings settings)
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
                BodyPivot = Vector3.up * settings.BodyPivotHeight,
                BodyWeight = Weight,
                LegsWeight = LegsWeight
            };
            _draft.PlaceOver(context);
        }
    }
}
