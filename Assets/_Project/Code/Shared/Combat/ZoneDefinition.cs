using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Зона, стоящая в мире и повторяющая свои эффекты по кругу.</summary>
    /// <remarks>
    /// Ближе всего к снаряду: та же авторитетная сущность на сервере, тот же счёт жизни
    /// в тиках, — но без движения и с повторяющимся применением. Отдельным видом определения,
    /// а не полем снаряда с нулевой скоростью: у стоящей зоны нет ни траектории, ни подшагов,
    /// ни попадания в первую же цель, а есть период и своя сторона выбора целей.
    ///
    /// <b>Период считается тиками от рождения зоны</b>, а не «раз в столько-то секунд»:
    /// иначе одна и та же ловушка при переигрывании тикала бы в разных тиках.
    /// </remarks>
    [CreateAssetMenu(fileName = "Zone", menuName = "CubePG/Combat/Zone")]
    public sealed class ZoneDefinition : CombatDefinition
    {
        private const int DEFAULT_LIFETIME_TICKS = 300;
        private const int DEFAULT_PERIOD_TICKS = 15;
        private const int MIN_PERIOD_TICKS = 1;
        private const float DEFAULT_RADIUS = 2f;
        private const float DEFAULT_HEIGHT = 2f;
        private const bool FIRES_ON_SPAWN_BY_DEFAULT = true;
        private const bool AFFECTS_OWNER_BY_DEFAULT = false;

        [Tooltip("Radius of the zone in meters.")]
        [Min(0f)] [SerializeField] private float _radius = DEFAULT_RADIUS;

        [Tooltip("Height of the zone in meters, measured up from the point it was placed at.")]
        [Min(0f)] [SerializeField] private float _height = DEFAULT_HEIGHT;

        [Tooltip("How long the zone stands before it disappears, in ticks.")]
        [Min(1)] [SerializeField] private int _lifetimeTicks = DEFAULT_LIFETIME_TICKS;

        [Tooltip("How often the zone fires its effects, in ticks.")]
        [Min(1)] [SerializeField] private int _periodTicks = DEFAULT_PERIOD_TICKS;

        [Tooltip("Whether the zone fires the moment it appears. A trap does; a lingering cloud usually waits out its first period.")]
        [SerializeField] private bool _firesOnSpawn = FIRES_ON_SPAWN_BY_DEFAULT;

        [Tooltip("Who the zone affects: enemies of whoever placed it, allies, or everyone.")]
        [SerializeField] private CombatTargetSide _side;

        [Tooltip("Whether the one who placed the zone is affected by it as well.")]
        [SerializeField] private bool _affectsOwner;

        [Tooltip("How many targets one tick of the zone takes at most. The nearest ones come first.")]
        [Range(1, CombatRuntimeLimits.TARGET_CAPACITY)] [SerializeField] private int _maxTargets = CombatRuntimeLimits.TARGET_CAPACITY;

        [Tooltip("What the zone does to everything it caught, on every one of its periods.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _effects = new List<CombatEffectData>();

        public float Radius => _radius;
        public float Height => _height;
        public int LifetimeTicks => _lifetimeTicks;
        public int PeriodTicks => _periodTicks < MIN_PERIOD_TICKS ? DEFAULT_PERIOD_TICKS : _periodTicks;
        public bool FiresOnSpawn => _firesOnSpawn;
        public CombatTargetSide Side => _side;
        public bool AffectsOwner => _affectsOwner;
        public int MaxTargets => _maxTargets;
        public IReadOnlyList<CombatEffectData> Effects => _effects;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static ZoneDefinition Create(
            ushort id,
            float radius,
            float height,
            int lifetimeTicks,
            int periodTicks,
            params CombatEffectData[] effects
        )
        {
            return Create(
                id,
                radius,
                height,
                lifetimeTicks,
                periodTicks,
                FIRES_ON_SPAWN_BY_DEFAULT,
                CombatTargetSide.Enemies,
                AFFECTS_OWNER_BY_DEFAULT,
                CombatRuntimeLimits.TARGET_CAPACITY,
                effects
            );
        }

        /// <summary>Собирает определение в памяти со всеми правилами выбора целей.</summary>
        public static ZoneDefinition Create(
            ushort id,
            float radius,
            float height,
            int lifetimeTicks,
            int periodTicks,
            bool firesOnSpawn,
            CombatTargetSide side,
            bool affectsOwner,
            int maxTargets,
            params CombatEffectData[] effects
        )
        {
            ZoneDefinition definition = CreateInstance<ZoneDefinition>();
            definition.SetId(id);
            definition._radius = radius;
            definition._height = height;
            definition._lifetimeTicks = lifetimeTicks;
            definition._periodTicks = periodTicks;
            definition._firesOnSpawn = firesOnSpawn;
            definition._side = side;
            definition._affectsOwner = affectsOwner;
            definition._maxTargets = maxTargets;
            definition._effects = new List<CombatEffectData>(effects);

            return definition;
        }
    }
}
