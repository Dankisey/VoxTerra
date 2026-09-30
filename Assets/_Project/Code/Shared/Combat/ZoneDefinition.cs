using System.Collections.Generic;
using SaintsField;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Зона, стоящая в мире: эффекты при входе в неё и при пребывании в ней.</summary>
    /// <remarks>
    /// Ближе всего к снаряду: та же авторитетная сущность на сервере, тот же счёт жизни
    /// в тиках, — но без движения и с повторяющимся применением. Отдельным видом определения,
    /// а не полем снаряда с нулевой скоростью: у стоящей зоны нет ни траектории, ни подшагов,
    /// ни попадания в первую же цель, а есть период и своя сторона выбора целей.
    ///
    /// <b>Период считается тиками от рождения зоны</b>, а не «раз в столько-то секунд»:
    /// иначе одна и та же ловушка при переигрывании тикала бы в разных тиках.
    ///
    /// <b>Эффектов при выходе нет</b> — решение пользователя: «пока внутри» делается коротким
    /// статусом в эффектах пребывания, и зона обновляет его каждый свой период.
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

        [Tooltip("Radius of the zone in meters.")]
        [Min(0f)] [SerializeField] private float _radius = DEFAULT_RADIUS;

        [Tooltip("Height of the zone in meters, measured up from the point it was placed at.")]
        [Min(0f)] [SerializeField] private float _height = DEFAULT_HEIGHT;

        [Tooltip("How long the zone stands before it disappears, in ticks.")]
        [Min(1)] [SerializeField] private int _lifetimeTicks = DEFAULT_LIFETIME_TICKS;

        [Tooltip("How often the zone fires its stay effects, in ticks.")]
        [Min(1)] [SerializeField] private int _periodTicks = DEFAULT_PERIOD_TICKS;

        [Tooltip("Whether the stay effects fire the moment the zone appears. A trap does; a lingering cloud usually waits out its first period. Enter effects never wait: whoever stands inside when the zone appears has just entered it.")]
        [SerializeField] private bool _firesOnSpawn = FIRES_ON_SPAWN_BY_DEFAULT;

        [Tooltip("Who the zone affects: enemies of whoever placed it, allies, or everyone.")]
        [SerializeField] private CombatTargetSide _side;

        [Tooltip("Whether the one who placed the zone is affected by it as well.")]
        [SerializeField] private bool _affectsOwner;

        [Tooltip("How many targets one tick of the zone takes at most. The nearest ones come first.")]
        [Range(1, CombatRuntimeLimits.TARGET_CAPACITY)] [SerializeField] private int _maxTargets = CombatRuntimeLimits.TARGET_CAPACITY;

        [Tooltip("What the zone does once to each target that steps inside. A target that leaves and comes back gets it again.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _enterEffects = new List<CombatEffectData>();

        [Tooltip("What the zone does to everyone inside, on every one of its periods. To keep something on a target only while it stays inside, apply a short status here: the zone renews it every period.")]
        [FormerlySerializedAs("_effects")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _stayEffects = new List<CombatEffectData>();

        public float Radius => _radius;
        public float Height => _height;
        public int LifetimeTicks => _lifetimeTicks;
        public int PeriodTicks => _periodTicks < MIN_PERIOD_TICKS ? DEFAULT_PERIOD_TICKS : _periodTicks;
        public bool FiresOnSpawn => _firesOnSpawn;
        public CombatTargetSide Side => _side;
        public bool AffectsOwner => _affectsOwner;
        public int MaxTargets => _maxTargets;
        public IReadOnlyList<CombatEffectData> EnterEffects => _enterEffects;
        public IReadOnlyList<CombatEffectData> StayEffects => _stayEffects;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        /// <remarks>Остальные поля задаются цепочкой <c>With…</c>; не заданное остаётся по умолчанию.</remarks>
        public static ZoneDefinition Create(
            ushort id,
            float radius,
            float height,
            int lifetimeTicks,
            int periodTicks
        )
        {
            ZoneDefinition definition = CreateInstance<ZoneDefinition>();
            definition.SetId(id);
            definition._radius = radius;
            definition._height = height;
            definition._lifetimeTicks = lifetimeTicks;
            definition._periodTicks = periodTicks;

            return definition;
        }

        public ZoneDefinition WithEnterEffects(params CombatEffectData[] effects)
        {
            _enterEffects = new List<CombatEffectData>(effects);

            return this;
        }

        public ZoneDefinition WithStayEffects(params CombatEffectData[] effects)
        {
            _stayEffects = new List<CombatEffectData>(effects);

            return this;
        }

        public ZoneDefinition WithFiresOnSpawn(bool firesOnSpawn)
        {
            _firesOnSpawn = firesOnSpawn;

            return this;
        }

        public ZoneDefinition WithSide(CombatTargetSide side)
        {
            _side = side;

            return this;
        }

        public ZoneDefinition WithAffectsOwner(bool affectsOwner)
        {
            _affectsOwner = affectsOwner;

            return this;
        }

        public ZoneDefinition WithMaxTargets(int maxTargets)
        {
            _maxTargets = maxTargets;

            return this;
        }
    }
}
