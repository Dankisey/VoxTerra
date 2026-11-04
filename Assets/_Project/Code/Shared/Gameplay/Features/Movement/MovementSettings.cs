using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    [CreateAssetMenu(fileName = "MovementSettings", menuName = "VoxTerra/Movement Settings")]
    public sealed class MovementSettings : ScriptableObject
    {
        internal const string STANDING_TURN_DEAD_ZONE_DEGREES_FIELD = nameof(_standingTurnDeadZoneDegrees);
        internal const string STANDING_MAX_TURN_DEGREES_PER_TICK_FIELD = nameof(_standingMaxTurnDegreesPerTick);
        internal const string STANDING_TURN_CATCH_UP_SHARE_FIELD = nameof(_standingTurnCatchUpShare);

        [Header("Falling")]
        [Tooltip("Downward acceleration in meters per second squared. Much stronger than real gravity on purpose: a heavy fall makes the jump feel responsive.")]
        [SerializeField] private float _gravity = -25f;

        [Tooltip("Fastest the character may fall, in meters per second. Negative. Without a limit a long fall moves the character more than one block per tick and it drops through the ground.")]
        [SerializeField] private float _maxFallSpeed = -50f;

        [Header("Turning toward movement (monsters)")]
        [Tooltip("How much of the remaining angle is turned away per second by anything that has no look direction and simply faces where it moves. A rate, not degrees: higher turns faster.")]
        [SerializeField, Min(0f)] private float _turnToMovementRate = 20f;

        [Header("Turning toward the look (players standing still)")]
        [Tooltip("How far the look may drift away from the body, in degrees, before the body starts following it. Without a dead zone the body twitches with the mouse and the character shuffles in place.")]
        [SerializeField, Range(0f, 90f)] private float _standingTurnDeadZoneDegrees = 45f;

        [Tooltip("Largest angle the body may turn in one tick, in degrees. Per tick and not per second, because simulation time is counted in ticks.")]
        [SerializeField, Range(1f, 90f)] private float _standingMaxTurnDegreesPerTick = 12f;

        [Tooltip("Once the body falls more than half a turn behind the look, it closes this share of the gap per tick instead of using the limit above. Without it a three turn mouse flick would take three seconds to catch up.")]
        [SerializeField, Range(0f, 1f)] private float _standingTurnCatchUpShare = 0.25f;

        [Header("Running (players)")]
        [Tooltip("Running speed as a multiple of the final walking speed, after every speed modifier.")]
        [SerializeField, Min(1f)] private float _runSpeedShare = 2f;

        [Tooltip("Smallest forward part of the move input that keeps a run going, as a share of a full press. Covers forward diagonals; sideways and backward never run.")]
        [SerializeField, Range(0f, 1f)] private float _runMinForwardShare = 0.5f;

        [Tooltip("Longest time between two presses of forward that starts a run, in seconds. Read by the client input only.")]
        [SerializeField, Min(0.05f)] private float _runDoubleTapSeconds = 0.3f;

        [Header("Knockback")]
        [Tooltip("Share of an external push that survives into the next tick. Ordinary input rewrites horizontal speed every tick, so a push that lasts a single tick moves nobody.")]
        [SerializeField, Range(0f, 1f)] private float _knockbackKeptPerTick = 0.75f;

        [Header("Collisions")]
        [Tooltip("Longest single step of movement, in meters. Must stay below one block, otherwise fast movement skips a whole block and the character falls through the floor.")]
        [SerializeField, Min(0.05f)] private float _maxSubstepDistance = 0.9f;

        [Tooltip("Share of an overlap each of the two characters resolves. Half means an even split: move only one and a player can push the other through a wall.")]
        [SerializeField, Range(0f, 1f)] private float _overlapPushShare = 0.5f;

        [Header("Climbing")]
        [Tooltip("Mantling and wall climbing of players and of species whose paths allow climbing. Empty turns both off.")]
        [SerializeField] private ClimbSettings _climb;

        [Header("Swimming")]
        [Tooltip("Swimming of players and of species that can swim. Empty turns swimming off: deep water is walked along the bottom.")]
        [SerializeField] private SwimSettings _swim;

        [Header("Gliding")]
        [Tooltip("Glider of the player. Empty turns gliding off.")]
        [SerializeField] private GlideSettings _glide;

        [Header("Player Hitbox")]
        [Tooltip("Torso and head boxes of a standing player, matching Torso.vox and Head.vox in the rest pose. In water and on the glider they tip forward around the lying height of the pose.")]
        [SerializeField] private BodyHitbox _playerHitbox = new BodyHitbox(
            new BodyBox(new float3(0f, 1.0625f, 0f), new float3(0.5625f, 0.75f, 0.375f)),
            new BodyBox(new float3(0f, 1.78125f, 0f), new float3(0.75f, 0.6875f, 0.6875f))
        );

        public float Gravity => _gravity;

        public float MaxFallSpeed => _maxFallSpeed;

        public float TurnToMovementRate => _turnToMovementRate;

        public float StandingTurnDeadZoneDegrees => _standingTurnDeadZoneDegrees;

        public float StandingMaxTurnDegreesPerTick => _standingMaxTurnDegreesPerTick;

        public float StandingTurnCatchUpShare => _standingTurnCatchUpShare;

        public float RunSpeedShare => _runSpeedShare;

        public float RunMinForwardShare => _runMinForwardShare;

        public float RunDoubleTapSeconds => _runDoubleTapSeconds;

        public float KnockbackKeptPerTick => _knockbackKeptPerTick;

        public float MaxSubstepDistance => _maxSubstepDistance;

        public float OverlapPushShare => _overlapPushShare;

        public ClimbSettings Climb => _climb;

        public SwimSettings Swim => _swim;

        public GlideSettings Glide => _glide;

        public BodyHitbox PlayerHitbox => _playerHitbox;

        public void ApplyClimbForAuthoring(ClimbSettings climb)
        {
            _climb = climb;
        }

        public void ApplySwimForAuthoring(SwimSettings swim)
        {
            _swim = swim;
        }

        public void ApplyGlideForAuthoring(GlideSettings glide)
        {
            _glide = glide;
        }
    }
}
