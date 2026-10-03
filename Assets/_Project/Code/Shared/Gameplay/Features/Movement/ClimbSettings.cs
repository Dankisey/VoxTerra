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

        [Tooltip("Highest the ledge may be above the feet for a climber to pull up onto it, in meters. Lower than a pull up from a jump: the climber keeps climbing until the edge is at the hands, never higher, or the hands would grab the air above the wall.")]
        [SerializeField, Min(0f)] private float _climbTopMantleHeight = 1.6f;

        [Tooltip("Ticks the pull up takes from grabbing the edge to standing on it, for a ledge up to neck height.")]
        [SerializeField, Min(1)] private int _mantleTicks = 12;

        [Tooltip("Height of the ledge above the feet, in meters, above which the pull up slows down: roughly the neck.")]
        [SerializeField, Min(0f)] private float _highMantleHeight = 1.5f;

        [Tooltip("Ticks the pull up takes onto the highest ledge. Between neck height and the highest ledge the time grows evenly.")]
        [SerializeField, Min(1)] private int _highMantleTicks = 20;

        [Tooltip("Share of the pull up spent rising; the rest moves the body forward onto the ledge.")]
        [SerializeField, Range(0.1f, 0.9f)] private float _mantleRiseShare = 0.6f;

        [Header("Wall climbing")]
        [Tooltip("Speed up and down the wall, in m/s.")]
        [SerializeField, Min(0.1f)] private float _climbUpSpeed = 2f;

        [Tooltip("Speed sideways along the wall, in m/s.")]
        [SerializeField, Min(0.1f)] private float _climbSideSpeed = 1.5f;

        [Tooltip("Stamina spent per tick while moving on the wall.")]
        [SerializeField, Min(0f)] private float _staminaPerMovingTick = 0.75f;

        [Tooltip("Stamina spent per tick while hanging still on the wall. Zero: hanging is free.")]
        [SerializeField, Min(0f)] private float _staminaPerHoldingTick;

        [Header("Corners and overhangs")]
        [Tooltip("How close a wall at the side must be, in meters, for the body to start turning toward the inner corner. At contact it faces the diagonal.")]
        [SerializeField, Min(0.05f)] private float _cornerReach = 0.8f;

        [Tooltip("Ticks of held movement climbing past a one block overhang takes. Slower than climbing: the body hangs back under the lip. Letting go stops it, the opposite direction takes it back.")]
        [SerializeField, Min(1)] private int _overhangTicks = 18;

        [Tooltip("How far above the bottom of a one block overhang the body is placed in front of it, in meters.")]
        [SerializeField, Min(0.05f)] private float _overhangLift = 0.5f;

        [Tooltip("Share of the move past a one block overhang spent gathering under it against the wall before swinging out. Arms are too short to hold the lip from below, so the body stays on the wall and then lunges.")]
        [SerializeField, Range(0f, 0.8f)] private float _overhangGatherShare = 0.4f;

        [Tooltip("Share of the swing past an overhang, after gathering, spent going out from the wall; the rest goes up. Small means a quick lunge.")]
        [SerializeField, Range(0.1f, 0.9f)] private float _overhangOutShare = 0.4f;

        [Tooltip("Ticks of pushing up under an overhang deeper than a block for the body to tilt from the wall to flat; flat, it falls. Letting go holds the tilt, pushing down swings it back.")]
        [SerializeField, Min(1)] private int _slipTicks = 20;

        [Tooltip("How far out from the wall the body swings under a deep overhang before it falls, in meters.")]
        [SerializeField, Min(0f)] private float _slipDistance = 0.6f;

        [Tooltip("Ticks after slipping off during which the player cannot grab a wall again.")]
        [SerializeField, Min(0)] private int _slipGrabBlockTicks = 15;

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
        public float ClimbTopMantleHeight => _climbTopMantleHeight;
        public int MantleTicks => _mantleTicks;
        public float HighMantleHeight => _highMantleHeight;
        public int HighMantleTicks => _highMantleTicks;
        public float MantleRiseShare => _mantleRiseShare;
        public float ClimbUpSpeed => _climbUpSpeed;
        public float ClimbSideSpeed => _climbSideSpeed;
        public float StaminaPerMovingTick => _staminaPerMovingTick;
        public float StaminaPerHoldingTick => _staminaPerHoldingTick;
        public float CornerReach => _cornerReach;
        public int OverhangTicks => _overhangTicks;
        public float OverhangLift => _overhangLift;
        public float OverhangGatherShare => _overhangGatherShare;
        public float OverhangOutShare => _overhangOutShare;
        public int SlipTicks => _slipTicks;
        public float SlipDistance => _slipDistance;
        public int SlipGrabBlockTicks => _slipGrabBlockTicks;
        public float LeapStaminaCost => _leapStaminaCost;
        public float LeapAwaySpeed => _leapAwaySpeed;
        public float LeapUpSpeed => _leapUpSpeed;
        public int LeapGrabBlockTicks => _leapGrabBlockTicks;
    }
}
