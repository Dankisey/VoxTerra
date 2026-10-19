using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <remarks>
    /// Бьёт только того, кого видит сейчас: удар по памяти о месте — это удар по воздуху или сквозь стену.
    /// Чем бить, задаёт таблица атак вида (<c>MobSpeciesDefinition.Attacks</c>), здесь — только когда.
    /// Дистанция для таблицы — между ступнями в пространстве. Смотрит на врага, в замахе со строкой упреждения —
    /// со сдвигом <c>StrikeLead</c>, туда, где враг будет к удару.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Attack", "Uses an attack of its kind that fits the distance to the enemy; otherwise steps closer.")]
    public sealed class AttackActivityData : MobActivityData
    {
        private const float DEFAULT_STOP_DISTANCE = 1.2f;
        private const float CLOSE_IN_SPEED_SHARE = 1f;

        [Tooltip("How close it steps to an enemy that is out of reach of every attack, in meters. Keep it shorter than the shortest reach.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

        public static AttackActivityData Create(float stopDistance)
        {
            return new AttackActivityData
            {
                _stopDistance = stopDistance
            };
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
            if (situation.HasTarget == false)
            {
                decision.Stop();

                return;
            }

            bool runsAlongCourse = situation.ChaseSpeedShare > 0f && math.lengthsq(situation.ChaseCourse) > 0f;

            if (runsAlongCourse)
            {
                // Рывок не доворачивает и не ищет обход: курс замер в замахе, и шаг вбок от него спасает.
                decision.RunStraight(situation.Position, situation.ChaseCourse, situation.ChaseSpeedShare);

                return;
            }

            if (situation.ChaseSpeedShare > 0f)
            {
                // Идёт за врагом не глядя на него: курс крутит само действие, а скорость не режется разворотом.
                decision.LookAt(situation.TargetPosition);
                decision.GoTo(situation.TargetPosition, situation.ChaseSpeedShare, _stopDistance);

                return;
            }

            decision.LookAtWhenStopped(situation.TargetPosition + situation.StrikeLead);
            float3 towardsTarget = situation.TargetPosition - situation.Position;
            float distance = math.length(towardsTarget);
            bool isInReach = distance <= situation.AttackReach;
            bool canStrike = isInReach && situation.SeesTarget && situation.CanStartAttack && situation.HasAttackPermission;

            if (canStrike && MobAttackChooser.TryChoose(situation, distance, out int index))
            {
                decision.Stop();
                decision.Attack(math.atan2(towardsTarget.x, towardsTarget.z), index);

                return;
            }

            // Готовой строки на эту дистанцию нет — остальные на откате: подходит ближе, к атакам покороче.
            bool hasReadyAttack = MobAttackChooser.HasReadyFitting(situation, distance);
            bool closesIn = isInReach == false || (situation.IsActing == false && hasReadyAttack == false);

            if (closesIn)
                decision.GoTo(situation.TargetPosition, CLOSE_IN_SPEED_SHARE, _stopDistance);
        }
    }
}
