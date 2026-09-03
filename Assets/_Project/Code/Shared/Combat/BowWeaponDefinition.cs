using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Лук: всё от начала натяжения до выпуска стрелы.</summary>
    /// <remarks>
    /// Связки ударов у лука нет вовсе, поэтому и списка действий здесь нет: выстрел — одно
    /// непрерывное движение, разбитое на натяжение, удержание, выпуск и отход.
    ///
    /// Движение при этом одно на все четыре фазы: руки делают одно дело, а не четыре разных.
    /// </remarks>
    [CreateAssetMenu(fileName = "BowWeapon", menuName = "CubePG/Combat/Weapon/Bow")]
    public sealed class BowWeaponDefinition : WeaponDefinition
    {
        [Tooltip("Animation the presentation plays across the whole shot.")]
        [SerializeField] private CombatAnimationDefinition _animation;

        [Tooltip("Arrow this bow shoots.")]
        [SerializeField] private ProjectileDefinition _projectile;

        [Tooltip("Ticks the string must be held before the shot is allowed at all.")]
        [Min(0)] [SerializeField] private int _minDrawTicks;

        [Tooltip("Ticks after which drawing longer adds nothing.")]
        [Min(0)] [SerializeField] private int _maxDrawTicks;

        [Tooltip("Share of the normal running speed kept while the string is drawn.")]
        [Range(0f, 1f)] [SerializeField] private float _movementMultiplier = 0.5f;

        [Tooltip("Arrow speed at the shortest allowed draw, in meters per second.")]
        [Min(0f)] [SerializeField] private float _minSpeed;

        [Tooltip("Arrow speed at a full draw, in meters per second.")]
        [Min(0f)] [SerializeField] private float _maxSpeed;

        [Tooltip("Damage multiplier at the shortest allowed draw.")]
        [Min(0f)] [SerializeField] private float _minDamageMultiplier = 0.5f;

        [Tooltip("Damage multiplier at a full draw.")]
        [Min(0f)] [SerializeField] private float _maxDamageMultiplier = 1f;

        [Tooltip("Ticks the release itself takes, from letting go to the arrow leaving.")]
        [Min(0)] [SerializeField] private int _releaseTicks;

        [Tooltip("Ticks of recovery after the release before the character can act again.")]
        [Min(0)] [SerializeField] private int _recoveryTicks;

        /// <summary>Движение, которое отображение показывает на весь выстрел.</summary>
        public CombatAnimationDefinition Animation => _animation;

        /// <summary>Стрела, которую выпускает этот лук.</summary>
        public ProjectileDefinition Projectile => _projectile;

        public int MinDrawTicks => _minDrawTicks;
        public int MaxDrawTicks => _maxDrawTicks;
        public float MovementMultiplier => _movementMultiplier;
        public float MinSpeed => _minSpeed;
        public float MaxSpeed => _maxSpeed;
        public float MinDamageMultiplier => _minDamageMultiplier;
        public float MaxDamageMultiplier => _maxDamageMultiplier;
        public int ReleaseTicks => _releaseTicks;
        public int RecoveryTicks => _recoveryTicks;

        /// <summary>Собирает определение в памяти. Для авторинга ассетов и для тестов.</summary>
        public static BowWeaponDefinition Create(
            ushort id,
            CombatAnimationDefinition animation,
            ProjectileDefinition projectile,
            int minDrawTicks,
            int maxDrawTicks,
            float movementMultiplier,
            float minSpeed,
            float maxSpeed,
            float minDamageMultiplier,
            float maxDamageMultiplier,
            int releaseTicks,
            int recoveryTicks)
        {
            BowWeaponDefinition definition = CreateInstance<BowWeaponDefinition>();
            definition.SetId(id);
            definition._animation = animation;
            definition._projectile = projectile;
            definition._minDrawTicks = minDrawTicks;
            definition._maxDrawTicks = maxDrawTicks;
            definition._movementMultiplier = movementMultiplier;
            definition._minSpeed = minSpeed;
            definition._maxSpeed = maxSpeed;
            definition._minDamageMultiplier = minDamageMultiplier;
            definition._maxDamageMultiplier = maxDamageMultiplier;
            definition._releaseTicks = releaseTicks;
            definition._recoveryTicks = recoveryTicks;

            return definition;
        }
    }
}
