using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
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
        [Min(0f)] [SerializeField] private float _radius = 3f;
        [Range(1, CombatRuntimeLimits.TARGET_CAPACITY)] [SerializeField] private int _maxTargets = CombatRuntimeLimits.TARGET_CAPACITY;

        public float Radius => _radius;
        public int MaxTargets => _maxTargets;

        public RadialAroundSelfCombatTargetingData()
        {
        }

        public RadialAroundSelfCombatTargetingData(float radius, int maxTargets = CombatRuntimeLimits.TARGET_CAPACITY)
        {
            _radius = radius;
            _maxTargets = maxTargets;
        }
    }

    [Serializable]
    public sealed class TargetsInVolumeCombatTargetingData : CombatTargetingData
    {
        [SerializeField] private CombatHitShapeDefinition _volume;
        [Range(1, CombatRuntimeLimits.TARGET_CAPACITY)] [SerializeField] private int _maxTargets = CombatRuntimeLimits.TARGET_CAPACITY;

        public CombatHitShapeDefinition Volume => _volume;
        public int MaxTargets => _maxTargets;

        public TargetsInVolumeCombatTargetingData()
        {
        }

        public TargetsInVolumeCombatTargetingData(
            CombatHitShapeDefinition volume,
            int maxTargets = CombatRuntimeLimits.TARGET_CAPACITY)
        {
            _volume = volume;
            _maxTargets = maxTargets;
        }
    }
}
