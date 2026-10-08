using System;
using _Project.Code.Shared.Inspector;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Бьёт врага своей атакой, когда тот в досягаемости и действие свободно; иначе подходит ближе.</summary>
    /// <remarks>
    /// Бьёт только того, кого видит сейчас: удар по памяти о месте — это удар по воздуху или сквозь стену.
    /// Чем бить, задаёт вид (<c>MobSpeciesDefinition.Attack</c>), здесь — только когда.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Attack", "Uses the attack of its kind when the enemy is in reach; otherwise steps closer.")]
    public sealed class AttackActivityData : MobActivityData
    {
        private const float DEFAULT_REACH = 1.8f;
        private const float DEFAULT_STOP_DISTANCE = 1.2f;
        private const float CLOSE_IN_SPEED_SHARE = 1f;

        [Tooltip("How close the enemy has to be for the attack to start, in meters between the feet.")]
        [Min(0.1f)] [SerializeField] private float _reach = DEFAULT_REACH;

        [Tooltip("How close it steps to an enemy that is out of reach, in meters. Keep it shorter than the reach.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

        /// <summary>Дистанция начала атаки между ступнями; тот же порог читает действие и совместимость стаи.</summary>
        public float Reach => _reach;

        public override float AttackReach => _reach;

        public static AttackActivityData Create(float reach, float stopDistance)
        {
            return new AttackActivityData
            {
                _reach = reach,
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

            decision.LookAtWhenStopped(situation.TargetPosition);
            float3 towardsTarget = situation.TargetPosition - situation.Position;
            bool isInReach = math.lengthsq(towardsTarget) <= _reach * _reach;
            bool canStrike = isInReach && situation.SeesTarget && situation.CanStartAttack && situation.HasAttackPermission;

            if (canStrike)
            {
                decision.Stop();
                decision.Attack(math.atan2(towardsTarget.x, towardsTarget.z));

                return;
            }

            if (isInReach == false)
                decision.GoTo(situation.TargetPosition, CLOSE_IN_SPEED_SHARE, _stopDistance);
        }
    }
}
