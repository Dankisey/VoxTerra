using System;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Кого способность считает своей целью.</summary>
    /// <remarks>
    /// Одинаковый <c>TeamId</c> — союзник, разный — враг; сущность без команды союзником не бывает.
    /// Без стороны лечащая или усиливающая способность раздавала бы бафф противнику.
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

        public AimPointCombatTargetingData()
        {
        }

        public AimPointCombatTargetingData(float maxDistance)
        {
            _maxDistance = maxDistance;
        }

        public float MaxDistance => _maxDistance;
    }

    [Serializable]
    public sealed class DirectionCombatTargetingData : CombatTargetingData
    {
        [Tooltip("How far ahead of the caster the point sits, in meters.")]
        [Min(0f)] [SerializeField] private float _distance = 4f;

        public DirectionCombatTargetingData()
        {
        }

        public DirectionCombatTargetingData(float distance)
        {
            _distance = distance;
        }

        public float Distance => _distance;
    }

    [Serializable]
    public sealed class PointFromAimCombatTargetingData : CombatTargetingData
    {
        [Tooltip("How far along the aim ray the point may land, in meters, before it stops at the first solid block.")]
        [Min(0f)] [SerializeField] private float _maxDistance = 8f;

        public PointFromAimCombatTargetingData()
        {
        }

        public PointFromAimCombatTargetingData(float maxDistance)
        {
            _maxDistance = maxDistance;
        }

        public float MaxDistance => _maxDistance;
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

        public RadialAroundSelfCombatTargetingData()
        {
        }

        public RadialAroundSelfCombatTargetingData(
            float radius,
            int maxTargets = CombatRuntimeLimits.TARGET_CAPACITY,
            CombatTargetSide side = CombatTargetSide.Enemies,
            bool includesSelf = false
        )
        {
            _radius = radius;
            _maxTargets = maxTargets;
            _side = side;
            _includesSelf = includesSelf;
        }

        public float Radius => _radius;
        public int MaxTargets => _maxTargets;
        public CombatTargetSide Side => _side;
        public bool IncludesSelf => _includesSelf;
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

        public TargetsInVolumeCombatTargetingData()
        {
        }

        public TargetsInVolumeCombatTargetingData(
            CombatHitShapeDefinition volume,
            int maxTargets = CombatRuntimeLimits.TARGET_CAPACITY,
            CombatTargetSide side = CombatTargetSide.Enemies,
            bool includesSelf = false
        )
        {
            _volume = volume;
            _maxTargets = maxTargets;
            _side = side;
            _includesSelf = includesSelf;
        }

        public CombatHitShapeDefinition Volume => _volume;
        public int MaxTargets => _maxTargets;
        public CombatTargetSide Side => _side;
        public bool IncludesSelf => _includesSelf;
    }

    /// <summary>Все, кого задел объём удара, там, где их видел атакующий в тик этого шага удара.</summary>
    /// <remarks>
    /// Отдельный способ, а не <see cref="TargetsInVolumeCombatTargetingData"/>, потому что удар судится
    /// лаг-компенсацией строго: повторный или слишком старый шаг отбрасывается целиком, цель без кадра
    /// истории на тик шага не задета, неуязвимость берётся на тот же тик. Стороны и лимита у удара нет:
    /// кого можно ранить, решают фильтры урона. Так бьёт катана.
    /// </remarks>
    [Serializable]
    public sealed class StrikeVolumeCombatTargetingData : CombatTargetingData
    {
        [Tooltip("Volume the strike sweeps, placed relative to the attacker. Its reach must match how far the weapon actually travels: shorter and the blade passes through the target, longer and thin air deals damage.")]
        [SerializeField] private CombatHitShapeDefinition _volume;

        public StrikeVolumeCombatTargetingData()
        {
        }

        public StrikeVolumeCombatTargetingData(CombatHitShapeDefinition volume)
        {
            _volume = volume;
        }

        public CombatHitShapeDefinition Volume => _volume;
    }

    /// <summary>Одна цель — тот, кто стоял под перекрестием в тик старта.</summary>
    /// <remarks>
    /// Без цели такая способность не стартует вовсе: промах мимо цели не тратит заряд.
    /// Цель называет клиент лучом из своей камеры, сервер её проверяет — разбор в <c>.claude/decisions.md</c>.
    /// </remarks>
    [Serializable]
    public sealed class AimedTargetCombatTargetingData : CombatTargetingData
    {
        [Tooltip("How far from the caster the target under the crosshair may stand, in meters.")]
        [Min(0f)] [SerializeField] private float _maxDistance = 12f;

        [Tooltip("Who counts as a target: enemies, allies of the caster, or everyone.")]
        [SerializeField] private CombatTargetSide _side;

        public AimedTargetCombatTargetingData()
        {
        }

        public AimedTargetCombatTargetingData(float maxDistance, CombatTargetSide side = CombatTargetSide.Enemies)
        {
            _maxDistance = maxDistance;
            _side = side;
        }

        public float MaxDistance => _maxDistance;
        public CombatTargetSide Side => _side;
    }
}
