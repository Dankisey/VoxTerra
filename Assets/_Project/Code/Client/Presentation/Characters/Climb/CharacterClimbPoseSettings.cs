using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    /// <summary>Дорожка лазания и настройки поиска опор, перехватов и входа в позу.</summary>
    [Serializable]
    public sealed class CharacterClimbPoseSettings
    {
        [SerializeField] private PoseTrack _track;

        [Tooltip("Seconds to blend into the climbing pose after grabbing the wall.")]
        [SerializeField, Min(0.01f)] private float _grabSeconds = 0.08f;

        [Tooltip("Seconds to blend back to the ordinary pose after letting go.")]
        [SerializeField, Min(0.01f)] private float _releaseSeconds = 0.15f;

        [Tooltip("Sideways distance of each hand from the body middle, in meters.")]
        [SerializeField, Min(0f)] private float _handSide = 0.3f;

        [Tooltip("Height of the hands above the shoulders at the middle of their cycle, in meters.")]
        [SerializeField] private float _handRaise = 0.15f;

        [Tooltip("Sideways distance of each foot from the body middle, in meters.")]
        [SerializeField, Min(0f)] private float _footSide = 0.18f;

        [Tooltip("Height of the feet above the body root at the middle of their cycle, in meters.")]
        [SerializeField] private float _footRaise = 0.3f;

        [Tooltip("How far a hand on the wall may be from its shoulder, in meters. The character has no visible arms, so a hand reaches farther than the arm bones: to the next hold or the lip of an overhang.")]
        [SerializeField, Min(0.1f)] private float _handReach = 1.1f;

        [Tooltip("How far the hands and feet stop short of the wall face, in meters.")]
        [SerializeField, Min(0f)] private float _offWall = 0.05f;

        [Tooltip("Path along the wall, in meters, for one hand to grab again. Longer means fewer, bigger moves.")]
        [SerializeField, Min(0.1f)] private float _stride = 1f;

        [Tooltip("Share of the cycle a limb stays planted on the wall; the rest is the quick reach to the next hold.")]
        [SerializeField, Range(0.1f, 0.95f)] private float _plantShare = 0.75f;

        [Tooltip("How far the body lags behind and then surges past its even climb with each pull, in meters.")]
        [SerializeField, Min(0f)] private float _surgeHeight = 0.12f;

        public PoseTrack Track => _track;
        public float GrabSeconds => _grabSeconds;
        public float ReleaseSeconds => _releaseSeconds;
        public float HandSide => _handSide;
        public float HandRaise => _handRaise;
        public float FootSide => _footSide;
        public float FootRaise => _footRaise;
        public float HandReach => _handReach;
        public float OffWall => _offWall;
        public float Stride => _stride;
        public float PlantShare => _plantShare;
        public float SurgeHeight => _surgeHeight;

        public void WithTrackForAuthoring(PoseTrack track)
        {
            _track = track;
        }
    }
}
