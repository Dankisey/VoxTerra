using System;
using _Project.Code.Shared.Inspector;
using _Project.Code.Shared.Randomness;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Идёт шагом к случайной точке рядом с домом, а без дома — рядом с собой.</summary>
    /// <remarks>
    /// Точка выбирается один раз при входе, бросками потока <see cref="RandomStream.Patrol"/> от тика входа:
    /// тот же моб в тот же тик того же мира идёт туда же. Точка в квадрате, а не в круге — без синуса,
    /// для брожения разница не видна. Недостижимую точку путь заменит ближайшей достижимой.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Wander", "Walks to a random spot near home, or near itself when it has no home.")]
    public sealed class WanderActivityData : MobActivityData
    {
        private const float DEFAULT_RADIUS = 8f;
        private const float DEFAULT_SPEED_SHARE = 0.4f;
        private const float DEFAULT_STOP_DISTANCE = 0.5f;
        private const int ROLL_X = 0;
        private const int ROLL_Z = 1;

        [Tooltip("How far from home (or from itself) the spot can be, in meters, along each side.")]
        [Min(0f)] [SerializeField] private float _radius = DEFAULT_RADIUS;

        [Tooltip("Share of the running speed it walks with, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _speedShare = DEFAULT_SPEED_SHARE;

        [Tooltip("How close to the spot counts as being there, in meters.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

        public static WanderActivityData Create(float radius, float speedShare)
        {
            return new WanderActivityData
            {
                _radius = radius,
                _speedShare = speedShare
            };
        }

        public override void Enter(in MobSituation situation, ref MobDecision decision)
        {
            float3 center = situation.HasHome ? situation.Home : situation.Position;
            RandomKey key = RandomKey.Of(RandomStream.Patrol, situation.WorldSeed)
                .WithSubject(situation.NetworkId)
                .WithTick(situation.Tick);
            float offsetX = SignedFraction(key.WithRoll(ROLL_X)) * _radius;
            float offsetZ = SignedFraction(key.WithRoll(ROLL_Z)) * _radius;
            float3 spot = center + new float3(offsetX, 0f, offsetZ);

            decision.GoTo(spot, _speedShare, _stopDistance);
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
        }

        /// <summary>Число от −1 до 1.</summary>
        private static float SignedFraction(RandomKey key)
        {
            return DeterministicRandom.Fraction(key) * 2f - 1f;
        }
    }
}
