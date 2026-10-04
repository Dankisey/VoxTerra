using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Как плывёт четвероногое: нос над водой, лапы ходят вперёд-назад почти на одной высоте и отгибаются против хода.</summary>
    [Serializable]
    public sealed class CreatureSwimSettings
    {
        [Tooltip("Time to blend into the swimming pose, in seconds.")]
        [SerializeField, Min(0.01f)] private float _enterSeconds = 0.2f;

        [Tooltip("Time to blend back to walking, in seconds.")]
        [SerializeField, Min(0.01f)] private float _exitSeconds = 0.25f;

        [Tooltip("How far the body tilts nose up while swimming, in degrees: the head stays above water.")]
        [SerializeField, Range(0f, 45f)] private float _noseUpDegrees = 12f;

        [Tooltip("Seconds of one paddle cycle at full swimming speed.")]
        [SerializeField, Min(0.1f)] private float _paddleSeconds = 0.7f;

        [Tooltip("Seconds of one slow paddle cycle while staying in place.")]
        [SerializeField, Min(0.1f)] private float _idlePaddleSeconds = 1.3f;

        [Tooltip("Speed at which the paddling is fastest, in m/s.")]
        [SerializeField, Min(0.1f)] private float _fullPaddleSpeed = 4f;

        [Tooltip("How far ahead of their rest place the front paws paddle, in meters: in front of the chest.")]
        [SerializeField, Min(0f)] private float _frontForward = 0.22f;

        [Tooltip("How far ahead of their rest place the hind paws paddle, in meters.")]
        [SerializeField, Min(0f)] private float _hindForward = 0.1f;

        [Tooltip("How far a front paw reaches forward and back in its circle, in meters.")]
        [SerializeField, Min(0f)] private float _frontReach = 0.25f;

        [Tooltip("How high a front paw lifts in its circle, in meters.")]
        [SerializeField, Min(0f)] private float _frontLift = 0.04f;

        [Tooltip("How far a hind paw pushes back, in meters.")]
        [SerializeField, Min(0f)] private float _hindKick = 0.25f;

        [Tooltip("How high a hind paw lifts while it comes forward again, in meters.")]
        [SerializeField, Min(0f)] private float _hindLift = 0.04f;

        [Tooltip("How far the paws point down in water, in degrees: on land they point forward.")]
        [SerializeField, Range(0f, 90f)] private float _pawDownDegrees = 60f;

        [Tooltip("How far a paw bends against its motion, in degrees: going forward it trails back, pushing back it trails forward.")]
        [SerializeField, Range(0f, 80f)] private float _pawBendDegrees = 35f;

        [Tooltip("How far the body bobs up and down on the water, in meters. Only the look.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.03f;

        [Tooltip("Seconds of one bob up and down.")]
        [SerializeField, Min(0.1f)] private float _bobSeconds = 1.8f;

        [Tooltip("Share of the full paddle a creature keeps while staying in place.")]
        [SerializeField, Range(0f, 1f)] private float _idlePaddleShare = 0.75f;

        public float EnterSeconds => _enterSeconds;
        public float ExitSeconds => _exitSeconds;
        public float NoseUpDegrees => _noseUpDegrees;
        public float PaddleSeconds => _paddleSeconds;
        public float IdlePaddleSeconds => _idlePaddleSeconds;
        public float FullPaddleSpeed => _fullPaddleSpeed;
        public float FrontForward => _frontForward;
        public float HindForward => _hindForward;
        public float BobHeight => _bobHeight;
        public float BobSeconds => _bobSeconds;
        public float FrontReach => _frontReach;
        public float FrontLift => _frontLift;
        public float HindKick => _hindKick;
        public float HindLift => _hindLift;
        public float IdlePaddleShare => _idlePaddleShare;
        public float PawBendDegrees => _pawBendDegrees;
        public float PawDownDegrees => _pawDownDegrees;
    }
}
