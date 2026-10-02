using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Числа лазания и подтягивания игрока. Сервер и клиент читают один ассет.</summary>
    /// <remarks>Стамина общая с рывком: её запас и восстановление задаёт определение рывка.</remarks>
    [CreateAssetMenu(fileName = "ClimbSettings", menuName = "CubePG/Climb Settings")]
    public sealed class ClimbSettings : ScriptableObject
    {
        [Header("Mantle")]
        [Tooltip("Highest ledge the player pulls up onto, in meters above the feet. A jump alone reaches about 1.6 m.")]
        [SerializeField, Min(0f)] private float _mantleMaxHeight = 2f;

        [Tooltip("Ticks the pull up takes from grabbing the edge to standing on it.")]
        [SerializeField, Min(1)] private int _mantleTicks = 10;

        [Tooltip("Share of the pull up spent rising; the rest moves the body forward onto the ledge.")]
        [SerializeField, Range(0.1f, 0.9f)] private float _mantleRiseShare = 0.6f;

        [Header("Wall climbing")]
        [Tooltip("Speed up and down the wall, in m/s.")]
        [SerializeField, Min(0.1f)] private float _climbUpSpeed = 2f;

        [Tooltip("Speed sideways along the wall, in m/s.")]
        [SerializeField, Min(0.1f)] private float _climbSideSpeed = 1.5f;

        [Tooltip("Stamina spent per tick while moving on the wall.")]
        [SerializeField, Min(0f)] private float _staminaPerMovingTick = 0.75f;

        [Tooltip("Stamina spent per tick while hanging still on the wall.")]
        [SerializeField, Min(0f)] private float _staminaPerHoldingTick = 0.25f;

        [Header("Leap off the wall")]
        [Tooltip("Stamina a leap off the wall costs.")]
        [SerializeField, Min(0f)] private float _leapStaminaCost = 20f;

        [Tooltip("Speed away from the wall a leap gives, in m/s.")]
        [SerializeField, Min(0f)] private float _leapAwaySpeed = 5f;

        [Tooltip("Upward speed a leap gives, in m/s.")]
        [SerializeField, Min(0f)] private float _leapUpSpeed = 6f;

        [Tooltip("Ticks after a leap during which the player cannot grab a wall again.")]
        [SerializeField, Min(0)] private int _leapGrabBlockTicks = 10;

        public float MantleMaxHeight => _mantleMaxHeight;
        public int MantleTicks => _mantleTicks;
        public float MantleRiseShare => _mantleRiseShare;
        public float ClimbUpSpeed => _climbUpSpeed;
        public float ClimbSideSpeed => _climbSideSpeed;
        public float StaminaPerMovingTick => _staminaPerMovingTick;
        public float StaminaPerHoldingTick => _staminaPerHoldingTick;
        public float LeapStaminaCost => _leapStaminaCost;
        public float LeapAwaySpeed => _leapAwaySpeed;
        public float LeapUpSpeed => _leapUpSpeed;
        public int LeapGrabBlockTicks => _leapGrabBlockTicks;
    }
}
