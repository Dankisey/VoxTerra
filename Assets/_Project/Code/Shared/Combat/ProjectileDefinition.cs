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
        [SerializeField] private bool _hitsCharacters = true;

        [Tooltip("What happens to whatever the projectile hits.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _impactEffects = new List<CombatEffectData>();

        public float Speed => _speed;
        public float Gravity => _gravity;
        public float Radius => _radius;
        public int LifetimeTicks => _lifetimeTicks;
        public float MaxSubstep => _maxSubstep;

        /// <summary>
        /// Может ли снаряд попасть в персонажа.
        /// </summary>
        /// <remarks>
        /// Ловушка не может, и это не мелочь: её эффект — поставить зону, а объём зоны растёт
        /// от точки постановки вверх. Прилипнув к груди противника, ловушка вставала бы
        /// в воздухе и накрывала бы не пол, а небо над головой. Пролетающий мимо снаряд
        /// кладёт её туда, где ей место, — на землю.
        /// </remarks>
        public bool HitsCharacters => _hitsCharacters;
        public IReadOnlyList<CombatEffectData> ImpactEffects => _impactEffects;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static ProjectileDefinition Create(
            ushort id,
            float speed,
            float gravity,
            float radius,
            params CombatEffectData[] impactEffects)
        {
            return Create(id, speed, gravity, radius, DEFAULT_LIFETIME_TICKS, DEFAULT_MAX_SUBSTEP, impactEffects);
        }

        /// <summary>Собирает определение в памяти со сроком жизни и длиной подшага.</summary>
        public static ProjectileDefinition Create(
            ushort id,
            float speed,
            float gravity,
            float radius,
            int lifetimeTicks,
            float maxSubstep,
            params CombatEffectData[] impactEffects)
        {
            return Create(id, speed, gravity, radius, lifetimeTicks, maxSubstep, true, impactEffects);
        }

        /// <summary>Собирает определение снаряда, который пролетает сквозь персонажей.</summary>
        public static ProjectileDefinition Create(
            ushort id,
            float speed,
            float gravity,
            float radius,
            int lifetimeTicks,
            float maxSubstep,
            bool hitsCharacters,
            params CombatEffectData[] impactEffects)
        {
            ProjectileDefinition definition = CreateInstance<ProjectileDefinition>();
            definition.SetId(id);
            definition._speed = speed;
            definition._gravity = gravity;
            definition._radius = radius;
            definition._lifetimeTicks = lifetimeTicks;
            definition._maxSubstep = maxSubstep;
            definition._hitsCharacters = hitsCharacters;
            definition._impactEffects = new List<CombatEffectData>(impactEffects);

            return definition;
        }
    }
}
