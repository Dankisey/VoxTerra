using System;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Бросает врага и бежит домой, никого не замечая и под защитой; дома полностью лечится.</summary>
    /// <remarks>
    /// Только у существа с домом — лагерного. Бродячему некуда возвращаться: он остаётся на месте.
    /// Защита и лечение — решение пользователя 2026-10-05: иначе уходящего добивали бы в спину.
    /// Защита — обычный статус с неуязвимостью: её проверяет тот же боевой фильтр, что у дыма и рывка.
    /// Лечение — только если вышел из состояния, дойдя: так уходят из возврата лишь по прибытии.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Return Home", "Drops the enemy and runs home shielded, ignoring everyone on the way; at home it heals fully. A creature without a home stays put.")]
    public sealed class ReturnHomeActivityData : MobActivityData
    {
        private const float DEFAULT_SPEED_SHARE = 1f;
        private const float DEFAULT_STOP_DISTANCE = 0.5f;
        private const ushort NO_STATUS = 0;

        [Tooltip("Share of the running speed, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _speedShare = DEFAULT_SPEED_SHARE;

        [Tooltip("How close to home counts as being home, in meters.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

        [Tooltip("Status the creature wears on the way home and drops at home, normally invulnerability. It must be listed in the combat catalog. Empty: the creature can be hit on the way.")]
        [SerializeField] private StatusDefinition _shield;

        public override bool IgnoresEnemies => true;
        public override StatusDefinition UsedStatus => _shield;

        private ushort ShieldId => _shield == null ? NO_STATUS : _shield.Id;

        public static ReturnHomeActivityData Create(StatusDefinition shield)
        {
            return new ReturnHomeActivityData
            {
                _shield = shield
            };
        }

        public override void Enter(in MobSituation situation, ref MobDecision decision)
        {
            decision.ForgetTarget();

            if (situation.HasHome == false)
            {
                decision.Stop();

                return;
            }

            decision.GoTo(situation.Home, _speedShare, _stopDistance);
            decision.ApplyStatus(ShieldId);
        }

        public override void Exit(in MobSituation situation, ref MobDecision decision)
        {
            if (situation.HasHome == false)
                return;

            decision.DispelStatus(ShieldId);

            if (situation.HasArrived)
                decision.HealFully();
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
        }
    }
}
