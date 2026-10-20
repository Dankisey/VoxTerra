using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    /// <summary>Тело в чужой руке болтается за шкирку, брошенное — кувыркается через голову; руки и ноги молотят воздух.</summary>
    /// <remarks>
    /// Где тело, решает сервер: в руке его несёт держащий, в полёте — толчок броска. Здесь только поворот всего тела
    /// вокруг шкирки или середины и конечности из дорожки. Кувырок копится, пока тело летит, и гаснет вместе с позой.
    /// </remarks>
    public sealed class CharacterCarriedPose : IPartialOverlayPose
    {
        private const float MIN_SECONDS = 0.01f;
        private const float HANDS_BUSY_WEIGHT = 0.5f;
        private const float FULL_TURN_DEGREES = 360f;

        private readonly PoseTrackDraft _draft = new PoseTrackDraft();
        private CharacterCarriedPoseSettings _settings;
        private float _fadeShare;
        private float _tumbleShare;
        private float _flailPhase;
        private float _tumbleDegrees;

        public float Weight => math.smoothstep(0f, 1f, _fadeShare);
        public bool IsFlailing => Weight > HANDS_BUSY_WEIGHT;
        public bool IsShown => Weight > 0f;
        public IReadOnlyList<CreatureBone> PlacedBones => _draft.PlacedBones;
        public PoseTrack Track => _settings?.Track;
        public float MainCycle => _flailPhase;
        public float SecondaryCycle => 0f;
        public float Blend => math.smoothstep(0f, 1f, _tumbleShare);
        public int FirstPhase => CharacterCarriedPoseSettings.HANG_PHASE;
        public int SecondPhase => CharacterCarriedPoseSettings.TUMBLE_PHASE;
        public float MainPeriodSeconds => _settings?.FlailSeconds ?? 0f;
        public float SecondaryPeriodSeconds => 0f;

        /// <summary>Сколько градусов тело уже перевернулось в полёте.</summary>
        public float TumbleDegrees => _tumbleDegrees;

        public void Advance(bool isHeld, bool isThrown, bool isDead, float deltaTime, CharacterCarriedPoseSettings settings)
        {
            _settings = settings;

            if (isDead || settings.Track == null)
            {
                Reset();

                return;
            }

            float seconds = math.max(deltaTime, 0f);
            bool isCarried = isHeld || isThrown;
            float fadeSeconds = isCarried ? settings.EnterSeconds : settings.ExitSeconds;
            _fadeShare = Mathf.MoveTowards(_fadeShare, isCarried ? 1f : 0f, seconds / math.max(fadeSeconds, MIN_SECONDS));
            _tumbleShare = Mathf.MoveTowards(_tumbleShare, isThrown ? 1f : 0f, seconds / math.max(settings.TumbleBlendSeconds, MIN_SECONDS));
            _flailPhase = (_flailPhase + seconds / settings.FlailSeconds) % 1f;

            if (isThrown)
                _tumbleDegrees = (_tumbleDegrees + settings.TumbleDegreesPerSecond * seconds) % FULL_TURN_DEGREES;

            if (IsShown == false)
                _tumbleDegrees = 0f;
        }

        public void PlaceOver(in PoseFrame frame)
        {
            PlaceTrack(frame, frame.Settings.Body.CarriedPose);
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
            _tumbleShare = 0f;
            _tumbleDegrees = 0f;
        }

        /// <remarks>
        /// Вис качается вперёд-назад вокруг шкирки в такт молотящим ногам, кувырок крутит тело через голову вокруг
        /// середины; между ними поворот и точка поворота смешиваются по доле кувырка.
        /// </remarks>
        private void PlaceTrack(in PoseFrame frame, CharacterCarriedPoseSettings settings)
        {
            float swingDegrees = settings.HangSwingDegrees * math.sin(_flailPhase * math.PI2);
            float turnDegrees = math.lerp(swingDegrees, _tumbleDegrees, Blend);
            float pivotHeight = math.lerp(settings.HangPivotHeight, settings.TumblePivotHeight, Blend);
            Quaternion headOverHeels = Quaternion.AngleAxis(turnDegrees, Vector3.right);
            PoseTrackDraftContext context = new PoseTrackDraftContext
            {
                Track = settings.Track,
                FirstPhase = FirstPhase,
                SecondPhase = SecondPhase,
                Blend = Blend,
                Clocks = new PoseCycleTime(MainCycle, SecondaryCycle),
                Frame = frame,
                PoseRotation = frame.RigTransform.rotation * headOverHeels,
                BodyPivot = Vector3.up * pivotHeight,
                BodyWeight = Weight,
                LegsWeight = Weight
            };
            _draft.PlaceOver(context);
        }
    }
}
