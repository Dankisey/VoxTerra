using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Держит полосу дистанции для стрельбы, отходит лицом к врагу и сближается обычным ходом.</summary>
    /// <remarks>
    /// Через своих не стреляет (пользователь 2026-10-08): если ко всем точкам на теле врага на линии огня
    /// стоит не-враг, шагает вбок лицом к врагу, прочь от мешающего, и стреляет, когда линия откроется.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Ranged Attack", "Keep a distance band, retreat when the enemy comes close, and shoot a visible enemy.")]
    public sealed class RangedAttackActivityData : MobActivityData
    {
        private const float NEAR_ZERO_DISTANCE_SQUARED = 0.0001f;
        private const float STOP_DISTANCE = 0.5f;

        [Tooltip("Retreat when a visible enemy is closer than this along the ground, in meters.")]
        [Min(0f)] [SerializeField] private float _minimumDistance = 6f;

        [Tooltip("Distance reached when approaching or retreating, inside the firing band.")]
        [Min(0f)] [SerializeField] private float _preferredDistance = 10f;

        [Tooltip("Farthest firing distance along the ground, in meters.")]
        [Min(0f)] [SerializeField] private float _maximumDistance = 16f;

        [Tooltip("Share of walking speed while retreating or stepping aside, facing the enemy.")]
        [Range(0f, 1f)] [SerializeField] private float _retreatSpeedShare = 0.6f;

        [Tooltip("How far to step aside when a friend stands in the line of fire, in meters.")]
        [Min(0f)] [SerializeField] private float _stepAsideDistance = 2f;

        public float MinimumDistance => _minimumDistance;
        public float PreferredDistance => _preferredDistance;
        public float MaximumDistance => _maximumDistance;
        public float RetreatSpeedShare => _retreatSpeedShare;
        public float StepAsideDistance => _stepAsideDistance;
        public override float AttackReach => _maximumDistance;

        public static RangedAttackActivityData Create(float minimumDistance, float preferredDistance, float maximumDistance)
        {
            return new RangedAttackActivityData
            {
                _minimumDistance = minimumDistance,
                _preferredDistance = preferredDistance,
                _maximumDistance = maximumDistance
            };
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
            if (situation.HasTarget == false)
            {
                decision.Stop();

                return;
            }

            float3 away = situation.Position - situation.TargetPosition;
            away.y = 0f;
            float distanceSquared = math.lengthsq(away);
            bool mustRetreat = situation.SeesTarget && distanceSquared < _minimumDistance * _minimumDistance;
            bool mustApproach = distanceSquared > _maximumDistance * _maximumDistance || situation.SeesTarget == false;

            if (mustRetreat)
            {
                decision.LookAt(situation.TargetPosition);
                decision.GoTo(PointAtPreferredDistance(situation, away, distanceSquared), _retreatSpeedShare, STOP_DISTANCE);

                // Уступ может не вместить минимальную дистанцию: конец частичного пути разрешает выстрел.
                // Цель отхода остаётся, иначе остановка снимала бы отметку конца пути и снова запускала отход.
                bool canShootFromHere = situation.IsMoveBlocked && situation.IsDrawingShot == false && situation.IsShotBlocked == false;

                if (canShootFromHere)
                    AttackWhenReady(situation, away, ref decision);

                return;
            }

            if (situation.IsDrawingShot)
            {
                decision.Stop();
                decision.LookAtWhenStopped(situation.TargetPosition);

                return;
            }

            if (mustApproach)
            {
                decision.LookAtWhenStopped(situation.TargetPosition);
                float stopDistance = situation.SeesTarget ? _preferredDistance : STOP_DISTANCE;
                decision.GoTo(situation.TargetPosition, 1f, stopDistance);

                return;
            }

            if (situation.IsShotBlocked)
            {
                decision.LookAt(situation.TargetPosition);
                decision.GoTo(situation.Position + situation.ShotStepAside * _stepAsideDistance, _retreatSpeedShare, STOP_DISTANCE);

                return;
            }

            decision.Stop();
            decision.LookAtWhenStopped(situation.TargetPosition);
            AttackWhenReady(situation, away, ref decision);
        }

        private void AttackWhenReady(in MobSituation situation, float3 away, ref MobDecision decision)
        {
            bool canShoot = situation.CanStartAttack && situation.HasAttackPermission;

            if (canShoot)
                decision.Attack(math.atan2(-away.x, -away.z));
        }

        private float3 PointAtPreferredDistance(in MobSituation situation, float3 away, float distanceSquared)
        {
            float3 direction = distanceSquared > NEAR_ZERO_DISTANCE_SQUARED
                ? away / math.sqrt(distanceSquared)
                : FallbackDirection(situation.NetworkId);
            float3 point = situation.TargetPosition + direction * _preferredDistance;
            point.y = situation.Position.y;

            return point;
        }

        private static float3 FallbackDirection(uint networkId)
        {
            switch (networkId % 4u)
            {
                case 0u: return new float3(1f, 0f, 0f);
                case 1u: return new float3(0f, 0f, 1f);
                case 2u: return new float3(-1f, 0f, 0f);
                default: return new float3(0f, 0f, -1f);
            }
        }
    }
}
