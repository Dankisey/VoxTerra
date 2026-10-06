using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Navigation;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Вид существа глазами симуляции: тело, здоровье, атака и поведение.</summary>
    /// <remarks>
    /// Картинка вида живёт отдельно, в клиентском каталоге отображения мобов: выделенный сервер
    /// не тащит ни мешей, ни походок. Номер нужен сети — по нему клиент узнаёт, какое тело надеть.
    /// Атака — обычное боевое действие из боевого каталога: урон, прерывание и всё остальное
    /// выпускает тот же конвейер, что у ударов игрока.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobSpecies", menuName = "CubePG/Mobs/Mob Species")]
    public sealed class MobSpeciesDefinition : ScriptableObject
    {
        /// <summary>Радиус тела волколака: меньше половины блока, иначе он не пройдёт в проём шириной в блок.</summary>
        public const float DEFAULT_RADIUS = 0.45f;

        /// <summary>Рост тела волколака по холке с гривой — модель <c>Tools/Vox/build_werewolf_parts.py</c>.</summary>
        public const float DEFAULT_HEIGHT = 1.25f;

        /// <summary>Скорость прыжка волколака: при тяжести 25 м/с² поднимает ступни на 2.2 м — на уступ в 2 блока с запасом.</summary>
        public const float DEFAULT_JUMP_SPEED = 10.5f;

        private const int DEFAULT_TYPICAL_BOX_WIDTH = 1;
        private const int DEFAULT_TYPICAL_BOX_HEIGHT = 2;
        private const float DEFAULT_ACCELERATION = 8f;
        private const float DEFAULT_BRAKING_DISTANCE = 2f;
        private const float DEFAULT_RESTART_MARGIN = 0.75f;
        private const float DEFAULT_TURNING_SPEED_SHARE = 0.1f;
        private const float DEFAULT_PERSONAL_SPACE_RADIUS = 0.8f;
        // Волколак по модели: от хвоста −1.25 до морды +1.38 м вдоль курса, рост 1.38 м (замер 2026-10-05).
        private const float DEFAULT_HITBOX_RADIUS = 0.5f;
        private const float DEFAULT_HITBOX_LENGTH = 1.6f;
        private const float DEFAULT_HITBOX_CENTER_HEIGHT = 0.7f;
        private const float DEFAULT_HITBOX_FORWARD_OFFSET = 0.1f;
        private const ushort NO_ID = 0;

        [Tooltip("Stable number this kind of creature is known by on the wire. Set once when the asset is created and never changed.")]
        [SerializeField] private ushort _id;

        [Tooltip("Name for the inspector and for debug output. Does not affect the game.")]
        [SerializeField] private string _speciesName;

        [Tooltip("Faction used for mob friendships and hostility. All players share Players, regardless of their PvP team.")]
        [SerializeField] private MobFaction _faction = MobFaction.Creatures;

        [Header("Body")]
        [Tooltip("Whole-block box class used for pack compatibility. X is width and depth, Y is height. The physical body must fit inside it.")]
        [SerializeField] private Vector2Int _typicalBox = new Vector2Int(DEFAULT_TYPICAL_BOX_WIDTH, DEFAULT_TYPICAL_BOX_HEIGHT);

        [Tooltip("Radius of the body, in meters. It is also half the width of the box that collides with blocks: keep it under 0.5 for the creature to fit through a gap one block wide.")]
        [Min(0.05f)] [SerializeField] private float _radius = DEFAULT_RADIUS;

        [Tooltip("Height of the body from the feet, in meters. The werewolf body stands 1.25 m at the withers with its mane.")]
        [Min(0.1f)] [SerializeField] private float _height = DEFAULT_HEIGHT;

        [Tooltip("Preferred distance radius around this creature, in meters. Other creatures with personal space move apart gently; the physical capsule stays unchanged. Zero turns this off.")]
        [Min(0f)] [SerializeField] private float _personalSpaceRadius = DEFAULT_PERSONAL_SPACE_RADIUS;

        [Tooltip("Running speed, in m/s. The behaviour walks it slower with a share of this speed.")]
        [Min(0f)] [SerializeField] private float _moveSpeed = 5f;

        [Header("Locomotion")]
        [Tooltip("Whether the creature walks or holds a flight height above its spawn surface.")]
        [SerializeField] private MobLocomotion _locomotion = MobLocomotion.Ground;

        [Tooltip("How far above the spawn surface a flying creature starts, in meters.")]
        [Min(0.05f)] [SerializeField] private float _hoverHeight = 1.5f;

        [Tooltip("Maximum vertical flight speed, in m/s. Does not limit falling while staggered.")]
        [Min(0.05f)] [SerializeField] private float _verticalSpeed = 3f;

        [Tooltip("Vertical flight acceleration and braking, in m/s².")]
        [Min(0.05f)] [SerializeField] private float _verticalAcceleration = 12f;

        [Tooltip("Highest ledge the creature walks up without jumping, in meters. One block by default.")]
        [Min(0f)] [SerializeField] private float _stepHeight = 1f;

        [Tooltip("How fast the creature rises onto such a ledge, in m/s. Too fast reads as a jump cut, too slow as getting stuck.")]
        [Min(0.1f)] [SerializeField] private float _stepSpeed = 6f;

        [Tooltip("Upward speed at the start of a jump, in m/s. Zero means the creature does not jump. With the default gravity of 25 m/s² a speed of v lifts the feet v²/50 m: 10.5 m/s gives 2.2 m, enough for a 2-block ledge. The jumps in its path settings, across gaps and onto ledges, must stay within that.")]
        [Min(0f)] [SerializeField] private float _jumpSpeed = DEFAULT_JUMP_SPEED;

        [Tooltip("Whether the creature swims in deep water, holding its head above the surface. One that cannot walks along the bottom. A flying creature only needs it while knocked out of the air.")]
        [SerializeField] private bool _canSwim = true;

        [Header("Steering")]
        [Tooltip("How fast the creature gains or loses speed, in m/s². Too high, and it starts and stops in jerks next to a slowly walking player.")]
        [Min(0.1f)] [SerializeField] private float _acceleration = DEFAULT_ACCELERATION;

        [Tooltip("From how far before its stop the creature starts slowing down, in meters.")]
        [Min(0f)] [SerializeField] private float _brakingDistance = DEFAULT_BRAKING_DISTANCE;

        [Tooltip("Once arrived, how much farther the goal has to move before the creature sets off again, in meters. Without it a player stepping a few centimeters wakes it every time.")]
        [Min(0f)] [SerializeField] private float _restartMargin = DEFAULT_RESTART_MARGIN;

        [Tooltip("Share of speed kept while facing away from where it wants to go, from 0 to 1. Low: it nearly stops and turns on the spot instead of running a loop.")]
        [Range(0f, 1f)] [SerializeField] private float _turningSpeedShare = DEFAULT_TURNING_SPEED_SHARE;

        [Header("Paths")]
        [Tooltip("How the creature picks its way: drops, jumps, climbing and what it avoids. Several kinds of creatures may share one asset.")]
        [SerializeField] private MobPathSettings _pathSettings;

        [Header("Hitbox")]
        [Tooltip("Whether hits land on a capsule lying along the body instead of the upright movement capsule. A long beast needs it: its head and rump stick out of the narrow movement capsule.")]
        [SerializeField] private bool _hasLyingHitbox = true;

        [Tooltip("Radius of the lying hitbox, in meters.")]
        [Min(0.05f)] [SerializeField] private float _hitboxRadius = DEFAULT_HITBOX_RADIUS;

        [Tooltip("Length of the lying hitbox between the centers of its end spheres, in meters. The whole hitbox is two radii longer.")]
        [Min(0f)] [SerializeField] private float _hitboxLength = DEFAULT_HITBOX_LENGTH;

        [Tooltip("Height of the lying hitbox axis above the feet, in meters.")]
        [Min(0f)] [SerializeField] private float _hitboxCenterHeight = DEFAULT_HITBOX_CENTER_HEIGHT;

        [Tooltip("How far ahead of the feet along the heading the middle of the lying hitbox is, in meters.")]
        [SerializeField] private float _hitboxForwardOffset = DEFAULT_HITBOX_FORWARD_OFFSET;

        [Tooltip("Lay the hitbox across the body instead of along it: for wings.")]
        [SerializeField] private bool _isHitboxAcrossBody;

        [Header("Combat")]
        [Tooltip("Health of a freshly spawned creature.")]
        [Min(1f)] [SerializeField] private float _maxHealth = 60f;

        [Tooltip("The combat action this creature attacks with. It must be listed in the combat catalog. When to attack is up to the behaviour.")]
        [SerializeField] private CombatActionDefinition _attack;

        [Header("Behaviour")]
        [Tooltip("How the creature sees, chases and attacks. Whether it guards a camp or roams is up to where it spawns, not to this asset.")]
        [SerializeField] private MobBehaviourDefinition _behaviour;

        [Header("Pack")]
        [Tooltip("How many compatible members in one pack can approach and attack at once. The shared pack uses the lowest limit among its members.")]
        [Min(1)] [SerializeField] private int _packAttackLimit = 3;

        [Tooltip("Distance from the enemy while waiting for a turn, in meters.")]
        [Min(0.1f)] [SerializeField] private float _attackWaitDistance = 4f;

        [Tooltip("Only members this close to the enemy take a turn, in meters. Keep it longer than the waiting distance.")]
        [Min(0.1f)] [SerializeField] private float _attackApproachDistance = 6f;

        [Tooltip("Ticks allowed to approach and begin an attack before giving the turn to someone else. An attack already running keeps its turn until it ends.")]
        [Min(1)] [SerializeField] private int _attackTurnTicks = 90;

        public ushort Id => _id;
        public string SpeciesName => _speciesName;
        public MobFaction Faction => _faction;

        /// <summary>Типовая коробка в целых блоках: ширина/глубина по X, высота по Y; реальное тело отдельно.</summary>
        public Vector2Int TypicalBox => _typicalBox;
        public float Radius => _radius;
        public float Height => _height;
        public float PersonalSpaceRadius => _personalSpaceRadius;
        public float MoveSpeed => _moveSpeed;
        public MobLocomotion Locomotion => _locomotion;
        public bool IsFlying => _locomotion == MobLocomotion.Flying;
        public float HoverHeight => _hoverHeight;
        public float VerticalSpeed => _verticalSpeed;
        public float VerticalAcceleration => _verticalAcceleration;
        public float StepHeight => _stepHeight;
        public float StepSpeed => _stepSpeed;
        public float JumpSpeed => _jumpSpeed;
        public bool CanJump => _jumpSpeed > 0f;
        public bool CanSwim => _canSwim;
        public float Acceleration => _acceleration;
        public float BrakingDistance => _brakingDistance;
        public float RestartMargin => _restartMargin;
        public float TurningSpeedShare => _turningSpeedShare;
        public MobPathSettings PathSettings => _pathSettings;

        /// <summary>Форма, по которой в существо попадают.</summary>
        public BodyHitbox Hitbox
        {
            get
            {
                if (_hasLyingHitbox == false)
                    return BodyHitbox.Standing(_radius, _height);

                BodyHitbox lying = BodyHitbox.Lying(_hitboxRadius, _hitboxLength, _hitboxCenterHeight).WithForwardOffset(_hitboxForwardOffset);

                return _isHitboxAcrossBody ? lying.WithAcrossBody() : lying;
            }
        }
        public float MaxHealth => _maxHealth;
        public CombatActionDefinition Attack => _attack;
        public MobBehaviourDefinition Behaviour => _behaviour;
        public int PackAttackLimit => _packAttackLimit;
        public float AttackWaitDistance => _attackWaitDistance;
        public float AttackApproachDistance => _attackApproachDistance;
        public int AttackTurnTicks => _attackTurnTicks;

        /// <summary>Задаёт типовую коробку, сохраняя реальные габариты. Только для авторинга и тестов.</summary>
        public MobSpeciesDefinition WithTypicalBox(int width, int height)
        {
            _typicalBox = new Vector2Int(width, height);

            return this;
        }

        /// <summary>Задаёт фракцию, отдельно от команды игроков в PvP. Только для авторинга и тестов.</summary>
        public MobSpeciesDefinition WithFaction(MobFaction faction)
        {
            _faction = faction;

            return this;
        }

        /// <summary>Задаёт очередь стаи. Только для авторинга и тестов.</summary>
        public MobSpeciesDefinition WithPackAttackLimit(int limit)
        {
            _packAttackLimit = limit;

            return this;
        }

        /// <summary>Номер ссылки; пустая ссылка даёт ноль, и ноль значит «вида нет».</summary>
        public static ushort IdOf(MobSpeciesDefinition species)
        {
            return species == null ? NO_ID : species.Id;
        }

        /// <summary>Правила пути этого тела: габариты, ступень и плавание вида, остальное — из настроек пути.</summary>
        public PathAgent ToPathAgent()
        {
            PathAgent agent = _pathSettings.ToAgent(_radius, _height, _stepHeight);
            agent.CanSwim = _canSwim;

            return agent;
        }

        /// <summary>Собирает вид в памяти. Для тестов.</summary>
        public static MobSpeciesDefinition Create(ushort id, CombatActionDefinition attack)
        {
            MobSpeciesDefinition species = CreateInstance<MobSpeciesDefinition>();
            species.ApplyForAuthoring(id, string.Empty, attack);

            return species;
        }

        /// <summary>Задаёт номер, имя и атаку. Только для авторинга и тестов: числа тела правятся в инспекторе.</summary>
        public void ApplyForAuthoring(ushort id, string speciesName, CombatActionDefinition attack)
        {
            _id = id;
            _speciesName = speciesName;
            _attack = attack;
        }

        /// <summary>Задаёт габарит тела. Только для авторинга: им команда контента подгоняет вид под модель.</summary>
        public void ApplyBodyForAuthoring(float radius, float height)
        {
            _radius = radius;
            _height = height;
        }

        /// <summary>Задаёт мягкий радиус личной дистанции; ноль выключает её. Только для авторинга и тестов.</summary>
        public void ApplyPersonalSpaceForAuthoring(float radius)
        {
            _personalSpaceRadius = radius;
        }

        /// <summary>Задаёт скорость прыжка; ноль — не прыгает. Только для авторинга и тестов.</summary>
        public void ApplyJumpSpeedForAuthoring(float jumpSpeed)
        {
            _jumpSpeed = jumpSpeed;
        }

        /// <summary>Задаёт, плавает ли вид. Только для авторинга и тестов.</summary>
        public void ApplyCanSwimForAuthoring(bool canSwim)
        {
            _canSwim = canSwim;
        }

        /// <summary>Задаёт лежачую форму попадания. Только для авторинга и тестов.</summary>
        public void ApplyLyingHitboxForAuthoring(float radius, float length, float centerHeight, float forwardOffset, bool isAcrossBody)
        {
            _hasLyingHitbox = true;
            _hitboxRadius = radius;
            _hitboxLength = length;
            _hitboxCenterHeight = centerHeight;
            _hitboxForwardOffset = forwardOffset;
            _isHitboxAcrossBody = isAcrossBody;
        }

        /// <summary>Задаёт поведение. Только для авторинга и тестов.</summary>
        public void ApplyBehaviourForAuthoring(MobBehaviourDefinition behaviour)
        {
            _behaviour = behaviour;
        }

        /// <summary>Задаёт правила пути. Только для авторинга и тестов.</summary>
        public void ApplyPathSettingsForAuthoring(MobPathSettings pathSettings)
        {
            _pathSettings = pathSettings;
        }

        /// <summary>Включает полёт и задаёт высоту появления, скорость и ускорение. Только для авторинга.</summary>
        public void ApplyFlightForAuthoring(float hoverHeight, float verticalSpeed, float verticalAcceleration)
        {
            _locomotion = MobLocomotion.Flying;
            _hoverHeight = hoverHeight;
            _verticalSpeed = verticalSpeed;
            _verticalAcceleration = verticalAcceleration;
        }
    }
}
