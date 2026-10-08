using System.Collections.Generic;
using SaintsField;
using Unity.Mathematics;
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
        private const int DEFAULT_MAX_RESTING_ON_BODY = 3;
        private const float DEFAULT_UPDRAFT_ACCELERATION = 30f;
        private const float DEFAULT_UPDRAFT_RISE_SPEED = 9f;
        private const float DEFAULT_PARRY_SPEED_SHARE = 0.65f;
        /// <summary>Как стрела Minecraft: там вода оставляет 60% скорости за тик при 20 тиках в секунду, у нас 30.</summary>
        private const float DEFAULT_WATER_SPEED_KEPT_PER_TICK = 0.711f;

        /// <summary>Доли, при которых вода снаряд не трогает.</summary>
        private const float UNTOUCHED_BY_WATER = 1f;

        [Tooltip("Starting speed in meters per second. A bow overrides it with its own draw strength.")]
        [Min(0f)] [SerializeField] private float _speed;

        [Tooltip("Downward acceleration in meters per second squared. Zero flies straight.")]
        [SerializeField] private float _gravity;

        [Tooltip("How far the projectile flies straight before gravity starts to pull it down, in meters, as with bows in Zelda: Breath of the Wild. Zero falls from the start. In water it always falls.")]
        [Min(0f)] [SerializeField] private float _straightDistance;

        [Tooltip("Radius of the projectile in meters, used for both the world and the target check.")]
        [Min(0f)] [SerializeField] private float _radius;

        [Tooltip("How long the projectile lives before it disappears, in ticks.")]
        [Min(0)] [SerializeField] private int _lifetimeTicks = DEFAULT_LIFETIME_TICKS;

        [Tooltip("Where the projectile leaves the shooter, measured from the chest point along the aim: right, up, forward, in meters for the standard character shape (1.9375 m tall). Shorter shooters scale it by their shape height. Zero leaves from the chest. For the arrow it is the nocked arrow between the hands at full draw; re-measure it with BowLaunchOffsetMeasurementTests after changing the bow pose.")]
        [SerializeField] private Vector3 _launchOffset;

        [Tooltip("Longest single step of flight, in meters. Keep it below a block or fast projectiles pass through walls.")]
        [Min(0f)] [SerializeField] private float _maxSubstep = DEFAULT_MAX_SUBSTEP;

        [Tooltip("How long the projectile stays at its impact point, in ticks. Zero disappears on impact.")]
        [Min(0)] [SerializeField] private int _restTicks;

        [Tooltip("Maximum visible projectiles stuck in one body. A new hit replaces the oldest; damage is unaffected.")]
        [Min(1)] [SerializeField] private int _maxRestingOnBody = DEFAULT_MAX_RESTING_ON_BODY;

        [Tooltip("Share of the incoming speed kept after a parry. The defender redirects the projectile toward their crosshair.")]
        [Range(0f, 1f)] [SerializeField] private float _parrySpeedShare = DEFAULT_PARRY_SPEED_SHARE;

        [Header("Airflow")]
        [Tooltip("Acceleration toward the upward air speed while inside an updraft, in meters per second squared.")]
        [Min(0f)] [SerializeField] private float _updraftAcceleration = DEFAULT_UPDRAFT_ACCELERATION;

        [Tooltip("Upward air speed approached by the projectile inside an updraft, in meters per second.")]
        [Min(0f)] [SerializeField] private float _updraftRiseSpeed = DEFAULT_UPDRAFT_RISE_SPEED;

        [Tooltip("Whether the projectile can hit characters. A thrown trap cannot: it flies past everyone and only lands on the ground.")]
        [SerializeField] private bool _hitsCharacters = HITS_CHARACTERS_BY_DEFAULT;

        [Header("Water")]
        [Tooltip("Share of its speed the projectile keeps each tick in water, as in Minecraft: an arrow almost stops within a third of a second and sinks. One ignores water, like a harpoon.")]
        [Range(0f, 1f)] [SerializeField] private float _waterSpeedKeptPerTick = DEFAULT_WATER_SPEED_KEPT_PER_TICK;

        [Tooltip("What happens to whatever the projectile hits.")]
        [SerializeReference, ReferencePicker] private List<CombatEffectData> _impactEffects = new List<CombatEffectData>();

        public float Speed => _speed;
        public float Gravity => _gravity;

        /// <summary>Сколько метров снаряд летит прямо, прежде чем на него начнёт действовать тяжесть.</summary>
        /// <remarks>Как у луков BotW (пользователь, 2026-10-08): в пределах этой дальности стрела приходит точно в перекрестие.</remarks>
        public float StraightDistance => _straightDistance;
        public float Radius => _radius;
        public int LifetimeTicks => _lifetimeTicks;
        public int RestTicks => _restTicks;
        public int MaxRestingOnBody => _maxRestingOnBody;
        public float ParrySpeedShare => _parrySpeedShare;
        public float UpdraftAcceleration => _updraftAcceleration;
        public float UpdraftRiseSpeed => _updraftRiseSpeed;

        public float MaxSubstep => _maxSubstep;

        /// <summary>Откуда снаряд выходит относительно точки груди, в осях прицела стрелка: вправо, вверх, вперёд.</summary>
        /// <remarks>
        /// Метры даны для штатной формы персонажа; стрелок другого роста масштабирует их так же, как его
        /// арматуру (<c>CharacterRigConstants.ScaleFor</c>). Живёт у снаряда, а не у лука: гоблин стреляет
        /// той же стрелой без определения оружия, и сторона лука у них обязана быть одна.
        /// </remarks>
        public float3 LaunchOffset => _launchOffset;

        /// <remarks>
        /// Ловушка в персонажа не попадает: объём её зоны растёт от точки постановки вверх,
        /// и, прилипнув к груди противника, она накрывала бы небо над головой, а не пол.
        /// </remarks>
        public bool HitsCharacters => _hitsCharacters;
        public IReadOnlyList<CombatEffectData> ImpactEffects => _impactEffects;

        /// <summary>Сколько скорости остаётся за каждый тик в воде.</summary>
        public float WaterSpeedKeptPerTick => _waterSpeedKeptPerTick;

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

        public ProjectileDefinition WithUpdraft(float acceleration, float riseSpeed)
        {
            _updraftAcceleration = acceleration;
            _updraftRiseSpeed = riseSpeed;

            return this;
        }

        public ProjectileDefinition WithParrySpeedShare(float share)
        {
            _parrySpeedShare = share;

            return this;
        }

        public ProjectileDefinition WithStraightDistance(float distance)
        {
            _straightDistance = distance;

            return this;
        }

        public ProjectileDefinition WithLifetimeTicks(int lifetimeTicks)
        {
            _lifetimeTicks = lifetimeTicks;

            return this;
        }

        public ProjectileDefinition WithLaunchOffset(float3 offset)
        {
            _launchOffset = offset;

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

        public ProjectileDefinition WithRestTicks(int ticks)
        {
            _restTicks = ticks;

            return this;
        }

        public ProjectileDefinition WithMaxRestingOnBody(int count)
        {
            _maxRestingOnBody = count;

            return this;
        }

        /// <summary>Вода не тормозит снаряд, и урон из неё полный. Например, гарпун.</summary>
        public ProjectileDefinition WithoutWaterDrag()
        {
            _waterSpeedKeptPerTick = UNTOUCHED_BY_WATER;

            return this;
        }
    }
}
