using System;
using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>
    /// Настройки виртуального прицела в боевом режиме. Эти числа влияют на направление
    /// серверных атак, поэтому клиент получает их от сервера вместе с combat-контентом.
    /// </summary>
    [Serializable]
    public struct CombatAimParams
    {
        [InspectorName("Minimum distance")]
        [Tooltip("Ближняя граница расстояния боевой камеры.")]
        [Min(0f)] public float MinZoom;

        [InspectorName("Maximum distance")]
        [Tooltip("Дальняя граница расстояния боевой камеры.")]
        [Min(0f)] public float MaxZoom;

        [Tooltip("Сдвиг камеры в сторону плеча относительно персонажа.")]
        public Vector3 ShoulderOffset;

        [Tooltip("Точка, вокруг которой боевая камера вращается, относительно ступней персонажа.")]
        public Vector3 PivotOffset;

        [Tooltip("Минимальный зазор между боевой камерой и воксельным блоком.")]
        [Min(0f)] public float CollisionMargin;

        public static CombatAimParams Default => new CombatAimParams
        {
            MinZoom = 2f,
            MaxZoom = 6f,
            ShoulderOffset = new Vector3(0.75f, 0.24f, 0f),
            PivotOffset = new Vector3(0f, 1.48f, 0f),
            CollisionMargin = 0.1f
        };
    }

    /// <summary>Один атомарный эффект не содержит поведения: его исполняет общая система.</summary>
    [Serializable]
    public abstract class CombatEffectData
    {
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

    [Serializable]
    public sealed class DamageCombatEffectData : CombatEffectData
    {
        [Min(0f)] [SerializeField] private float _amount;
        [SerializeField] private ushort _damageTypeId;

        public float Amount => _amount;
        public ushort DamageTypeId => _damageTypeId;

        public DamageCombatEffectData()
        {
        }

        public DamageCombatEffectData(float amount, ushort damageTypeId)
        {
            _amount = amount;
            _damageTypeId = damageTypeId;
        }
    }

    [Serializable]
    public sealed class HealCombatEffectData : CombatEffectData
    {
        [Min(0f)] [SerializeField] private float _amount;

        public float Amount => _amount;

        public HealCombatEffectData()
        {
        }

        public HealCombatEffectData(float amount)
        {
            _amount = amount;
        }
    }

    [Serializable]
    public sealed class ApplyStatusCombatEffectData : CombatEffectData
    {
        [SerializeField] private ushort _statusId;
        [Min(0f)] [SerializeField] private float _potency = 1f;

        public ushort StatusId => _statusId;
        public float Potency => _potency;

        public ApplyStatusCombatEffectData()
        {
        }

        public ApplyStatusCombatEffectData(ushort statusId, float potency = 1f)
        {
            _statusId = statusId;
            _potency = potency;
        }
    }

    [Serializable]
    public sealed class ModifyStatCombatEffectData : CombatEffectData
    {
        [SerializeField] private ushort _statId;
        [SerializeField] private float _add;
        [SerializeField] private float _multiply = 1f;
        [Min(0)] [SerializeField] private int _durationTicks;
        [SerializeField] private bool _removeOnDeath = true;

        public ushort StatId => _statId;
        public float Add => _add;
        public float Multiply => _multiply;
        public int DurationTicks => _durationTicks;
        public bool RemoveOnDeath => _removeOnDeath;

        public ModifyStatCombatEffectData()
        {
        }

        public ModifyStatCombatEffectData(
            ushort statId,
            float add,
            float multiply,
            int durationTicks,
            bool removeOnDeath = true)
        {
            _statId = statId;
            _add = add;
            _multiply = multiply;
            _durationTicks = durationTicks;
            _removeOnDeath = removeOnDeath;
        }
    }

    [Serializable]
    public sealed class SpawnProjectileCombatEffectData : CombatEffectData
    {
        [SerializeField] private ushort _projectileId;

        public ushort ProjectileId => _projectileId;

        public SpawnProjectileCombatEffectData()
        {
        }

        public SpawnProjectileCombatEffectData(ushort projectileId)
        {
            _projectileId = projectileId;
        }
    }

    [Serializable]
    public sealed class KnockbackCombatEffectData : CombatEffectData
    {
        [Min(0f)] [SerializeField] private float _force;

        public float Force => _force;

        public KnockbackCombatEffectData()
        {
        }

        public KnockbackCombatEffectData(float force)
        {
            _force = force;
        }
    }

    [Serializable]
    public sealed class StaggerCombatEffectData : CombatEffectData
    {
        [Min(0)] [SerializeField] private int _durationTicks;

        public int DurationTicks => _durationTicks;

        public StaggerCombatEffectData()
        {
        }

        public StaggerCombatEffectData(int durationTicks)
        {
            _durationTicks = durationTicks;
        }
    }

    /// <summary>Вампиризм — не мгновенный эффект, а окно: он ловит урон, нанесённый позже.</summary>
    /// <remarks>
    /// Иначе залп из десяти стрел не лечил бы вообще: снаряды попадают через несколько тиков
    /// после применения способности, и эффект, живущий один тик, к этому моменту исчез бы.
    /// </remarks>
    [Serializable]
    public sealed class LifestealCombatEffectData : CombatEffectData
    {
        private const int DEFAULT_DURATION_TICKS = 90;

        [Range(0f, 1f)] [SerializeField] private float _fraction;
        [Min(1)] [SerializeField] private int _durationTicks = DEFAULT_DURATION_TICKS;

        public float Fraction => _fraction;
        public int DurationTicks => _durationTicks;

        public LifestealCombatEffectData()
        {
        }

        public LifestealCombatEffectData(float fraction, int durationTicks = DEFAULT_DURATION_TICKS)
        {
            _fraction = fraction;
            _durationTicks = durationTicks;
        }
    }

    [Serializable]
    public sealed class ResourceChangeCombatEffectData : CombatEffectData
    {
        [SerializeField] private float _amount;

        public float Amount => _amount;

        public ResourceChangeCombatEffectData()
        {
        }

        public ResourceChangeCombatEffectData(float amount)
        {
            _amount = amount;
        }
    }

    [Serializable]
    public sealed class DispelStatusCombatEffectData : CombatEffectData
    {
        [SerializeField] private ushort _statusId;

        public ushort StatusId => _statusId;

        public DispelStatusCombatEffectData()
        {
        }

        public DispelStatusCombatEffectData(ushort statusId)
        {
            _statusId = statusId;
        }
    }

    /// <summary>Одна игровая способность: targeting и эффекты редактируются как managed references.</summary>
    [Serializable]
    public sealed class AbilityDefinition
    {
        private const int DEFAULT_WINDUP_TICKS = 3;
        private const int DEFAULT_ACTIVE_TICKS = 1;
        private const int DEFAULT_RECOVERY_TICKS = 6;

        [SerializeField] private ushort _id;
        [SerializeField] private ushort _animationId;
        [Min(0)] [SerializeField] private int _cooldownTicks;
        [Min(0f)] [SerializeField] private float _resourceCost;
        [Min(0)] [SerializeField] private int _windupTicks = DEFAULT_WINDUP_TICKS;
        [Min(0)] [SerializeField] private int _activeTicks = DEFAULT_ACTIVE_TICKS;
        [Min(0)] [SerializeField] private int _recoveryTicks = DEFAULT_RECOVERY_TICKS;
        [SerializeReference, ReferencePicker] private CombatTargetingData _targeting;
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        public ushort Id => _id;
        public ushort AnimationId => _animationId;
        public int CooldownTicks => _cooldownTicks;
        public float ResourceCost => _resourceCost;
        public int WindupTicks => _windupTicks;
        public int ActiveTicks => _activeTicks;
        public int RecoveryTicks => _recoveryTicks;
        public CombatTargetingData Targeting => _targeting;
        public IReadOnlyList<CombatEffectData> Effects => _effects;

        public AbilityDefinition()
        {
        }

        public AbilityDefinition(ushort id, ushort animationId, CombatTargetingData targeting, params CombatEffectData[] effects)
            : this(id, animationId, 0, 0f, targeting, effects)
        {
        }

        public AbilityDefinition(
            ushort id,
            ushort animationId,
            int cooldownTicks,
            float resourceCost,
            CombatTargetingData targeting,
            params CombatEffectData[] effects)
            : this(
                id,
                animationId,
                cooldownTicks,
                resourceCost,
                DEFAULT_WINDUP_TICKS,
                DEFAULT_ACTIVE_TICKS,
                DEFAULT_RECOVERY_TICKS,
                targeting,
                effects)
        {
        }

        public AbilityDefinition(
            ushort id,
            ushort animationId,
            int cooldownTicks,
            float resourceCost,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            CombatTargetingData targeting,
            params CombatEffectData[] effects)
        {
            _id = id;
            _animationId = animationId;
            _cooldownTicks = cooldownTicks;
            _resourceCost = resourceCost;
            _windupTicks = windupTicks;
            _activeTicks = activeTicks;
            _recoveryTicks = recoveryTicks;
            _targeting = targeting;
            _effects = new List<CombatEffectData>(effects);
        }
    }

    /// <summary>Правила хранения одинакового статуса.</summary>
    public enum StatusStackPolicy : byte
    {
        RefreshDuration,
        AddStack,
        ReplaceStronger
    }

    public enum StatusStackScope : byte
    {
        Global,
        PerSource
    }

    /// <summary>Описание периодического или временного статуса.</summary>
    [Serializable]
    public sealed class StatusDefinition
    {
        [SerializeField] private ushort _id;
        [SerializeField] private ushort _animationId;
        [Min(0)] [SerializeField] private int _durationTicks;
        [Min(1)] [SerializeField] private int _maxStacks = 1;
        [SerializeField] private StatusStackPolicy _stackPolicy;
        [SerializeField] private StatusStackScope _stackScope;
        [SerializeField] private bool _removeOnDeath;
        [Min(1)] [SerializeField] private int _maximumSourceInstances = 1;
        [Min(1)] [SerializeField] private int _periodTicks = 1;
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _periodicEffects = new List<CombatEffectData>();

        public ushort Id => _id;
        public ushort AnimationId => _animationId;
        public int DurationTicks => _durationTicks;
        public int MaxStacks => _maxStacks;
        public StatusStackPolicy StackPolicy => _stackPolicy;
        public StatusStackScope StackScope => _stackScope;
        public bool RemoveOnDeath => _removeOnDeath;
        public int MaximumSourceInstances => _maximumSourceInstances;
        public int PeriodTicks => _periodTicks;
        public IReadOnlyList<CombatEffectData> PeriodicEffects => _periodicEffects;

        public StatusDefinition()
        {
        }

        public StatusDefinition(ushort id, ushort animationId, int durationTicks, int periodTicks, params CombatEffectData[] periodicEffects)
            : this(
                id,
                animationId,
                durationTicks,
                periodTicks,
                1,
                StatusStackPolicy.RefreshDuration,
                StatusStackScope.Global,
                true,
                1,
                periodicEffects)
        {
        }

        public StatusDefinition(
            ushort id,
            ushort animationId,
            int durationTicks,
            int periodTicks,
            int maxStacks,
            StatusStackPolicy stackPolicy,
            StatusStackScope stackScope,
            bool removeOnDeath,
            int maximumSourceInstances,
            params CombatEffectData[] periodicEffects)
        {
            _id = id;
            _animationId = animationId;
            _durationTicks = durationTicks;
            _maxStacks = maxStacks;
            _stackPolicy = stackPolicy;
            _stackScope = stackScope;
            _removeOnDeath = removeOnDeath;
            _maximumSourceInstances = maximumSourceInstances;
            _periodTicks = periodTicks;
            _periodicEffects = new List<CombatEffectData>(periodicEffects);
        }
    }

    public enum CombatStatKind : byte
    {
        None,
        Health,
        Stamina,
        AbilityResource,
        MoveSpeed
    }

    [Serializable]
    public sealed class StatDefinition
    {
        [SerializeField] private ushort _id;
        [SerializeField] private CombatStatKind _kind;
        [SerializeField] private float _baseValue;

        public ushort Id => _id;
        public CombatStatKind Kind => _kind;
        public float BaseValue => _baseValue;

        public StatDefinition()
        {
        }

        public StatDefinition(ushort id, float baseValue)
            : this(id, CombatStatKind.None, baseValue)
        {
        }

        public StatDefinition(ushort id, CombatStatKind kind, float baseValue)
        {
            _id = id;
            _kind = kind;
            _baseValue = baseValue;
        }
    }

    [Serializable]
    public sealed class DamageTypeDefinition
    {
        [SerializeField] private ushort _id;

        public ushort Id => _id;

        public DamageTypeDefinition()
        {
        }

        public DamageTypeDefinition(ushort id)
        {
            _id = id;
        }
    }

    [Serializable]
    public sealed class CombatAnimationDefinition
    {
        [SerializeField] private ushort _id;

        public ushort Id => _id;

        public CombatAnimationDefinition()
        {
        }

        public CombatAnimationDefinition(ushort id)
        {
            _id = id;
        }
    }

    /// <summary>Фазы базового действия оружия. Все длительности хранятся в тиках.</summary>
    [Serializable]
    public sealed class CombatActionTiming
    {
        [SerializeField] private ushort _animationId;
        [Min(0)] [SerializeField] private int _windupTicks;
        [Min(0)] [SerializeField] private int _activeTicks;
        [Min(0)] [SerializeField] private int _recoveryTicks;

        /// <remarks>
        /// Сколько тиков персонаж держит финальную позу удара. Это <b>часть действия</b>,
        /// а не пауза после него: пока фиксация идёт, продолжить связку можно только
        /// в её последних <see cref="ContinueWindowTicks"/> тиках. Разница между этими
        /// двумя числами и есть та обязательная пауза, ради которой поза вообще видна
        /// при спаме.
        /// </remarks>
        [Min(0)] [SerializeField] private int _finishTicks;

        /// <remarks>
        /// Окно продолжения связки, отсчитанное <b>от конца фиксации</b>. Больше самой
        /// фиксации быть не может: иначе следующий удар начинался бы раньше, чем персонаж
        /// вообще пришёл в финальную позу.
        /// </remarks>
        [Min(0)] [SerializeField] private int _continueWindowTicks;
        [SerializeField] private CombatHitShapeDefinition _hitShape;
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        public ushort AnimationId => _animationId;
        public int WindupTicks => _windupTicks;
        public int ActiveTicks => _activeTicks;
        public int RecoveryTicks => _recoveryTicks;

        /// <summary>Сколько тиков держится финальная поза удара.</summary>
        public int FinishTicks => _finishTicks;

        /// <summary>Сколько последних тиков фиксации принимают продолжение связки.</summary>
        public int ContinueWindowTicks => _continueWindowTicks;

        public CombatHitShapeDefinition HitShape => _hitShape;
        public IReadOnlyList<CombatEffectData> Effects => _effects;

        public CombatActionTiming()
        {
        }

        /// <remarks>
        /// Короткие конструкторы открывают окно продолжения на всю фиксацию: они нужны там,
        /// где правило окна не проверяется вовсе, — в тестах остальных полей.
        /// </remarks>
        public CombatActionTiming(
            ushort animationId,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            params CombatEffectData[] effects)
            : this(animationId, windupTicks, activeTicks, recoveryTicks, finishTicks, finishTicks, null, effects)
        {
        }

        public CombatActionTiming(
            ushort animationId,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            CombatHitShapeDefinition hitShape,
            params CombatEffectData[] effects)
            : this(animationId, windupTicks, activeTicks, recoveryTicks, finishTicks, finishTicks, hitShape, effects)
        {
        }

        public CombatActionTiming(
            ushort animationId,
            int windupTicks,
            int activeTicks,
            int recoveryTicks,
            int finishTicks,
            int continueWindowTicks,
            CombatHitShapeDefinition hitShape,
            params CombatEffectData[] effects)
        {
            _animationId = animationId;
            _windupTicks = windupTicks;
            _activeTicks = activeTicks;
            _recoveryTicks = recoveryTicks;
            _finishTicks = finishTicks;
            _continueWindowTicks = continueWindowTicks;
            _hitShape = hitShape;
            _effects = new List<CombatEffectData>(effects);
        }
    }

    /// <summary>Авторская форма удара в локальных координатах исполнителя.</summary>
    [Serializable]
    public sealed class CombatHitShapeDefinition
    {
        [SerializeField] private CombatHitShapeType _type;
        [SerializeField] private Vector3 _localPosition;
        [Min(0f)] [SerializeField] private float _radius;
        [Min(0f)] [SerializeField] private float _height;
        [Range(0f, 180f)] [SerializeField] private float _halfAngleDegrees;
        [SerializeField] private byte _zoneIndex;
        [Min(0f)] [SerializeField] private float _damageMultiplier = 1f;

        public CombatHitShapeType Type => _type;
        public Vector3 LocalPosition => _localPosition;
        public float Radius => _radius;
        public float Height => _height;
        public float HalfAngleDegrees => _halfAngleDegrees;
        public byte ZoneIndex => _zoneIndex;
        public float DamageMultiplier => _damageMultiplier;

        public CombatHitShapeDefinition()
        {
        }

        public CombatHitShapeDefinition(
            CombatHitShapeType type,
            Vector3 localPosition,
            float radius,
            float height,
            float halfAngleDegrees,
            byte zoneIndex,
            float damageMultiplier)
        {
            _type = type;
            _localPosition = localPosition;
            _radius = radius;
            _height = height;
            _halfAngleDegrees = halfAngleDegrees;
            _zoneIndex = zoneIndex;
            _damageMultiplier = damageMultiplier;
        }

        public CombatHitShape ToWorld(Unity.Mathematics.float3 origin, float yaw)
        {
            Unity.Mathematics.float3 local = new Unity.Mathematics.float3(_localPosition.x, _localPosition.y, _localPosition.z);
            Unity.Mathematics.float3 position = origin + Unity.Mathematics.math.mul(Unity.Mathematics.quaternion.RotateY(yaw), local);

            return new CombatHitShape(
                _type,
                position,
                yaw,
                _radius,
                _height,
                Unity.Mathematics.math.radians(_halfAngleDegrees),
                _zoneIndex,
                _damageMultiplier);
        }
    }

    [Serializable]
    public sealed class WeaponDefinition
    {
        [SerializeField] private ushort _id;
        [SerializeField] private List<CombatActionTiming> _actions = new List<CombatActionTiming>();
        [SerializeField] private BowDefinition _bow;

        public ushort Id => _id;
        public IReadOnlyList<CombatActionTiming> Actions => _actions;
        public BowDefinition Bow => _bow;

        public WeaponDefinition()
        {
        }

        public WeaponDefinition(ushort id, params CombatActionTiming[] actions)
        {
            _id = id;
            _actions = new List<CombatActionTiming>(actions);
        }

        public WeaponDefinition(ushort id, BowDefinition bow)
        {
            _id = id;
            _bow = bow;
        }
    }

    /// <summary>Все авторитетные числа лука: от старта натяжения до выпуска стрелы.</summary>
    [Serializable]
    public sealed class BowDefinition
    {
        [Min(0)] [SerializeField] private int _minDrawTicks;
        [Min(0)] [SerializeField] private int _maxDrawTicks;
        [Range(0f, 1f)] [SerializeField] private float _movementMultiplier = 0.5f;
        [Min(0f)] [SerializeField] private float _minSpeed;
        [Min(0f)] [SerializeField] private float _maxSpeed;
        [Min(0f)] [SerializeField] private float _minDamageMultiplier = 0.5f;
        [Min(0f)] [SerializeField] private float _maxDamageMultiplier = 1f;
        [Min(0)] [SerializeField] private int _releaseTicks;
        [Min(0)] [SerializeField] private int _recoveryTicks;
        [SerializeField] private ushort _projectileId;

        /// <remarks>
        /// Анимация натяжения. Отображение берёт по ней позу лука так же, как удар берёт свою
        /// по анимации действия: номер живёт в общем каталоге, а сама поза — в клиентском.
        /// У лука анимация одна на все четыре фазы, потому что натяжение, удержание, выпуск
        /// и отход — это одно непрерывное движение рук, а не четыре разных.
        /// </remarks>
        [SerializeField] private ushort _animationId;

        public int MinDrawTicks => _minDrawTicks;
        public int MaxDrawTicks => _maxDrawTicks;
        public float MovementMultiplier => _movementMultiplier;
        public float MinSpeed => _minSpeed;
        public float MaxSpeed => _maxSpeed;
        public float MinDamageMultiplier => _minDamageMultiplier;
        public float MaxDamageMultiplier => _maxDamageMultiplier;
        public int ReleaseTicks => _releaseTicks;
        public int RecoveryTicks => _recoveryTicks;
        public ushort ProjectileId => _projectileId;

        /// <summary>Номер анимации, по которой отображение находит позу натяжения.</summary>
        public ushort AnimationId => _animationId;

        public BowDefinition()
        {
        }

        public BowDefinition(
            int minDrawTicks,
            int maxDrawTicks,
            float movementMultiplier,
            float minSpeed,
            float maxSpeed,
            float minDamageMultiplier,
            float maxDamageMultiplier,
            int releaseTicks,
            int recoveryTicks,
            ushort projectileId,
            ushort animationId = 0)
        {
            _minDrawTicks = minDrawTicks;
            _maxDrawTicks = maxDrawTicks;
            _movementMultiplier = movementMultiplier;
            _minSpeed = minSpeed;
            _maxSpeed = maxSpeed;
            _minDamageMultiplier = minDamageMultiplier;
            _maxDamageMultiplier = maxDamageMultiplier;
            _releaseTicks = releaseTicks;
            _recoveryTicks = recoveryTicks;
            _projectileId = projectileId;
            _animationId = animationId;
        }
    }

    [Serializable]
    public sealed class ProjectileDefinition
    {
        [SerializeField] private ushort _id;
        [SerializeField] private ushort _impactAnimationId;
        [Min(0f)] [SerializeField] private float _speed;
        [SerializeField] private float _gravity;
        [Min(0f)] [SerializeField] private float _radius;
        [Min(0)] [SerializeField] private int _lifetimeTicks;
        [Min(0f)] [SerializeField] private float _maxSubstep;
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _impactEffects = new List<CombatEffectData>();

        public ushort Id => _id;
        public ushort ImpactAnimationId => _impactAnimationId;
        public float Speed => _speed;
        public float Gravity => _gravity;
        public float Radius => _radius;
        public int LifetimeTicks => _lifetimeTicks;
        public float MaxSubstep => _maxSubstep;
        public IReadOnlyList<CombatEffectData> ImpactEffects => _impactEffects;

        public ProjectileDefinition()
        {
        }

        public ProjectileDefinition(ushort id, ushort impactAnimationId, float speed, float gravity, float radius, params CombatEffectData[] impactEffects)
            : this(id, impactAnimationId, speed, gravity, radius, 90, 0.5f, impactEffects)
        {
        }

        public ProjectileDefinition(
            ushort id,
            ushort impactAnimationId,
            float speed,
            float gravity,
            float radius,
            int lifetimeTicks,
            float maxSubstep,
            params CombatEffectData[] impactEffects)
        {
            _id = id;
            _impactAnimationId = impactAnimationId;
            _speed = speed;
            _gravity = gravity;
            _radius = radius;
            _lifetimeTicks = lifetimeTicks;
            _maxSubstep = maxSubstep;
            _impactEffects = new List<CombatEffectData>(impactEffects);
        }
    }
}
