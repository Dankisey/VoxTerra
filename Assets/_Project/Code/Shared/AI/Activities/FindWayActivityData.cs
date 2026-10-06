using System;
using _Project.Code.Shared.Inspector;
using _Project.Code.Shared.Randomness;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Ищет, как добраться до врага, к которому нет пути: ходит вокруг него, то и дело пробуя путь заново.</summary>
    /// <remarks>
    /// Пользователь 2026-10-05: игрок на уступе, куда волку не достать, — волк не стоит столбом, а ходит вокруг
    /// и «ищет путь». Шаги поиска по очереди: нечётный — к случайной точке рядом с врагом (путь сам приведёт
    /// к ближайшему достижимому месту, так существо обходит подножие с разных сторон), чётный — снова к самому
    /// врагу: вдруг путь появился. Центр — нынешнее место врага: перепрыгнул на другой уступ — ищет там, а не у старого.
    /// Точки бросаются потоком <see cref="RandomStream.WaySearch"/> от тика входа и номера шага.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Look For A Way", "Walks around an enemy it cannot reach, trying spots near them and the enemy itself in turn.")]
    public sealed class FindWayActivityData : MobActivityData
    {
        private const int DEFAULT_STEP_TICKS = 75;
        private const float DEFAULT_RADIUS = 5f;
        private const float DEFAULT_SPEED_SHARE = 0.6f;
        private const float DEFAULT_STOP_DISTANCE = 1f;
        private const int ROLLS_PER_STEP = 2;
        private const int EVERY_OTHER = 2;

        [Tooltip("How long one try lasts, in ticks. 30 ticks are one second. Tries alternate: a random spot near the enemy, then the enemy itself.")]
        [Min(1)] [SerializeField] private int _stepTicks = DEFAULT_STEP_TICKS;

        [Tooltip("How far from the enemy the random spots can be, in meters, along each side.")]
        [Min(0f)] [SerializeField] private float _radius = DEFAULT_RADIUS;

        [Tooltip("Share of the running speed, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _speedShare = DEFAULT_SPEED_SHARE;

        [Tooltip("How close to a spot counts as being there, in meters.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

        public static FindWayActivityData Create(int stepTicks, float radius)
        {
            return new FindWayActivityData
            {
                _stepTicks = stepTicks,
                _radius = radius
            };
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
            if (situation.HasTarget == false)
            {
                decision.Stop();

                return;
            }

            decision.LookAtWhenStopped(situation.TargetPosition);
            int step = (int)(situation.TicksInState / (uint)_stepTicks);
            bool triesTheEnemy = step % EVERY_OTHER == 0;
            float3 spot = triesTheEnemy ? situation.TargetPosition : SpotNear(situation, step);

            decision.GoTo(spot, _speedShare, _stopDistance);
        }

        private float3 SpotNear(in MobSituation situation, int step)
        {
            RandomKey key = RandomKey.Of(RandomStream.WaySearch, situation.WorldSeed)
                .WithSubject(situation.NetworkId)
                .WithTick(situation.StateEnteredAtTick);
            float offsetX = SignedFraction(key.WithRoll(step * ROLLS_PER_STEP)) * _radius;
            float offsetZ = SignedFraction(key.WithRoll(step * ROLLS_PER_STEP + 1)) * _radius;

            return situation.TargetPosition + new float3(offsetX, 0f, offsetZ);
        }

        /// <summary>Число от −1 до 1.</summary>
        private static float SignedFraction(RandomKey key)
        {
            return DeterministicRandom.Fraction(key) * 2f - 1f;
        }
    }
}
