using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    [Serializable]
    public sealed class CharacterFallPoseSettings
    {
        [Tooltip("Pose in the air with its sway cycle. Empty leaves the body in its jump pose.")]
        [SerializeField] private PoseTrack _track;

        [Header("Fade")]
        [Tooltip("Rising speed at which the pose starts to blend in, in m/s: about the jump speed, so the arms go up through the whole rise and the pose is full at the top.")]
        [SerializeField, Min(0.1f)] private float _fullRiseSpeed = 9f;

        [Tooltip("Shortest time to blend into the pose, in seconds. Walking off a ledge reaches the full pose this fast.")]
        [SerializeField, Min(0.01f)] private float _enterSeconds = 0.15f;

        [Tooltip("Time to blend back to the ordinary pose after landing, in seconds.")]
        [SerializeField, Min(0.01f)] private float _exitSeconds = 0.1f;

        [Tooltip("Time for a strike or shot in the air to take the arms and torso from the pose, in seconds. The legs keep it.")]
        [SerializeField, Min(0.01f)] private float _actionBlendSeconds = 0.15f;

        [Header("Placement")]
        [Tooltip("Height above the feet origin the body leans around, in meters: about the hips.")]
        [SerializeField, Min(0f)] private float _bodyPivotHeight = 0.5f;

        [Tooltip("Time of one sway of the arms and torso, in seconds.")]
        [SerializeField, Min(0.1f)] private float _swaySeconds = 0.8f;

        public PoseTrack Track => _track;
        public float FullRiseSpeed => _fullRiseSpeed;
        public float EnterSeconds => _enterSeconds;
        public float ExitSeconds => _exitSeconds;
        public float ActionBlendSeconds => _actionBlendSeconds;
        public float BodyPivotHeight => _bodyPivotHeight;
        public float SwaySeconds => _swaySeconds;
    }
}
