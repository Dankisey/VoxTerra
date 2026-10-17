using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <remarks>Дистанция для таблицы атак вида — по земле, как и полоса стрельбы.</remarks>
    [Serializable]
    [InspectorNameForType("Ranged Attack", "Keep a distance band, run away when the enemy comes close, and shoot a visible enemy.")]
    public sealed class RangedAttackActivityData : MobActivityData
    {
        private const float NEAR_ZERO_DISTANCE_SQUARED = 0.0001f;
        private const float STOP_DISTANCE = 0.5f;

        [Tooltip("Run away when a visible enemy is closer than this along the ground, in meters.")]
        [Min(0f)] [SerializeField] private float _minimumDistance = 6f;

        [Tooltip("When a visible enemy is closer than this along the ground, it has caught up: stop running, back off facing it and shoot. In meters.")]
        [Min(0f)] [SerializeField] private float _cornerDistance = 2f;

        [Tooltip("Distance reached when approaching or moving away, inside the firing band.")]
        [Min(0f)] [SerializeField] private float _preferredDistance = 10f;

        [Tooltip("Farthest firing distance along the ground, in meters.")]
        [Min(0f)] [SerializeField] private float _maximumDistance = 16f;

        [Tooltip("Share of the full speed while running away, back to the enemy.")]
        [Range(0f, 1f)] [SerializeField] private float _fleeSpeedShare = 1f;

        [Tooltip("Share of the full speed while backing off facing the enemy: with the bow drawn or when caught up, like a player moving with a charged bow.")]
        [Range(0f, 1f)] [SerializeField] private float _backOffSpeedShare = 0.5f;

        [Tooltip("Share of the full speed while stepping aside facing the enemy.")]
        [Range(0f, 1f)] [SerializeField] private float _stepAsideSpeedShare = 0.6f;

        [Tooltip("How far to step aside when a friend stands in the line of fire, in meters.")]
        [Min(0f)] [SerializeField] private float _stepAsideDistance = 2f;

        public float MinimumDistance => _minimumDistance;
        public float CornerDistance => _cornerDistance;
        public float PreferredDistance => _preferredDistance;
        public float MaximumDistance => _maximumDistance;
        public float FleeSpeedShare => _fleeSpeedShare;
        public float BackOffSpeedShare => _backOffSpeedShare;
        public float StepAsideSpeedShare => _stepAsideSpeedShare;
        public float StepAsideDistance => _stepAsideDistance;

        public static RangedAttackActivityData Create(float minimumDistance, float preferredDistance, float maximumDistance)
        {
            return new RangedAttackActivityData
            {
                _minimumDistance = minimumDistance,
                _preferredDistance = preferredDistance,
                _maximumDistance = maximumDistance
            };
        }

        public RangedAttackActivityData WithCornerDistance(float distance)
        {
            _cornerDistance = distance;

            return this;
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
            bool isEnemyClose = situation.SeesTarget && distanceSquared < _minimumDistance * _minimumDistance;
            bool isCornered = situation.SeesTarget && distanceSquared < _cornerDistance * _cornerDistance;
            bool mustBackOff = isEnemyClose && (situation.IsDrawingShot || isCornered);
            bool mustApproach = distanceSquared > _maximumDistance * _maximumDistance || situation.SeesTarget == false;

            if (mustBackOff)
            {
                decision.LookAt(situation.TargetPosition);
                decision.GoTo(PointAtPreferredDistance(situation, away, distanceSquared), _backOffSpeedShare, STOP_DISTANCE);
                bool canShootBack = situation.IsDrawingShot == false && situation.IsShotBlocked == false;

                if (canShootBack)
                    AttackWhenReady(situation, away, ref decision);

                return;
            }

            if (isEnemyClose)
            {
                Flee(situation, away, distanceSquared, ref decision);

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
                decision.GoTo(situation.Position + situation.ShotStepAside * _stepAsideDistance, _stepAsideSpeedShare, STOP_DISTANCE);

                return;
            }

            decision.Stop();
            decision.LookAtWhenStopped(situation.TargetPosition);
            AttackWhenReady(situation, away, ref decision);
        }

        private void Flee(in MobSituation situation, float3 away, float distanceSquared, ref MobDecision decision)
        {
            decision.GoTo(PointAtPreferredDistance(situation, away, distanceSquared), _fleeSpeedShare, STOP_DISTANCE);

            // Уступ может не вместить минимальную дистанцию: конец частичного пути разрешает выстрел.
            // Цель бегства остаётся, иначе остановка снимала бы отметку конца пути и снова запускала бегство.
            bool canShootFromHere = situation.IsMoveBlocked && situation.IsShotBlocked == false;

            if (canShootFromHere == false)
            {
                decision.LookAtWhenStopped(situation.TargetPosition);

                return;
            }

            decision.LookAt(situation.TargetPosition);
            AttackWhenReady(situation, away, ref decision);
        }

        private void AttackWhenReady(in MobSituation situation, float3 away, ref MobDecision decision)
        {
            bool canShoot = situation.CanStartAttack && situation.HasAttackPermission;
            float distance = math.length(away);

            if (canShoot && MobAttackChooser.TryChoose(situation, distance, out int index))
                decision.Attack(math.atan2(-away.x, -away.z), index);
        }

        private float3 PointAtPreferredDistance(in MobSituation situation, float3 away, float distanceSquared)
        {
            float3 direction = distanceSquared > NEAR_ZERO_DISTANCE_SQUARED
                ? away / math.sqrt(distanceSquared)
                : EnemySideFinder.FixedDirectionOf(situation.NetworkId);
            float3 point = situation.TargetPosition + direction * _preferredDistance;
            point.y = situation.Position.y;

            return point;
        }

    }
}
