using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.World;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Мост между сетевым объектом игрока и его сущностью в Entitas. Он же — точка,
    /// в которой работает клиентское предсказание.
    /// </summary>
    /// <remarks>
    /// Игровой логики здесь нет: шаг считает <see cref="PlayerSimulationStep"/>, мост его только зовёт.
    /// У владельца <see cref="Move"/> считает тик наперёд, на сервере — по пришедшей команде;
    /// сервер рассылает <see cref="PlayerReconcileSnapshot"/>, и FishNet при расхождении откатывает
    /// владельца и переигрывает тики. Зритель ничего не предсказывает: чужих игроков возит
    /// <c>NetworkTransform</c>.
    ///
    /// Zenject в объекты FishNet не внедряет, поэтому всё нужное мост получает в <see cref="LinkEntity"/>.
    /// Порядок и имена синхронизируемых полей и RPC держит кодогенерация FishNet — не переставлять.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayerNetworkBridge : NetworkBehaviour
    {
        public event System.Action<ProjectileVisualMessage> ProjectileSpawned;
        public event System.Action<uint, uint> ProjectileCancelled;

        /// <remarks>
        /// Предсказанного варианта у зоны нет: ловушку ставит серверная зона по упавшему снаряду,
        /// и рисовать область заранее значило бы показать её там, где снаряд ещё не упал.
        /// </remarks>
        public event System.Action<ZoneVisualMessage> ZoneSpawned;
        public event System.Action<uint> ZoneRemoved;

        private const float NEUTRAL_DAMAGE_MULTIPLIER = 1f;

        /// <remarks><c>Vector3</c>, а не <c>float3</c>: у FishNet для него есть готовый сериализатор.</remarks>
        private readonly SyncVar<Vector3> _velocity = new SyncVar<Vector3>();
        private readonly SyncVar<bool> _isGrounded = new SyncVar<bool>();
        private readonly SyncVar<MovementBody> _body = new SyncVar<MovementBody>();

        /// <summary><c>x</c> — курс, <c>y</c> — наклон взгляда, оба в радианах.</summary>
        /// <remarks>
        /// Нужен зрителю, чтобы повернуть чужому персонажу голову. Едет намерение, а не угол головы:
        /// пределы доворота — данные клиента. Два угла одним полем, потому что меняются вместе.
        /// </remarks>
        private readonly SyncVar<Vector2> _look = new SyncVar<Vector2>();

        /// <remarks>Отдельно от габаритов: те едут один раз, а внешность меняется по запросу игрока.</remarks>
        private readonly SyncVar<AppearanceSet> _appearance = new SyncVar<AppearanceSet>();

        /// <remarks>
        /// Едет готовый флаг боевого режима, а не «до тика N»: <c>LocalTick</c> у каждой машины свой,
        /// и сравнить чужую границу со своим тиком нельзя. Граница и тик в одной оси только
        /// внутри <see cref="Move"/> — там флаг и считается. Владелец берёт оба значения из сущности.
        /// </remarks>
        private readonly SyncVar<ushort> _equippedWeaponId = new SyncVar<ushort>();
        private readonly SyncVar<bool> _isInCombatMode = new SyncVar<bool>();

        /// <remarks>
        /// Команда и PvP едут полями: у зрителя серверной сущности нет, а знать, кто с кем воюет,
        /// нужно всем. Менять их вправе только сервер.
        /// </remarks>
        private readonly SyncVar<byte> _teamId = new SyncVar<byte>();

        /// <remarks>
        /// Выдаёт его <c>NetworkIdAllocator</c> сервера, и вывести его клиенту неоткуда:
        /// <c>ObjectId</c> FishNet — другое пространство номеров.
        /// </remarks>
        private readonly SyncVar<uint> _networkId = new SyncVar<uint>();
        private readonly SyncVar<bool> _isPvPEnabled = new SyncVar<bool>();
        private readonly SyncVar<bool> _isDead = new SyncVar<bool>();

        /// <remarks>
        /// Косметику попадания рисует клиент, а про урон решает сервер: без этого срока клиент
        /// рисовал бы цифры в защите появления и в кадрах рывка.
        /// </remarks>
        private readonly SyncVar<uint> _invulnerableUntilTick = new SyncVar<uint>();
        private readonly SyncVar<uint> _parryUntilTick = new SyncVar<uint>();

        /// <remarks>
        /// Пойманный удар обнуляет срок окна тем же тиком, и без этого поля предсказание, судящее
        /// удар после сервера, — хост — рисовало бы попадание рядом с искрами.
        /// </remarks>
        private readonly SyncVar<uint> _parryCaughtAtTick = new SyncVar<uint>();

        /// <remarks>Владелец тоже берёт его отсюда: невидимость выдаёт сервер, предсказывать нечего.</remarks>
        private readonly SyncVar<uint> _invisibleUntilTick = new SyncVar<uint>();

        /// <remarks>Метку рисует обводка, и видеть её обязан прежде всего тот, кто её поставил.</remarks>
        private readonly SyncVar<uint> _markedUntilTick = new SyncVar<uint>();

        /// <remarks>
        /// Итоговые множители урона. Цифру попадания клиент рисует сам, а статов у его зеркал нет:
        /// без этих полей цифра не знала бы ни клича бьющего, ни метки цели. Единица — «множителя нет».
        /// </remarks>
        private readonly SyncVar<float> _damageDealtMultiplier = new SyncVar<float>(NEUTRAL_DAMAGE_MULTIPLIER);
        private readonly SyncVar<float> _damageTakenMultiplier = new SyncVar<float>(NEUTRAL_DAMAGE_MULTIPLIER);

        /// <remarks>
        /// Фаза, номер действия, удар в связке и счётчик запусков едут вместе: по одной фазе
        /// замах катаны неотличим от замаха способности, а второй удар — от продолжения первого.
        /// Меняются они раз на действие, а не на тик.
        /// </remarks>
        private readonly SyncVar<byte> _actionPhase = new SyncVar<byte>();
        private readonly SyncVar<ushort> _actionId = new SyncVar<ushort>();
        private readonly SyncVar<byte> _actionComboIndex = new SyncVar<byte>();
        private readonly SyncVar<uint> _actionInstanceId = new SyncVar<uint>();

        /// <remarks>
        /// Набор назначает сервер, из каталога его не вывести: по сети едет только номер слота,
        /// и раскладывать его обратно обязан этот набор. Три поля вместо структуры — чтобы
        /// не писать своему типу сериализатор и компаратор.
        /// </remarks>
        private readonly SyncVar<ushort> _abilityOneId = new SyncVar<ushort>();
        private readonly SyncVar<ushort> _abilityTwoId = new SyncVar<ushort>();
        private readonly SyncVar<ushort> _abilityThreeId = new SyncVar<ushort>();

        private readonly PredictedProjectileBuilder _predictedProjectile = new PredictedProjectileBuilder();
        private readonly System.Collections.Generic.List<ProjectileVisualMessage> _predictedProjectileMessages = new System.Collections.Generic.List<ProjectileVisualMessage>();

        private GameEntity _entity;
        private IWorld _world;
        private MovementSettings _settings;
        private BridgeCombatContent _content = BridgeCombatContent.Unlinked;
        private BridgeAimTargetFilter _aimTargets;
        private IPlayerInputSource _inputSource;
        private LastKnownInput _lastKnownInput;

        public uint CombatModeUntilTick => HasLiveEntity && _entity.hasCombatModeUntilTick
            ? _entity.combatModeUntilTick.Value
            : 0u;

        public ushort EquippedWeaponId => IsOwnerPredicted && _entity.hasEquippedWeaponId
            ? _entity.equippedWeaponId.Value
            : _equippedWeaponId.Value;

        /// <summary>Некому сгладить этого персонажа между тиками, кроме самого отображения.</summary>
        /// <remarks>
        /// Так только на хосте у чужого игрока: <c>NetworkTransform</c> на сервере не интерполирует,
        /// а смузер предсказания без state forwarding работает лишь у контроллера
        /// (<c>TransformTickSmoother.CanSmooth</c>).
        /// </remarks>
        public bool NeedsOwnSmoothing => IsServerStarted && IsOwner == false;

        /// <summary>Зафиксированный в момент нажатия курс текущего рывка.</summary>
        public float DodgeYaw => HasLiveEntity && _entity.hasCombatActionState
            ? _entity.combatActionState.Value.LockedYaw
            : 0f;

        public CombatActionPhase VisibleActionPhase => IsOwnerPredicted && _entity.hasCombatActionState
            ? (CombatActionPhase)_entity.combatActionState.Value.PhaseIndex
            : (CombatActionPhase)_actionPhase.Value;

        /// <summary>Способности этого игрока по слотам. Пустой слот — обычное состояние.</summary>
        public AbilitySlots Abilities => _content.AbilitiesOf(_entity);

        /// <summary>Идентификатор сущности, выданный сервером. Ноль до того, как мост связан.</summary>
        public uint NetworkId => IsLinked && _entity.hasNetworkId
            ? _entity.networkId.Value
            : _networkId.Value;

        public bool IsDead => IsOwnerPredicted
            ? _entity.isDead
            : _isDead.Value;

        /// <summary>До какого тика игрока нельзя ранить. Ноль означает «можно всегда».</summary>
        public uint InvulnerableUntilTick => _invulnerableUntilTick.Value;

        public uint ParryUntilTick => _parryUntilTick.Value;

        public uint InvisibleUntilTick => _invisibleUntilTick.Value;

        /// <summary><c>x</c> — курс взгляда без свёртки в один оборот, <c>y</c> — наклон.</summary>
        /// <remarks>
        /// Там, где сущность считается здесь же, углы берутся из неё. Зрителю они приезжают полем
        /// и отстают на ту же дорогу, что и позиция.
        /// </remarks>
        public float2 Look
        {
            get
            {
                bool hasFreshInput = HasLiveEntity && _entity.isPredictedMovement && _entity.hasInput;

                if (hasFreshInput)
                    return new float2(_entity.input.Value.Yaw, _entity.input.Value.Pitch);

                return new float2(_look.Value.x, _look.Value.y);
            }
        }

        /// <summary>Стоит ли персонаж на опоре, как это посчитала симуляция.</summary>
        /// <remarks>
        /// Выводить это отображению щупом вниз нельзя: щуп находит землю за метр до касания,
        /// и присед от приземления случается в воздухе.
        /// </remarks>
        public bool IsGrounded
        {
            get
            {
                bool isSimulatedHere = HasLiveEntity && _entity.isPredictedMovement;

                if (isSimulatedHere)
                    return _entity.isGrounded;

                return _isGrounded.Value;
            }
        }

        /// <summary>Габариты и подвижность, как их прислал сервер: из высоты выводится масштаб модели.</summary>
        public MovementBody Body => _body.Value;

        /// <remarks>
        /// Отображение читает внешность отсюда, а не из сущности: у зрителя сущности чужого
        /// персонажа может не быть, а сетевой объект есть всегда.
        /// </remarks>
        public AppearanceSet Appearance => _appearance.Value;

        private bool HasLiveEntity => _entity != null && _entity.isEnabled;

        /// <remarks>
        /// Проверка на владельца, а не на <c>isPredictedMovement</c>: на хосте этот тег стоит
        /// у всех игроков, и хост читал бы чужое состояние в своей оси времени.
        /// </remarks>
        private bool IsOwnerPredicted => IsOwner && HasLiveEntity && _entity.isPredictedMovement;

        private bool IsLinked => HasLiveEntity && _entity.hasCombatActionState;

        /// <remarks>
        /// Сущность должна быть предсказываемой — иначе её двигают системы, и второй расчёт дал бы
        /// двойную скорость. Габариты должны приехать — иначе коробка вырождается. И считать вправе
        /// только сервер и владелец.
        /// </remarks>
        private bool ShouldPredictHere
        {
            get
            {
                if (HasLiveEntity == false || _entity.isPredictedMovement == false)
                    return false;

                if (_body.Value.Height <= 0f)
                    return false;

                return IsServerStarted || IsOwner;
            }
        }

        /// <remarks>
        /// На хосте мост связан с настоящей серверной сущностью, и эхо поля затёрло бы результат
        /// симуляции; у владельца состояние ведёт предсказание. Писать приехавшее можно только
        /// в зеркало чужого персонажа.
        /// </remarks>
        private bool IsLinkedToOtherPlayerMirror => HasLiveEntity
            && _entity.isClientMirror
            && _entity.isPredictedMovement == false;

        private AbilityLoadout SyncedLoadout => new AbilityLoadout(
            _abilityOneId.Value,
            _abilityTwoId.Value,
            _abilityThreeId.Value
        );

        /// <summary>Включён ли у игрока боевой режим. По нему же оружие вынуто или убрано.</summary>
        /// <remarks>
        /// Тик осмыслен только у владельца — у него он в той же оси, что и граница режима.
        /// Остальным отдаётся присланный сервером флаг, а тик сознательно не используется.
        /// </remarks>
        public bool IsInCombatMode(uint tick)
        {
            return IsOwnerPredicted
                ? Combat.CombatModeRules.IsActive(CombatModeUntilTick, tick)
                : _isInCombatMode.Value;
        }

        public bool IsDodging(uint tick)
        {
            bool hasAction = HasLiveEntity && _entity.hasCombatActionState;

            if (hasAction == false)
                return false;

            CombatActionState action = _entity.combatActionState.Value;

            return action.ActionId == (ushort)CombatActionId.Dodge && tick < action.PhaseEndsAtTick;
        }

        /// <summary>
        /// Начавшееся действие для отображения. Возвращает <c>false</c>, когда действия нет.
        /// </summary>
        /// <remarks>
        /// Стартовый тик получает только владелец: номер тика имеет смысл лишь в оси того, кто
        /// его посчитал. Зритель начинает движение со своего текущего тика — это опоздание
        /// на половину RTT, а не разъехавшаяся анимация.
        /// </remarks>
        public bool TryGetVisibleAction(out VisibleCombatAction action)
        {
            if (IsOwnerPredicted && _entity.hasCombatActionState)
            {
                CombatActionState state = _entity.combatActionState.Value;

                action = new VisibleCombatAction(
                    state.ActionId,
                    state.ComboIndex,
                    state.ActionInstanceId,
                    state.ActionStartedAtTick,
                    true,
                    state.PhaseIndex,
                    state.PhaseStartedAtTick,
                    state.PhaseEndsAtTick
                );

                return state.ActionId != (ushort)CombatActionId.None;
            }

            action = new VisibleCombatAction(
                _actionId.Value,
                _actionComboIndex.Value,
                _actionInstanceId.Value,
                0u,
                false,
                _actionPhase.Value
            );

            return _actionId.Value != (ushort)CombatActionId.None;
        }

        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            actionId = 0;
            phaseIndex = 0;
            comboIndex = 0;
            lockedYaw = 0f;

            bool hasAction = HasLiveEntity && _entity.hasCombatActionState;

            if (hasAction == false)
                return false;

            CombatActionState action = _entity.combatActionState.Value;
            actionId = action.ActionId;
            phaseIndex = action.PhaseIndex;
            comboIndex = action.ComboIndex;
            lockedYaw = action.LockedYaw;

            return true;
        }

        /// <summary>Отдаёт отладочному оверлею то же состояние, что мост кладёт в reconcile.</summary>
        /// <remarks>
        /// Второго источника чисел для HUD быть не должно. Числа — в оси тиков владельца,
        /// поэтому сравнивать их со своим тиком можно только у своего персонажа.
        /// </remarks>
        public bool TryGetSimulationState(out PlayerSimulationState state)
        {
            state = default(PlayerSimulationState);

            if (IsLinked == false)
                return false;

            state = PlayerEntityStateCopier.Read(_entity);

            return true;
        }

        /// <remarks>В предсказываемый снимок они не входят: команду и флаг меняет только сервер.</remarks>
        public bool TryGetTeam(out byte teamId, out bool isPvPEnabled)
        {
            teamId = _teamId.Value;
            isPvPEnabled = _isPvPEnabled.Value;

            return IsSpawned;
        }

        public bool IsInvulnerable(uint tick)
        {
            return Gameplay.Features.Health.CombatInvulnerability.IsInvulnerableAt(_invulnerableUntilTick.Value, tick);
        }

        public bool IsInvisible(uint tick)
        {
            return tick < _invisibleUntilTick.Value;
        }

        public bool IsMarked(uint tick)
        {
            return tick < _markedUntilTick.Value;
        }

        /// <remarks>Открыто ли окно сейчас — вопрос обводки: пойманный удар её гасит.</remarks>
        public bool IsParrying(uint tick)
        {
            return Gameplay.Features.Health.ParryWindowRules.IsOpenAt(_parryUntilTick.Value, tick);
        }

        /// <remarks>
        /// Вопрос предсказанного удара, а не обводки: окно, поймавшее этот самый удар, уже закрыто,
        /// а удар всё равно отбит.
        /// </remarks>
        public bool IsStrikeParriedAt(uint strikeTick)
        {
            return Gameplay.Features.Health.ParryWindowRules.IsStrikeParriedAt(
                _parryUntilTick.Value,
                _parryCaughtAtTick.Value,
                strikeTick
            );
        }

        /// <summary>
        /// Связывает сетевой объект с сущностью и даёт мосту всё, что нужно шагу.
        /// </summary>
        /// <remarks>
        /// Мир и настройки обязаны быть теми же экземплярами, что видят системы: на хосте сервер
        /// и клиент живут в одном процессе и считают по одному миру.
        /// </remarks>
        public void LinkEntity(
            GameEntity entity,
            IWorld world,
            MovementSettings settings,
            CombatCatalog catalog
        )
        {
            _entity = entity;
            _world = world;
            _settings = settings;
            _content = new BridgeCombatContent(catalog);
            _aimTargets = new BridgeAimTargetFilter(this);

            SyncedFieldWriter.WriteBody(_entity, _body.Value);
            SyncedFieldWriter.WriteNetworkId(_entity, _networkId.Value);
            SyncedFieldWriter.WriteAbilityLoadout(_entity, SyncedLoadout);
            WriteSyncedDamageMultipliers();
            TryBecomePredicted();
        }

        /// <summary>Задаёт источник ввода. Ставится только на своём объекте и только на клиенте.</summary>
        /// <remarks>
        /// Мост забирает ввод сам, в нужный момент тика: иначе ввод зависел бы от порядка подписки
        /// на <c>OnTick</c> и мог опоздать на тик.
        /// </remarks>
        public void SetInputSource(IPlayerInputSource inputSource)
        {
            _inputSource = inputSource;
        }

        /// <summary>Рассылает команду и флаг PvP. Зовёт только сервер.</summary>
        public void WriteTeam(byte teamId, bool isPvPEnabled)
        {
            _teamId.Value = teamId;
            _isPvPEnabled.Value = isPvPEnabled;
        }

        /// <remarks>Зовёт фабрика игроков до спавна, чтобы номер уехал вместе с объектом.</remarks>
        public void WriteNetworkId(uint networkId)
        {
            _networkId.Value = networkId;
            SyncedFieldWriter.WriteNetworkId(_entity, networkId);
        }

        /// <remarks>
        /// Зовёт только сервер, до спавна. Зеркало клиента создаётся раньше, чем приезжают поля,
        /// и набор до него довозит <c>OnChange</c>.
        /// </remarks>
        public void WriteAbilityLoadout(AbilityLoadout loadout)
        {
            _abilityOneId.Value = loadout.FirstId;
            _abilityTwoId.Value = loadout.SecondId;
            _abilityThreeId.Value = loadout.ThirdId;

            SyncedFieldWriter.WriteAbilityLoadout(_entity, SyncedLoadout);
        }

        /// <summary>Кладёт посчитанное сервером состояние в поля для зрителей.</summary>
        /// <remarks>
        /// Едут компоненты симуляции, а не «состояние анимации»: «идёт он или бежит» решает клиент.
        /// </remarks>
        public void WriteSimulationState(
            float3 velocity,
            bool isGrounded,
            float2 look,
            bool isDead,
            uint invulnerableUntilTick,
            uint parryUntilTick,
            uint parryCaughtAtTick,
            uint invisibleUntilTick,
            uint markedUntilTick,
            float damageDealtMultiplier,
            float damageTakenMultiplier
        )
        {
            _velocity.Value = velocity;
            _isGrounded.Value = isGrounded;
            _look.Value = new Vector2(look.x, look.y);
            _isDead.Value = isDead;
            _invulnerableUntilTick.Value = invulnerableUntilTick;
            _parryUntilTick.Value = parryUntilTick;
            _parryCaughtAtTick.Value = parryCaughtAtTick;
            _invisibleUntilTick.Value = invisibleUntilTick;
            _markedUntilTick.Value = markedUntilTick;
            _damageDealtMultiplier.Value = damageDealtMultiplier;
            _damageTakenMultiplier.Value = damageTakenMultiplier;
        }

        /// <summary>Рассылает габариты и подвижность. Зовёт сервер один раз, при спавне.</summary>
        public void WriteBody(MovementBody body)
        {
            _body.Value = body;
            SyncedFieldWriter.WriteBody(_entity, body);
        }

        /// <summary>Рассылает внешность. Зовёт только сервер — при спавне и при смене.</summary>
        /// <remarks>
        /// В сущность мост её не кладёт и не проверяет: компонент внешности ведёт
        /// <c>AppearanceAuthority</c>, у которой есть и каталог, и сущность.
        /// </remarks>
        public void WriteAppearance(AppearanceSet appearance)
        {
            _appearance.Value = appearance;
        }

        /// <remarks>Зовёт серверный sync-слой, когда сущность стрелы уже создана симуляцией.</remarks>
        public void BroadcastProjectileSpawn(ProjectileVisualMessage message)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeProjectileSpawn(message);
        }

        /// <summary>Убирает стрелу после попадания, стены, истечения или отказа сервера.</summary>
        public void BroadcastProjectileCancel(uint sourceNetworkId, uint predictionKey)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeProjectileCancel(sourceNetworkId, predictionKey);
        }

        /// <remarks>
        /// Своего сетевого объекта у зоны нет, поэтому она едет через мост хозяина: его обзервёры —
        /// ровно те, кому она интересна.
        /// </remarks>
        public void BroadcastZoneSpawn(ZoneVisualMessage message)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeZoneSpawn(message);
        }

        public void BroadcastZoneRemoved(uint key)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeZoneRemoved(key);
        }

        /// <summary>Досылает уже стоящую зону тому, чей это мост.</summary>
        /// <remarks>
        /// Подключившийся позже разового сообщения не застал. Шлёт его собственный мост, потому что
        /// свой объект наблюдает каждый, а объект поставившего зону — не всякий.
        /// </remarks>
        public void SendZoneSnapshot(ZoneVisualMessage message)
        {
            bool hasValidOwner = Owner != null && Owner.IsValid;

            if (IsServerStarted == false || hasValidOwner == false)
                return;

            ReceiveZoneSnapshot(Owner, message);
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();

            TimeManager.OnTick += OnTick;
            TimeManager.OnPostTick += OnPostTick;
        }

        /// <remarks>До <c>OnStartClient</c> спрашивать «мой ли это объект» рано: владелец ещё не назначен.</remarks>
        public override void OnStartClient()
        {
            base.OnStartClient();

            TryBecomePredicted();
        }

        public override void OnStopNetwork()
        {
            TimeManager.OnTick -= OnTick;
            TimeManager.OnPostTick -= OnPostTick;

            base.OnStopNetwork();
        }

        /// <summary>Снимает состояние для сверки. FishNet зовёт это на сервере после тика.</summary>
        public override void CreateReconcile()
        {
            if (IsServerStarted == false || ShouldPredictHere == false)
                return;

            PlayerSimulationState state = PlayerEntityStateCopier.Read(_entity);
            PlayerReconcileSnapshot snapshot = new PlayerReconcileSnapshot(TimeManager.LocalTick, state);

            Reconcile(snapshot);
        }

        private void Awake()
        {
            _velocity.OnChange += OnVelocityChanged;
            _isGrounded.OnChange += OnGroundedChanged;
            _body.OnChange += OnBodyChanged;
            _networkId.OnChange += OnNetworkIdChanged;
            _abilityOneId.OnChange += OnAbilitySlotChanged;
            _abilityTwoId.OnChange += OnAbilitySlotChanged;
            _abilityThreeId.OnChange += OnAbilitySlotChanged;
            _damageDealtMultiplier.OnChange += OnDamageMultiplierChanged;
            _damageTakenMultiplier.OnChange += OnDamageMultiplierChanged;
        }

        private void OnDestroy()
        {
            _velocity.OnChange -= OnVelocityChanged;
            _isGrounded.OnChange -= OnGroundedChanged;
            _body.OnChange -= OnBodyChanged;
            _networkId.OnChange -= OnNetworkIdChanged;
            _abilityOneId.OnChange -= OnAbilitySlotChanged;
            _abilityTwoId.OnChange -= OnAbilitySlotChanged;
            _abilityThreeId.OnChange -= OnAbilitySlotChanged;
            _damageDealtMultiplier.OnChange -= OnDamageMultiplierChanged;
            _damageTakenMultiplier.OnChange -= OnDamageMultiplierChanged;
        }

        /// <summary>Один тик персонажа: у владельца наперёд и при переигрывании, на сервере — по команде.</summary>
        /// <remarks>
        /// Всё, что окажется здесь мимо <see cref="PlayerSimulationStep"/>, сервер и клиент посчитают
        /// по-разному.
        /// </remarks>
        [Replicate]
        private void Move(InputCommand input, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (ShouldPredictHere == false)
                return;

            input = WithKnownLook(input, state);

            // Команда кладётся в сущность ради слоя синхронизации: оттуда зритель узнаёт взгляд.
            // Система движения по вводу предсказываемые сущности пропускает.
            _entity.ReplaceInput(input);

            PlayerSimulationState current = PlayerEntityStateCopier.Read(_entity);
            AbilitySlots abilities = _content.AbilitiesOf(_entity);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                current,
                input,
                _body.Value,
                _world,
                _settings,
                _content.Dodge,
                _content.Katana,
                _content.Bow,
                abilities,
                _content.InputBufferTicks,
                _aimTargets
            );

            PlayerEntityStateCopier.Write(_entity, result);
            WriteTransform(result.Movement.Position, result.Movement.Rotation);
            PublishPredictedProjectile(result, input, state);
            WriteCombatViewState(result, input, state);
        }

        /// <summary>Возвращает предсказанное состояние к серверному; дальше FishNet переигрывает сам.</summary>
        [Reconcile]
        private void Reconcile(PlayerReconcileSnapshot snapshot, Channel channel = Channel.Unreliable)
        {
            if (ShouldPredictHere == false)
                return;

            PlayerSimulationState state = snapshot.ToState();

            PlayerEntityStateCopier.Write(_entity, state);

            WriteTransform(state.Movement.Position, state.Movement.Rotation);
        }

        [ObserversRpc(RunLocally = true)]
        private void ReceiveAuthoritativeProjectileSpawn(ProjectileVisualMessage message, Channel channel = Channel.Reliable)
        {
            ProjectileSpawned?.Invoke(message);
        }

        [ObserversRpc(RunLocally = true)]
        private void ReceiveAuthoritativeProjectileCancel(
            uint sourceNetworkId,
            uint predictionKey,
            Channel channel = Channel.Reliable
        )
        {
            ProjectileCancelled?.Invoke(sourceNetworkId, predictionKey);
        }

        [ObserversRpc(RunLocally = true)]
        private void ReceiveAuthoritativeZoneSpawn(ZoneVisualMessage message, Channel channel = Channel.Reliable)
        {
            ZoneSpawned?.Invoke(message);
        }

        [ObserversRpc(RunLocally = true)]
        private void ReceiveAuthoritativeZoneRemoved(uint key, Channel channel = Channel.Reliable)
        {
            ZoneRemoved?.Invoke(key);
        }

        [TargetRpc(RunLocally = true)]
        private void ReceiveZoneSnapshot(
            NetworkConnection connection,
            ZoneVisualMessage message,
            Channel channel = Channel.Reliable
        )
        {
            ZoneSpawned?.Invoke(message);
        }

        private void OnTick()
        {
            Move(ReadInput());
        }

        private void OnPostTick()
        {
            CreateReconcile();
        }

        /// <summary>Снимает намерение владельца и переводит заявленный тик в общую ось сети.</summary>
        /// <remarks>
        /// Перевести может только владелец: <c>LocalTickToTick</c> на сервере вырождается в тождество.
        /// <c>Tick</c> остаётся локальным — по нему FishNet сопоставляет reconcile, — поэтому
        /// «сейчас» внутри симуляции это <c>ClaimedTick</c>.
        /// </remarks>
        private InputCommand ReadInput()
        {
            if (IsOwner == false || _inputSource == null)
                return default(InputCommand);

            InputCommand command = _inputSource.ReadCommand(TimeManager.LocalTick);
            command.ClaimedTick = TimeManager.LocalTickToTick(command.Tick);

            return command;
        }

        /// <summary>Достраивает команду, которой на самом деле не было, — см. <see cref="LastKnownInput"/>.</summary>
        private InputCommand WithKnownLook(InputCommand input, ReplicateState state)
        {
            if (state.ContainsCreated())
            {
                _lastKnownInput.Remember(input);

                return input;
            }

            return _lastKnownInput.Filled(input);
        }

        /// <summary>Рассылает зрителям оружие, боевой режим и действие, посчитанные в этом тике.</summary>
        /// <remarks>
        /// Только сервер и только по настоящей команде: у переигрывания и достроенной команды
        /// номер тика не тот, за который отвечает результат.
        /// </remarks>
        private void WriteCombatViewState(PlayerSimulationState result, InputCommand input, ReplicateState state)
        {
            if (IsServerStarted == false || state.ContainsCreated() == false)
                return;

            _equippedWeaponId.Value = result.EquippedWeaponId;
            _isInCombatMode.Value = Combat.CombatModeRules.IsActive(result.CombatModeUntilTick, input.ClaimedTick);
            _actionPhase.Value = result.Action.PhaseIndex;
            _actionId.Value = result.Action.ActionId;
            _actionComboIndex.Value = result.Action.ComboIndex;
            _actionInstanceId.Value = result.Action.ActionInstanceId;
        }

        /// <summary>Показывает владельцу стрелу, нож или дротик, не дожидаясь ответа сервера.</summary>
        private void PublishPredictedProjectile(PlayerSimulationState result, InputCommand input, ReplicateState state)
        {
            bool isOwnerFirstRun = IsClientStarted && IsOwner && state.ContainsReplayed() == false;

            if (isOwnerFirstRun == false || HasLiveEntity == false)
                return;

            _predictedProjectile.Build(
                result,
                input,
                _world,
                _content,
                _body.Value,
                _content.AbilitiesOf(_entity),
                NetworkId,
                _predictedProjectileMessages
            );

            foreach (ProjectileVisualMessage message in _predictedProjectileMessages)
                ProjectileSpawned?.Invoke(message);
        }

        /// <summary>Переносит посчитанное состояние в <c>Transform</c> персонажа.</summary>
        /// <remarks>
        /// Строго внутри шага и сверки: сглаживание FishNet снимает корень в момент реплицируемого
        /// вызова, и запись позже тянула бы меш к устаревшей цели — мелкая тряска у клиента.
        /// Без неё владелец не двигался бы вовсе: систем на клиенте нет, а <c>NetworkTransform</c>
        /// предсказываемому владельцу ничего не шлёт.
        /// </remarks>
        private void WriteTransform(float3 position, quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Достраивает заготовку зеркала своего персонажа до предсказываемой сущности.</summary>
        /// <remarks>
        /// Зовётся из <c>OnStartClient</c> и из <see cref="LinkEntity"/>: порядок этих событий
        /// не гарантирован. На хосте не делает ничего — там сущность полная от фабрики.
        /// </remarks>
        private void TryBecomePredicted()
        {
            bool isUnpredictedOwnMirror = HasLiveEntity
                && IsOwner
                && IsServerStarted == false
                && _entity.isPredictedMovement == false;

            if (isUnpredictedOwnMirror == false)
                return;

            PredictedEntityCompleter.Complete(_entity, transform, _content, _body.Value, SyncedLoadout);
        }

        private void OnBodyChanged(MovementBody previous, MovementBody next, bool asServer)
        {
            SyncedFieldWriter.WriteBody(_entity, next);
        }

        private void OnNetworkIdChanged(uint previous, uint next, bool asServer)
        {
            SyncedFieldWriter.WriteNetworkId(_entity, next);
        }

        private void OnAbilitySlotChanged(ushort previous, ushort next, bool asServer)
        {
            SyncedFieldWriter.WriteAbilityLoadout(_entity, SyncedLoadout);
        }

        private void OnDamageMultiplierChanged(float previous, float next, bool asServer)
        {
            WriteSyncedDamageMultipliers();
        }

        /// <remarks>Два поля пишутся одним компонентом: приехать они могут в разных пакетах.</remarks>
        private void WriteSyncedDamageMultipliers()
        {
            SyncedFieldWriter.WriteDamageMultipliers(_entity, _damageDealtMultiplier.Value, _damageTakenMultiplier.Value);
        }

        private void OnVelocityChanged(Vector3 previous, Vector3 next, bool asServer)
        {
            if (IsLinkedToOtherPlayerMirror == false)
                return;

            _entity.ReplaceVelocity(next);
        }

        private void OnGroundedChanged(bool previous, bool next, bool asServer)
        {
            if (IsLinkedToOtherPlayerMirror == false)
                return;

            _entity.isGrounded = next;
        }
    }
}
