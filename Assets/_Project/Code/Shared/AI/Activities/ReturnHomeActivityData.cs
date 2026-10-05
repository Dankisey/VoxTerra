using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Бросает врага и бежит домой, не замечая никого по дороге.</summary>
    /// <remarks>Только у существа с домом — лагерного. Бродячему некуда возвращаться: он остаётся на месте.</remarks>
    [Serializable]
    [InspectorNameForType("Return Home", "Drops the enemy and runs home, ignoring everyone on the way. A creature without a home stays put.")]
    public sealed class ReturnHomeActivityData : MobActivityData
    {
        private const float DEFAULT_SPEED_SHARE = 1f;
        private const float DEFAULT_STOP_DISTANCE = 0.5f;

        [Tooltip("Share of the running speed, from 0 to 1.")]
        [Range(0f, 1f)] [SerializeField] private float _speedShare = DEFAULT_SPEED_SHARE;

        [Tooltip("How close to home counts as being home, in meters.")]
        [Min(0f)] [SerializeField] private float _stopDistance = DEFAULT_STOP_DISTANCE;

        public override bool IgnoresEnemies => true;

        public override void Enter(in MobSituation situation, ref MobDecision decision)
        {
            decision.ForgetTarget();

            if (situation.HasHome)
                decision.GoTo(situation.Home, _speedShare, _stopDistance);
            else
                decision.Stop();
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
        }
    }
}
