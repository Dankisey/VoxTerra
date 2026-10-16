using System;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Targeting
{
    /// <summary>Серверный стрелок целится в тело запомненной цели с ограниченным упреждением.</summary>
    [Serializable]
    public sealed class TrackedProjectileCombatTargetingData : CombatTargetingData
    {
        [Tooltip("Projectile used to estimate travel time; must match the instruction's projectile effect.")]
        [SerializeField] private ProjectileDefinition _projectile;

        [Tooltip("Share of the ballistic flight time to lead the target by. One intercepts constant velocity; half deliberately underleads.")]
        [Range(0f, 1f)] [SerializeField] private float _leadShare = 0.5f;

        [Tooltip("Longest allowed lead, in ticks, also limited by projectile lifetime. 60 ticks are two seconds.")]
        [Min(0)] [SerializeField] private int _maxLeadTicks = 12;

        [Tooltip("Chance that a shot aims at the head box instead of the torso box. Chosen once per shot.")]
        [Range(0f, 1f)] [SerializeField] private float _headAimChance;

        [Tooltip("Largest offset from the middle of the chosen box, as a share of its half width and half height. Zero aims at the middle; one reaches the edge.")]
        [Range(0f, 1f)] [SerializeField] private float _aimOffsetShare;

        public TrackedProjectileCombatTargetingData()
        {
        }

        public TrackedProjectileCombatTargetingData(ProjectileDefinition projectile)
        {
            _projectile = projectile;
        }

        public ProjectileDefinition Projectile => _projectile;
        public float LeadShare => _leadShare;
        public int MaxLeadTicks => _maxLeadTicks;
        public float HeadAimChance => _headAimChance;
        public float AimOffsetShare => _aimOffsetShare;

        public TrackedProjectileCombatTargetingData WithLead(float share, int maximumTicks)
        {
            _leadShare = share;
            _maxLeadTicks = maximumTicks;

            return this;
        }

        public TrackedProjectileCombatTargetingData WithBodyAim(float headChance, float offsetShare)
        {
            _headAimChance = headChance;
            _aimOffsetShare = offsetShare;

            return this;
        }
    }
}
