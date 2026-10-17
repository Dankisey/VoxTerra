using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Пружина пуза: насколько оно отстаёт от вертикального хода таза и как долго качается после.</summary>
    /// <remarks>Действует только на арматуре с костью пуза; у остальных существ слой молчит.</remarks>
    [Serializable]
    public sealed class BellyAnimationSettings
    {
        [Tooltip("How many times a second the belly swings up and down after the hips push it.")]
        [SerializeField, Range(0.5f, 10f)] private float _swingsPerSecond = 3f;

        [Tooltip("How quickly the swinging dies down. Zero swings forever, one stops without overshoot.")]
        [SerializeField, Range(0f, 1f)] private float _damping = 0.2f;

        [Tooltip("Furthest the belly may lag above or below its rest place, in meters at the natural character size.")]
        [SerializeField, Min(0f)] private float _maxOffset = 0.06f;

        [Tooltip("A jump of the hips longer than this in one frame is a teleport: the belly stops swinging instead of flying after it, in meters.")]
        [SerializeField, Min(0.1f)] private float _teleportDistance = 1f;

        public float SwingsPerSecond => _swingsPerSecond;
        public float Damping => _damping;
        public float MaxOffset => _maxOffset;
        public float TeleportDistance => _teleportDistance;
    }
}
