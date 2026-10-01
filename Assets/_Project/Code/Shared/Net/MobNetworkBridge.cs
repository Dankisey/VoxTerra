using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Мост между сетевым объектом существа и его сущностью: возит зрителям то, что посчитал сервер.</summary>
    /// <remarks>
    /// Существо никто не предсказывает: симуляция у сервера, позицию и поворот возит
    /// <c>NetworkTransform</c> с серверным авторитетом, а здесь — то, чего он не возит: номер,
    /// вид, тело, здоровье, текущее действие и защиты, по которым косметика попадания обязана
    /// решать так же, как сервер. Логики нет: поля пишет серверный слой синхронизации.
    ///
    /// Zenject в объекты FishNet не внедряет, поэтому сущность мост получает в <see cref="LinkEntity"/>.
    /// Порядок и имена синхронизируемых полей держит кодогенерация FishNet — не переставлять.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class MobNetworkBridge : NetworkBehaviour
    {
        private const float NEUTRAL_DAMAGE_MULTIPLIER = 1f;

        /// <remarks>Выдаёт его <c>NetworkIdAllocator</c> сервера до спавна: <c>ObjectId</c> FishNet — другое пространство номеров.</remarks>
        private readonly SyncVar<uint> _networkId = new SyncVar<uint>();
        private readonly SyncVar<ushort> _speciesId = new SyncVar<ushort>();
        private readonly SyncVar<MovementBody> _body = new SyncVar<MovementBody>();
        private readonly SyncVar<byte> _teamId = new SyncVar<byte>();

        /// <remarks>Здоровье едет ради полоски над недавно ударенным: зритель другого источника не имеет.</remarks>
        private readonly SyncVar<float> _health = new SyncVar<float>();
        private readonly SyncVar<float> _maxHealth = new SyncVar<float>();
        private readonly SyncVar<bool> _isDead = new SyncVar<bool>();

        /// <remarks>
        /// Тик в общей оси сети, как и <c>TimeManager.Tick</c> зрителя: сравнивать их можно напрямую.
        /// По нему полоска здоровья знает, давно ли по существу попали.
        /// </remarks>
        private readonly SyncVar<uint> _lastDamagedTick = new SyncVar<uint>();

        /// <remarks>Без срока косметика катаны рисовала бы цифры по существу, которое урона не получит.</remarks>
        private readonly SyncVar<uint> _invulnerableUntilTick = new SyncVar<uint>();

        /// <remarks>Метку и бафы цифра попадания обязана знать так же, как у игроков. Единица — «множителя нет».</remarks>
        private readonly SyncVar<float> _damageDealtMultiplier = new SyncVar<float>(NEUTRAL_DAMAGE_MULTIPLIER);
        private readonly SyncVar<float> _damageTakenMultiplier = new SyncVar<float>(NEUTRAL_DAMAGE_MULTIPLIER);

        /// <remarks>
        /// Телеграф атаки едет обычной синхронизацией (решение плана 11): длинные замахи с поправкой
        /// на пинг нужны только боссам. Тик начала фазы — в общей оси сети.
        /// </remarks>
        private readonly SyncVar<ushort> _actionId = new SyncVar<ushort>();
        private readonly SyncVar<ushort> _actionDefinitionId = new SyncVar<ushort>();
        private readonly SyncVar<byte> _actionPhase = new SyncVar<byte>();
        private readonly SyncVar<uint> _phaseStartedAtTick = new SyncVar<uint>();

        private GameEntity _entity;

        /// <summary>Идентификатор сущности, выданный сервером. Ноль до того, как он приехал.</summary>
        public uint NetworkId => _networkId.Value;

        /// <summary>Номер вида; ноль — вид ещё не приехал, и тело собирать не из чего.</summary>
        public ushort SpeciesId => _speciesId.Value;

        public MovementBody Body => _body.Value;
        public float Health => _health.Value;
        public float MaxHealth => _maxHealth.Value;
        public bool IsDead => _isDead.Value;
        public uint LastDamagedTick => _lastDamagedTick.Value;

        public ushort ActionId => _actionId.Value;
        public ushort ActionDefinitionId => _actionDefinitionId.Value;
        public CombatActionPhase ActionPhase => (CombatActionPhase)_actionPhase.Value;
        public uint PhaseStartedAtTick => _phaseStartedAtTick.Value;

        /// <summary>Сторона существа для косметики: команда из поля, PvP у существа нет.</summary>
        public CombatParty Party => CombatParty.Creature(_teamId.Value);

        public bool IsInvulnerable(uint tick)
        {
            return CombatInvulnerability.IsInvulnerableAt(_invulnerableUntilTick.Value, tick);
        }

        /// <summary>Связывает сетевой объект с сущностью: серверной у сервера, зеркалом у клиента.</summary>
        public void LinkEntity(GameEntity entity)
        {
            _entity = entity;

            SyncedFieldWriter.WriteNetworkId(_entity, _networkId.Value);
            WriteSyncedDamageMultipliers();
        }

        /// <remarks>Зовёт фабрика до спавна, чтобы номер уехал вместе с объектом.</remarks>
        public void WriteNetworkId(uint networkId)
        {
            _networkId.Value = networkId;
            SyncedFieldWriter.WriteNetworkId(_entity, networkId);
        }

        /// <summary>Вид, тело и команда. Зовёт сервер один раз, до спавна.</summary>
        public void WriteIdentity(ushort speciesId, MovementBody body, byte teamId)
        {
            _speciesId.Value = speciesId;
            _body.Value = body;
            _teamId.Value = teamId;
        }

        public void WriteHealth(float current, float max, bool isDead, uint lastDamagedTick)
        {
            _health.Value = current;
            _maxHealth.Value = max;
            _isDead.Value = isDead;
            _lastDamagedTick.Value = lastDamagedTick;
        }

        public void WriteAction(CombatActionState action)
        {
            _actionId.Value = action.ActionId;
            _actionDefinitionId.Value = action.DefinitionId;
            _actionPhase.Value = action.PhaseIndex;
            _phaseStartedAtTick.Value = action.PhaseStartedAtTick;
        }

        public void WriteDefences(uint invulnerableUntilTick, float damageDealtMultiplier, float damageTakenMultiplier)
        {
            _invulnerableUntilTick.Value = invulnerableUntilTick;
            _damageDealtMultiplier.Value = damageDealtMultiplier;
            _damageTakenMultiplier.Value = damageTakenMultiplier;
        }

        private void Awake()
        {
            _networkId.OnChange += OnNetworkIdChanged;
            _damageDealtMultiplier.OnChange += OnDamageMultiplierChanged;
            _damageTakenMultiplier.OnChange += OnDamageMultiplierChanged;
        }

        private void OnDestroy()
        {
            _networkId.OnChange -= OnNetworkIdChanged;
            _damageDealtMultiplier.OnChange -= OnDamageMultiplierChanged;
            _damageTakenMultiplier.OnChange -= OnDamageMultiplierChanged;
        }

        private void OnNetworkIdChanged(uint previous, uint next, bool asServer)
        {
            SyncedFieldWriter.WriteNetworkId(_entity, next);
        }

        private void OnDamageMultiplierChanged(float previous, float next, bool asServer)
        {
            WriteSyncedDamageMultipliers();
        }

        /// <remarks>Два поля пишутся одним компонентом и только в зеркало клиента: на сервере есть сами статы.</remarks>
        private void WriteSyncedDamageMultipliers()
        {
            SyncedFieldWriter.WriteDamageMultipliers(_entity, _damageDealtMultiplier.Value, _damageTakenMultiplier.Value);
        }
    }
}
