using System.Collections.Generic;
using SaintsField;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Летящий снаряд: как он движется и что делает при попадании.</summary>
    /// <remarks>
    /// Движение считается своей арифметикой подшагами, а не физикой Unity: снаряд входит
    /// в откатываемую симуляцию, а физический мир PhysX перемотать назад нельзя.
    /// </remarks>
    [CreateAssetMenu(fileName = "Projectile", menuName = "CubePG/Combat/Projectile")]
    public sealed class ProjectileDefinition : CombatDefinition
    {
        private const int DEFAULT_LIFETIME_TICKS = 90;
        private const float DEFAULT_MAX_SUBSTEP = 0.5f;
        private const bool HITS_CHARACTERS_BY_DEFAULT = true;
        private const float DEFAULT_WATER_SPEED_SHARE = 0.5f;
        private const float DEFAULT_WATER_GRAVITY_SCALE = 2f;
        private const float DEFAULT_WATER_DAMAGE_SHARE = 0.5f;

        /// <summary>Доли, при которых вода снаряд не трогает.</summary>
        private const float UNTOUCHED_BY_WATER = 1f;

        [Tooltip("Starting speed in meters per second. A bow overrides it with its own draw strength.")]
        [Min(0f)] [SerializeField] private float _speed;

        [Tooltip("Downward acceleration in meters per second squared. Zero flies straight.")]
        [SerializeField] private float _gravity;

        [Tooltip("Radius of the projectile in meters, used for both the world and the target check.")]
        [Min(0f)] [SerializeField] private float _radius;

        [Tooltip("How long the projectile lives before it disappears, in ticks.")]
        [Min(0)] [SerializeField] private int _lifetimeTicks = DEFAULT_LIFETIME_TICKS;

        [Tooltip("Longest single step of flight, in meters. Keep it below a block or fast projectiles pass through walls.")]
        [Min(0f)] [SerializeField] private float _maxSubstep = DEFAULT_MAX_SUBSTEP;

        [Tooltip("Whether the projectile can hit characters. A thrown trap cannot: it flies past everyone and only lands on the ground.")]
        [SerializeField] private bool _hitsCharacters = HITS_CHARACTERS_BY_DEFAULT;

        [Header("Water")]
        [Tooltip("Share of its speed the projectile keeps when it flies into water. One ignores water, like a harpoon.")]
        [Range(0f, 1f)] [SerializeField] private float _waterSpeedShare = DEFAULT_WATER_SPEED_SHARE;

        [Tooltip("How many times stronger gravity pulls the projectile down in water. One ignores water.")]
        [Min(0f)] [SerializeField] private float _waterGravityScale = DEFAULT_WATER_GRAVITY_SCALE;

        [Tooltip("Share of its damage a hit from inside water deals. One ignores water.")]
        [Min(0f)] [SerializeField] private float _waterDamageShare = DEFAULT_WATER_DAMAGE_SHARE;

        [Tooltip("What happens to whatever the projectile hits.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _impactEffects = new List<CombatEffectData>();

        public float Speed => _speed;
        public float Gravity => _gravity;
        public float Radius => _radius;
        public int LifetimeTicks => _lifetimeTicks;
        public float MaxSubstep => _maxSubstep;

        /// <remarks>
        /// Ловушка в персонажа не попадает: объём её зоны растёт от точки постановки вверх,
        /// и, прилипнув к груди противника, она накрывала бы небо над головой, а не пол.
        /// </remarks>
        public bool HitsCharacters => _hitsCharacters;
        public IReadOnlyList<CombatEffectData> ImpactEffects => _impactEffects;

        /// <summary>Сколько скорости остаётся, когда снаряд влетает в воду.</summary>
        public float WaterSpeedShare => _waterSpeedShare;

        /// <summary>Во сколько раз гравитация сильнее в воде.</summary>
        public float WaterGravityScale => _waterGravityScale;

        /// <summary>Доля урона попадания из воды.</summary>
        public float WaterDamageShare => _waterDamageShare;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        /// <remarks>Остальные поля задаются цепочкой <c>With…</c>; не заданное остаётся по умолчанию.</remarks>
        public static ProjectileDefinition Create(
            ushort id,
            float speed,
            float gravity,
            float radius,
            params CombatEffectData[] impactEffects
        )
        {
            ProjectileDefinition definition = CreateInstance<ProjectileDefinition>();
            definition.SetId(id);
            definition._speed = speed;
            definition._gravity = gravity;
            definition._radius = radius;
            definition._impactEffects = new List<CombatEffectData>(impactEffects);

            return definition;
        }

        public ProjectileDefinition WithLifetimeTicks(int lifetimeTicks)
        {
            _lifetimeTicks = lifetimeTicks;

            return this;
        }

        public ProjectileDefinition WithMaxSubstep(float maxSubstep)
        {
            _maxSubstep = maxSubstep;

            return this;
        }

        public ProjectileDefinition WithHitsCharacters(bool hitsCharacters)
        {
            _hitsCharacters = hitsCharacters;

            return this;
        }

        /// <summary>Вода не гасит снаряд: ни скорость, ни падение, ни урон. Например, гарпун.</summary>
        public ProjectileDefinition WithoutWaterDrag()
        {
            _waterSpeedShare = UNTOUCHED_BY_WATER;
            _waterGravityScale = UNTOUCHED_BY_WATER;
            _waterDamageShare = UNTOUCHED_BY_WATER;

            return this;
        }
    }
}
