using System;
using _Project.Code.Shared.Inspector;
using UnityEngine;

namespace _Project.Code.Shared.AI.Activities
{
    /// <summary>Бросает врага, к которому не нашло пути, и какое-то время его не замечает.</summary>
    /// <remarks>
    /// Без «не замечать» сдавшееся существо через тик снова видело бы того же игрока на том же уступе и снова бросалось
    /// искать путь — по кругу. Удар этого врага возвращает погоню: ударившего существо замечает всегда.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Give Up", "Drops an enemy it could not reach and stops noticing them for a while. Being hit by them brings the chase back.")]
    public sealed class GiveUpActivityData : MobActivityData
    {
        private const int DEFAULT_IGNORE_TICKS = 450;

        [Tooltip("For how long the creature does not notice that enemy, in ticks. 30 ticks are one second.")]
        [Min(0)] [SerializeField] private int _ignoreTicks = DEFAULT_IGNORE_TICKS;

        public static GiveUpActivityData Create(int ignoreTicks)
        {
            return new GiveUpActivityData
            {
                _ignoreTicks = ignoreTicks
            };
        }

        public override void Enter(in MobSituation situation, ref MobDecision decision)
        {
            if (situation.HasTarget)
                decision.IgnoreTarget(situation.TargetNetworkId, _ignoreTicks);

            decision.ForgetTarget();
            decision.Stop();
        }

        public override void Act(in MobSituation situation, ref MobDecision decision)
        {
        }
    }
}
