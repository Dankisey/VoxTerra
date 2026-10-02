using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Числа позы лазания и подтягивания: прижатое к стене тело и переставляемые по пути кисти и стопы.</summary>
    [Serializable]
    public sealed class CharacterClimbPoseSettings
    {
        [Tooltip("Seconds to blend into the climbing pose after grabbing the wall.")]
        [SerializeField, Min(0.01f)] private float _grabSeconds = 0.08f;

        [Tooltip("Seconds to blend back to the ordinary pose after letting go.")]
        [SerializeField, Min(0.01f)] private float _releaseSeconds = 0.15f;

        [Tooltip("How far the hips move from the feet toward the wall, in meters. The body hugs the wall.")]
        [SerializeField] private float _hipsToWall = 0.12f;

        [Tooltip("Forward lean of the torso into the wall, in degrees.")]
        [SerializeField] private float _leanDegrees = 6f;

        [Tooltip("Sideways distance of each hand from the body middle, in meters.")]
        [SerializeField, Min(0f)] private float _handSide = 0.28f;

        [Tooltip("Height of the hands above the shoulders at the middle of their cycle, in meters.")]
        [SerializeField] private float _handRaise = 0.3f;

        [Tooltip("Sideways distance of each foot from the body middle, in meters.")]
        [SerializeField, Min(0f)] private float _footSide = 0.16f;

        [Tooltip("Height of the feet above the body root at the middle of their cycle, in meters.")]
        [SerializeField] private float _footRaise = 0.3f;

        [Tooltip("How far the hands and feet stop short of the wall face, in meters.")]
        [SerializeField, Min(0f)] private float _offWall = 0.05f;

        [Tooltip("Path along the wall, in meters, for one hand to grab again. Every limb stays put on the wall for most of it.")]
        [SerializeField, Min(0.1f)] private float _stride = 0.6f;

        [Tooltip("Share of the cycle a limb stays planted on the wall; the rest is the quick reach to the next hold.")]
        [SerializeField, Range(0.1f, 0.95f)] private float _plantShare = 0.7f;

        [Tooltip("Sideways distance of each hand on the ledge while pulling up, in meters.")]
        [SerializeField, Min(0f)] private float _mantleHandSide = 0.3f;

        [Tooltip("How far past the edge the hands rest on top of the ledge, in meters.")]
        [SerializeField, Min(0f)] private float _mantleHandOverEdge = 0.1f;

        [Tooltip("Forward lean of the torso while pulling up over the edge, in degrees.")]
        [SerializeField] private float _mantleLeanDegrees = 18f;

        public float GrabSeconds => _grabSeconds;
        public float ReleaseSeconds => _releaseSeconds;
        public float HipsToWall => _hipsToWall;
        public float LeanDegrees => _leanDegrees;
        public float HandSide => _handSide;
        public float HandRaise => _handRaise;
        public float FootSide => _footSide;
        public float FootRaise => _footRaise;
        public float OffWall => _offWall;
        public float Stride => _stride;
        public float PlantShare => _plantShare;
        public float MantleHandSide => _mantleHandSide;
        public float MantleHandOverEdge => _mantleHandOverEdge;
        public float MantleLeanDegrees => _mantleLeanDegrees;
    }
}
