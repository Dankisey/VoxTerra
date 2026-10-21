using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Navigation;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <remarks>
    /// Картинка вида живёт отдельно, в клиентском каталоге отображения мобов: выделенный сервер
    /// не тащит ни мешей, ни походок.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobSpecies", menuName = "CubePG/Mobs/Mob Species")]
    public sealed class MobSpeciesDefinition : ScriptableObject
    {
        /// <summary>Радиус тела волколака: меньше половины блока, иначе он не пройдёт в проём шириной в блок.</summary>
        public const float DEFAULT_RADIUS = 0.45f;

        /// <summary>Рост тела волколака по холке с гривой — модель <c>Tools/Vox/build_werewolf_parts.py</c>.</summary>
        public const float DEFAULT_HEIGHT = 1.25f;

        /// <summary>Скорость прыжка волколака: поднимает ступни с запасом на уступ, на который подтягивается игрок.</summary>
        public const float DEFAULT_JUMP_SPEED = 10.5f;

        private const float DEFAULT_ACCELERATION = 8f;
        private const float DEFAULT_BRAKING_DISTANCE = 2f;
        private const float DEFAULT_RESTART_MARGIN = 0.75f;
        private const float DEFAULT_TURNING_SPEED_SHARE = 0.1f;
        private const float DEFAULT_PERSONAL_SPACE_RADIUS = 0.8f;
        private const ushort NO_ID = 0;
        private const int DEFAULT_WINDOW_STAGGER_TICKS = 90;

        /// <summary>Больше строк таблицы атак не помещает буфер откатов существа.</summary>
        public const int MAX_ATTACKS = MobAttackCooldownBuffer.CAPACITY;

        [Tooltip("Stable number this kind of creature is known by on the wire. Set once when the asset is created and never changed.")]
        [SerializeField] private ushort _id;

        [Tooltip("Name for the inspector and for debug output. Does not affect the game.")]
        [SerializeField] private string _speciesName;

        [Tooltip("Faction used for mob friendships and hostility. All players share Players, regardless of their PvP team.")]
        [SerializeField] private MobFaction _faction = MobFaction.Creatures;

        [Header("Body")]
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

        [Tooltip("Surface flight corridor and short air movement near a living target.")]
        [SerializeField] private FlightNavigationSettings _flightNavigation = FlightNavigationSettings.Default;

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

        [Tooltip("Fastest the body turns, in degrees per second: while walking, standing and winding up a blow. A heavy creature turns slowly, so a quick step to the side escapes it. Zero: no limit.")]
        [Min(0f)] [SerializeField] private float _maxTurnDegreesPerSecond;

        [Header("Paths")]
        [Tooltip("How the creature picks its way: drops, jumps, climbing and what it avoids. Several kinds of creatures may share one asset.")]
        [SerializeField] private MobPathSettings _pathSettings;

        [Header("Hitbox")]
        [Tooltip("Box around the torso in the rest pose, from the feet in body axes. Wings, legs and tail are not hit on purpose: the server does not know their pose.")]
        [SerializeField] private BodyBox _torsoBox = new BodyBox(new float3(0f, 0.875f, 0f), new float3(0.625f, 0.75f, 1.375f));

        [Tooltip("Box around the head in the rest pose, from the feet in body axes. A zero size leaves the creature with the torso only.")]
        [SerializeField] private BodyBox _headBox = new BodyBox(new float3(0f, 1f, 1.03125f), new float3(0.625f, 0.75f, 0.6875f));

        [Tooltip("How much harder a hit to the head lands, as a multiplier. One: the head is like the torso; above one: a weak spot.")]
        [Min(0f)] [SerializeField] private float _headDamageMultiplier = 1f;

        [Tooltip("Height of the pivot that tips the torso and head forward while swimming, in meters from the feet. Match the swimming body pose. Zero keeps the rest hitbox; an active combat action keeps it upright.")]
        [Min(0f)] [SerializeField] private float _swimmingHitboxPivotHeight;

        [Tooltip("Whether the creature uses other boxes while staggered, like a head that hangs low while it is stunned.")]
        [SerializeField] private bool _hasStaggerHitbox;

        [Tooltip("Box around the torso while staggered, from the feet in body axes.")]
        [SerializeField] private BodyBox _staggerTorsoBox;

        [Tooltip("Box around the head while staggered, from the feet in body axes.")]
        [SerializeField] private BodyBox _staggerHeadBox;

        [Header("Combat")]
        [Tooltip("Health of a freshly spawned creature.")]
        [Min(1f)] [SerializeField] private float _maxHealth = 60f;

        [Tooltip("Share of a push the body takes, from 0 to 1. A heavy creature barely moves under a kick.")]
        [Range(0f, 1f)] [SerializeField] private float _knockbackShare = 1f;

        [Tooltip("Whether others stagger the creature only in the interruptible phases of its actions. Elsewhere a kick, a parry reply or a stunning effect does not interrupt it.")]
        [SerializeField] private bool _isStaggeredOnlyInWindows;

        [Tooltip("Ticks a stagger in an interrupt window holds the creature. Only creatures staggered in windows read it.")]
        [Min(1)] [SerializeField] private int _windowStaggerTicks = DEFAULT_WINDOW_STAGGER_TICKS;

        [Tooltip("Whether a leader of its pack may grab this creature and throw it at an enemy, like a goblin under a troll.")]
        [SerializeField] private bool _canBeThrown;

        [Tooltip("Attacks this creature picks from: action, distance band, weight and cooldown. When to attack is up to the behaviour; which row, up to the distance and a weighted roll.")]
        [SerializeField] private List<MobAttackOption> _attacks = new List<MobAttackOption>();

        [Tooltip("Cooldown share in combat phases after the initial phase. Does not shorten action phases or punish windows.")]
        [Range(0f, 1f)] [SerializeField] private float _laterPhaseCooldownShare = 1f;

        [Header("Behaviour")]
        [Tooltip("How the creature sees, chases and attacks. Whether it guards a camp or roams is up to where it spawns, not to this asset.")]
        [SerializeField] private MobBehaviourDefinition _behaviour;

        [Header("Pack")]
        [Tooltip("How many members of a roaming pack can approach and attack at once. The pack uses the lowest limit among its members. Camps use their own attack budget instead.")]
        [Min(1)] [SerializeField] private int _packAttackLimit = 3;

        [Tooltip("Places of the attack queue this creature takes while it approaches and attacks. A big creature costs more, so fewer others attack beside it. A turn dearer than the whole budget is still given when nobody else holds one.")]
        [Min(1)] [SerializeField] private int _packTurnCost = 1;

        [Tooltip("Distance from the enemy while waiting for a turn, in meters.")]
        [Min(0.1f)] [SerializeField] private float _attackWaitDistance = 4f;

        [Tooltip("Only members this close to the enemy take a turn, in meters. Keep it longer than the waiting distance.")]
        [Min(0.1f)] [SerializeField] private float _attackApproachDistance = 6f;

        [Tooltip("Ticks allowed to approach and begin an attack before giving the turn to someone else. An attack already running keeps its turn until it ends.")]
        [Min(1)] [SerializeField] private int _attackTurnTicks = 90;

        public ushort Id => _id;
        public string SpeciesName => _speciesName;
        public MobFaction Faction => _faction;

        public float Radius => _radius;
        public float Height => _height;
        public float PersonalSpaceRadius => _personalSpaceRadius;
        public float MoveSpeed => _moveSpeed;
        public MobLocomotion Locomotion => _locomotion;
        public bool IsFlying => _locomotion == MobLocomotion.Flying;
        public float HoverHeight => _hoverHeight;
        public float VerticalSpeed => _verticalSpeed;
        public float VerticalAcceleration => _verticalAcceleration;
        public FlightNavigationSettings FlightNavigation => _flightNavigation;
        public float StepHeight => _stepHeight;
        public float StepSpeed => _stepSpeed;
        public float JumpSpeed => _jumpSpeed;
        public bool CanJump => _jumpSpeed > 0f;
        public bool CanSwim => _canSwim;
        public float Acceleration => _acceleration;
        public float BrakingDistance => _brakingDistance;
        public float RestartMargin => _restartMargin;
        public float TurningSpeedShare => _turningSpeedShare;

        /// <summary>Предел поворота корпуса, радианы в секунду; ноль — без предела.</summary>
        public float MaxTurnSpeed => math.radians(_maxTurnDegreesPerSecond);
        public bool HasTurnSpeedLimit => _maxTurnDegreesPerSecond > 0f;
        public MobPathSettings PathSettings => _pathSettings;

        public BodyHitbox Hitbox => new BodyHitbox(_torsoBox, _headBox).WithHeadExtraDamageShare(_headDamageMultiplier - 1f);
        public bool HasStaggerHitbox => _hasStaggerHitbox;

        /// <summary>Коробки оглушения; множитель слабого места — от обычной формы.</summary>
        public BodyHitbox StaggerHitbox => Hitbox.WithBoxes(_staggerTorsoBox, _staggerHeadBox);
        public float KnockbackShare => _knockbackShare;
        public bool IsStaggeredOnlyInWindows => _isStaggeredOnlyInWindows;
        public int WindowStaggerTicks => _windowStaggerTicks;
        public bool CanBeThrown => _canBeThrown;

        /// <summary>Высота опрокидывания формы в воде; ноль сохраняет форму покоя.</summary>
        public float SwimmingHitboxPivotHeight => _swimmingHitboxPivotHeight;
        public float MaxHealth => _maxHealth;
        public IReadOnlyList<MobAttackOption> Attacks => _attacks;
        public float LaterPhaseCooldownShare => _laterPhaseCooldownShare;

        /// <summary>Самая дальняя дистанция начала атаки из таблицы; ноль без атак.</summary>
        public float AttackReach
        {
            get
            {
                float reach = 0f;

                foreach (MobAttackOption option in _attacks)
                {
                    if (option != null)
                        reach = Mathf.Max(reach, option.MaxDistance);
                }

                return reach;
            }
        }
        public MobBehaviourDefinition Behaviour => _behaviour;
        public int PackAttackLimit => _packAttackLimit;
        public int PackTurnCost => _packTurnCost;
        public float AttackWaitDistance => _attackWaitDistance;
        public float AttackApproachDistance => _attackApproachDistance;
        public int AttackTurnTicks => _attackTurnTicks;

        public MobSpeciesDefinition WithMaxTurnDegreesPerSecond(float degrees)
        {
            _maxTurnDegreesPerSecond = degrees;

            return this;
        }

        public MobSpeciesDefinition WithFaction(MobFaction faction)
        {
            _faction = faction;

            return this;
        }

        public MobSpeciesDefinition WithPackAttackLimit(int limit)
        {
            _packAttackLimit = limit;

            return this;
        }

        public MobSpeciesDefinition WithPackTurnCost(int cost)
        {
            _packTurnCost = cost;

            return this;
        }

        /// <summary>Номер ссылки; пустая ссылка даёт ноль, и ноль значит «вида нет».</summary>
        public static ushort IdOf(MobSpeciesDefinition species)
        {
            return species == null ? NO_ID : species.Id;
        }

        public PathAgent ToPathAgent()
        {
            PathAgent agent = _pathSettings.ToAgent(_radius, _height, _stepHeight);
            agent.CanSwim = _canSwim;

            return agent;
        }

        /// <summary>Строка таблицы атак, которой принадлежит действие; у действия не из таблицы её нет.</summary>
        /// <param name="actionId">Номер определения действия (<c>CombatActionState.DefinitionId</c>).</param>
        public bool TryGetAttackOf(ushort actionId, out MobAttackOption attack)
        {
            attack = null;

            foreach (MobAttackOption option in _attacks)
            {
                bool isThisAction = option != null && option.Action != null && option.Action.Id == actionId;

                if (isThisAction)
                {
                    attack = option;

                    return true;
                }
            }

            return false;
        }

        /// <summary>Собирает вид в памяти с одной атакой ближнего боя по умолчанию. Для тестов.</summary>
        /// <remarks>Пустая атака оставляет таблицу пустой.</remarks>
        public static MobSpeciesDefinition Create(ushort id, CombatActionDefinition attack)
        {
            MobSpeciesDefinition species = CreateInstance<MobSpeciesDefinition>();
            species.ApplyForAuthoring(id, string.Empty);

            if (attack != null)
                species.ApplyAttacksForAuthoring(MobAttackOption.Create(attack, MobAttackOption.DEFAULT_MAX_DISTANCE));

            return species;
        }

        public MobSpeciesDefinition WithAttacks(params MobAttackOption[] attacks)
        {
            ApplyAttacksForAuthoring(attacks);

            return this;
        }

        public MobSpeciesDefinition WithLaterPhaseCooldownShare(float share)
        {
            _laterPhaseCooldownShare = share;

            return this;
        }

        public void ApplyForAuthoring(ushort id, string speciesName)
        {
            _id = id;
            _speciesName = speciesName;
        }

        public void ApplyAttacksForAuthoring(params MobAttackOption[] attacks)
        {
            _attacks = new List<MobAttackOption>(attacks);
        }

        public void ApplyBodyForAuthoring(float radius, float height)
        {
            _radius = radius;
            _height = height;
        }

        public void ApplyMovementForAuthoring(float moveSpeed, float stepHeight)
        {
            _moveSpeed = moveSpeed;
            _stepHeight = stepHeight;
        }

        public void ApplyMaxHealthForAuthoring(float maxHealth)
        {
            _maxHealth = maxHealth;
        }

        public void ApplyAttackDistancesForAuthoring(float waitDistance, float approachDistance)
        {
            _attackWaitDistance = waitDistance;
            _attackApproachDistance = approachDistance;
        }

        /// <summary>Ноль выключает личную дистанцию.</summary>
        public void ApplyPersonalSpaceForAuthoring(float radius)
        {
            _personalSpaceRadius = radius;
        }

        /// <summary>Ноль — вид не прыгает.</summary>
        public void ApplyJumpSpeedForAuthoring(float jumpSpeed)
        {
            _jumpSpeed = jumpSpeed;
        }

        public void ApplyCanSwimForAuthoring(bool canSwim)
        {
            _canSwim = canSwim;
        }

        public void ApplyHitboxForAuthoring(BodyBox torso, BodyBox head)
        {
            _torsoBox = torso;
            _headBox = head;
        }

        public void ApplyStaggerHitboxForAuthoring(BodyBox torso, BodyBox head)
        {
            _hasStaggerHitbox = true;
            _staggerTorsoBox = torso;
            _staggerHeadBox = head;
        }

        public MobSpeciesDefinition WithKnockbackShare(float share)
        {
            _knockbackShare = share;

            return this;
        }

        public MobSpeciesDefinition WithStaggerOnlyInWindows(int staggerTicks)
        {
            _isStaggeredOnlyInWindows = true;
            _windowStaggerTicks = staggerTicks;

            return this;
        }

        public MobSpeciesDefinition WithCanBeThrown()
        {
            _canBeThrown = true;

            return this;
        }

        public MobSpeciesDefinition WithHeadDamageMultiplier(float multiplier)
        {
            _headDamageMultiplier = multiplier;

            return this;
        }

        public void ApplySwimmingHitboxForAuthoring(float pivotHeight)
        {
            _swimmingHitboxPivotHeight = pivotHeight;
        }

        public void ApplyBehaviourForAuthoring(MobBehaviourDefinition behaviour)
        {
            _behaviour = behaviour;
        }

        public void ApplyPathSettingsForAuthoring(MobPathSettings pathSettings)
        {
            _pathSettings = pathSettings;
        }

        public void ApplyFlightForAuthoring(float hoverHeight, float verticalSpeed, float verticalAcceleration)
        {
            _locomotion = MobLocomotion.Flying;
            _hoverHeight = hoverHeight;
            _verticalSpeed = verticalSpeed;
            _verticalAcceleration = verticalAcceleration;
        }

        public void ApplyFlightNavigationForAuthoring(FlightNavigationSettings settings)
        {
            _flightNavigation = settings;
        }
    }
}
