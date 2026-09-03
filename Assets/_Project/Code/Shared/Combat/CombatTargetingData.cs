using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Кого способность считает своей целью.</summary>
    /// <remarks>
    /// Отношение выводится из команды: одинаковый <c>TeamId</c> — союзник, разный — враг.
    /// Сущность без команды союзником не бывает, поэтому моб для игрока всегда враг.
    /// Отдельное поле нужно потому, что раньше выбор целей отношения не знал вовсе и брал
    /// всех подряд, кроме себя, — с таким выбором лечащая или усиливающая способность
    /// раздавала бы бафф противнику.
    /// </remarks>
    public enum CombatTargetSide : byte
    {
        Enemies,
        Allies,
        Everyone
    }

    /// <summary>Куда универсальная система направляет эффект способности.</summary>
    [Serializable]
    public abstract class CombatTargetingData
    {
    }

    [Serializable]
    public sealed class SelfCombatTargetingData : CombatTargetingData
    {
    }

    [Serializable]
    public sealed class AimPointCombatTargetingData : CombatTargetingData
    {
        [Tooltip("How far along the aim ray the point may land, in meters.")]
        [Min(0f)] [SerializeField] private float _maxDistance = 8f;

        public float MaxDistance => _maxDistance;

        public AimPointCombatTargetingData()
        {
        }

        public AimPointCombatTargetingData(float maxDistance)
        {
            _maxDistance = maxDistance;
        }
    }

    [Serializable]
    public sealed class DirectionCombatTargetingData : CombatTargetingData
    {
        [Tooltip("How far ahead of the caster the point sits, in meters.")]
        [Min(0f)] [SerializeField] private float _distance = 4f;

        public float Distance => _distance;

        public DirectionCombatTargetingData()
        {
        }

        public DirectionCombatTargetingData(float distance)
        {
            _distance = distance;
        }
    }

    [Serializable]
    public sealed class PointFromAimCombatTargetingData : CombatTargetingData
    {
        [Tooltip("How far along the aim ray the point may land, in meters, before it stops at the first solid block.")]
        [Min(0f)] [SerializeField] private float _maxDistance = 8f;

        public float MaxDistance => _maxDistance;

        public PointFromAimCombatTargetingData()
        {
        }

        public PointFromAimCombatTargetingData(float maxDistance)
        {
            _maxDistance = maxDistance;
        }
    }

    [Serializable]
    public sealed class RadialAroundSelfCombatTargetingData : CombatTargetingData
    {
        [Tooltip("Radius around the caster that is swept for targets, in meters.")]
        [Min(0f)] [SerializeField] private float _radius = 3f;

        [Tooltip("How many targets are taken at most. The nearest ones are taken first, and equal distances are broken by network id, so the pick repeats on a replay.")]
        [Range(1, CombatRuntimeLimits.TARGET_CAPACITY)] [SerializeField] private int _maxTargets = CombatRuntimeLimits.TARGET_CAPACITY;

        [Tooltip("Who counts as a target: enemies, allies of the caster, or everyone.")]
        [SerializeField] private CombatTargetSide _side;

        [Tooltip("Whether the caster is a target as well. A rally buffs the one who shouted; a shockwave does not.")]
        [SerializeField] private bool _includesSelf;

        public float Radius => _radius;
        public int MaxTargets => _maxTargets;
        public CombatTargetSide Side => _side;
        public bool IncludesSelf => _includesSelf;

        public RadialAroundSelfCombatTargetingData()
        {
        }

        public RadialAroundSelfCombatTargetingData(
            float radius,
            int maxTargets = CombatRuntimeLimits.TARGET_CAPACITY,
            CombatTargetSide side = CombatTargetSide.Enemies,
            bool includesSelf = false)
        {
            _radius = radius;
            _maxTargets = maxTargets;
            _side = side;
            _includesSelf = includesSelf;
        }
    }

    [Serializable]
    public sealed class TargetsInVolumeCombatTargetingData : CombatTargetingData
    {
        [Tooltip("Volume that is swept for targets, placed relative to the caster.")]
        [SerializeField] private CombatHitShapeDefinition _volume;

        [Tooltip("How many targets are taken at most. The nearest ones are taken first, and equal distances are broken by network id, so the pick repeats on a replay.")]
        [Range(1, CombatRuntimeLimits.TARGET_CAPACITY)] [SerializeField] private int _maxTargets = CombatRuntimeLimits.TARGET_CAPACITY;

        [Tooltip("Who counts as a target: enemies, allies of the caster, or everyone.")]
        [SerializeField] private CombatTargetSide _side;

        [Tooltip("Whether the caster is a target as well.")]
        [SerializeField] private bool _includesSelf;

        public CombatHitShapeDefinition Volume => _volume;
        public int MaxTargets => _maxTargets;
        public CombatTargetSide Side => _side;
        public bool IncludesSelf => _includesSelf;

        public TargetsInVolumeCombatTargetingData()
        {
        }

        public TargetsInVolumeCombatTargetingData(
            CombatHitShapeDefinition volume,
            int maxTargets = CombatRuntimeLimits.TARGET_CAPACITY,
            CombatTargetSide side = CombatTargetSide.Enemies,
            bool includesSelf = false)
        {
            _volume = volume;
            _maxTargets = maxTargets;
            _side = side;
            _includesSelf = includesSelf;
        }
    }
}
