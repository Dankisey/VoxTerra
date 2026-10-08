using _Project.Code.Shared.Combat;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <remarks>
    /// Одни на всех персонажей; то, что у них разное, лежит в компонентах. Сервер и клиент
    /// обязаны читать одинаковые числа, иначе предсказание постоянно корректируется.
    /// </remarks>
    [CreateAssetMenu(fileName = "MovementSettings", menuName = "CubePG/Movement Settings")]
    public sealed class MovementSettings : ScriptableObject
    {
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
            new BodyBox(new float3(0f, 0.875f, 0f), new float3(0.5625f, 0.75f, 0.375f)),
            new BodyBox(new float3(0f, 1.59375f, 0f), new float3(0.75f, 0.6875f, 0.6875f))
        );

        public float Gravity => _gravity;

        public float MaxFallSpeed => _maxFallSpeed;

        public float TurnToMovementRate => _turnToMovementRate;

        public float StandingTurnDeadZoneDegrees => _standingTurnDeadZoneDegrees;

        public float StandingMaxTurnDegreesPerTick => _standingMaxTurnDegreesPerTick;

        public float StandingTurnCatchUpShare => _standingTurnCatchUpShare;

        public float KnockbackKeptPerTick => _knockbackKeptPerTick;

        public float MaxSubstepDistance => _maxSubstepDistance;

        public float OverlapPushShare => _overlapPushShare;

        /// <summary>Лазание игрока и способных к нему мобов; <c>null</c> — лазания нет.</summary>
        public ClimbSettings Climb => _climb;

        /// <summary>Плавание; <c>null</c> — плавания нет.</summary>
        public SwimSettings Swim => _swim;

        /// <summary>Планер игрока; <c>null</c> — планера нет.</summary>
        public GlideSettings Glide => _glide;

        public BodyHitbox PlayerHitbox => _playerHitbox;

        /// <summary>Подключает числа лазания. Только для авторинга и тестов.</summary>
        public void ApplyClimbForAuthoring(ClimbSettings climb)
        {
            _climb = climb;
        }

        /// <summary>Подключает числа плавания. Только для авторинга и тестов.</summary>
        public void ApplySwimForAuthoring(SwimSettings swim)
        {
            _swim = swim;
        }

        /// <summary>Подключает числа планера. Только для авторинга и тестов.</summary>
        public void ApplyGlideForAuthoring(GlideSettings glide)
        {
            _glide = glide;
        }
    }
}
