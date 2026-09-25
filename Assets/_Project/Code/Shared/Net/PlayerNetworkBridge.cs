using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatMode;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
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
    /// Игровой логики здесь нет и быть не должно: общий шаг живёт в
    /// <see cref="PlayerSimulationStep"/>, и мост его только вызывает. Инвариант 5 держится тем,
    /// что мост — единственное место, где встречаются сеть и Entitas.
    ///
    /// <b>Как устроено предсказание.</b> Каждый тик мост зовёт реплицируемый метод
    /// <see cref="Move"/>. У владельца он считает движение немедленно, не дожидаясь сервера,
    /// и складывает команду в очередь на отправку. На сервере тот же метод выполняется
    /// по пришедшей команде и даёт истину. После шага систем сервер снимает
    /// <see cref="PlayerReconcileSnapshot"/> и рассылает его; у владельца FishNet сравнивает снимок
    /// со своим предсказанным состоянием того же тика и при расхождении откатывает состояние
    /// и переигрывает все тики после него.
    ///
    /// <b>Зритель ничего не предсказывает.</b> Чужие игроки приезжают ему готовыми позициями
    /// через <c>NetworkTransform</c> и интерполируются. Предсказывать их бессмысленно:
    /// их ввод у зрителя устаревший, и вместо плавности вышло бы дрожание.
    ///
    /// <b>Габариты и подвижность едут от сервера</b> в <see cref="MovementBody"/>, а не
    /// читаются клиентом из своего ассета. Причина та же, что и у параметров рельефа:
    /// предсказание пересчитывает те же тики, что и сервер, и разные числа дали бы
    /// постоянную коррекцию.
    ///
    /// Зависимостей через Zenject у моста нет намеренно: объекты, созданные FishNet,
    /// контейнер не обрабатывает, и <c>[Inject]</c> в них молча не срабатывает. Всё нужное
    /// мост получает в <see cref="LinkEntity"/> — на сервере от фабрики игроков,
    /// на клиенте от зеркала сущностей.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class PlayerNetworkBridge : NetworkBehaviour
    {
        /// <summary>Локальные и авторитетные visual-события стрелы для presentation-слоя.</summary>
        public event System.Action<ProjectileVisualMessage> ProjectileSpawned;
        public event System.Action<uint, uint> ProjectileCancelled;

        /// <summary>Авторитетные visual-события зоны: появилась и исчезла.</summary>
        /// <remarks>
        /// Предсказанного варианта у зоны нет. Ловушку ставит серверная зона по упавшему
        /// снаряду, а сам полёт владелец уже видит предсказанной косметикой снаряда: рисовать
        /// область заранее значило бы показать её там, где снаряд ещё не упал.
        /// </remarks>
        public event System.Action<ZoneVisualMessage> ZoneSpawned;
        public event System.Action<uint> ZoneRemoved;

        private const float PROJECTILE_LAUNCH_HEIGHT_RATIO = 0.65f;

        /// <remarks>
        /// Тип <c>Vector3</c>, а не <c>float3</c>: у FishNet для него есть готовый
        /// сериализатор. Мост — это и есть граница с сетью, преобразование уместно здесь.
        /// </remarks>
        private readonly SyncVar<Vector3> _velocity = new SyncVar<Vector3>();
        private readonly SyncVar<bool> _isGrounded = new SyncVar<bool>();
        private readonly SyncVar<MovementBody> _body = new SyncVar<MovementBody>();

        /// <summary>Куда смотрит игрок: <c>x</c> — курс, <c>y</c> — наклон, оба в радианах.</summary>
        /// <remarks>
        /// Взгляд нужен зрителю, чтобы повернуть чужому персонажу голову: корпус приезжает
        /// поворотом объекта, а взгляд уходит от корпуса на мёртвую зону доворота и без этого
        /// поля восстановить его нечем.
        ///
        /// Едет <b>намерение</b>, а не готовый угол головы: пределы доворота и сглаживание —
        /// данные клиента, как и пороги скорости. Сервер про голову не знает ничего.
        ///
        /// Два угла одним полем, а не двумя: меняются они всегда вместе, и одно поле — это
        /// один флаг изменения и одна посылка вместо двух.
        /// </remarks>
        private readonly SyncVar<Vector2> _look = new SyncVar<Vector2>();

        /// <remarks>
        /// Внешность едет отдельным полем, а не вместе с габаритами: габариты приезжают
        /// один раз и больше не меняются, а внешность меняется по запросу игрока в любой
        /// момент, и слать из-за неё габариты заново незачем.
        /// </remarks>
        private readonly SyncVar<AppearanceSet> _appearance = new SyncVar<AppearanceSet>();

        /// <summary>Номер надетого оружия и включён ли боевой режим — всё, что нужно отображению чужого игрока.</summary>
        /// <remarks>
        /// <b>Едет готовый флаг, а не «боевой режим до тика N», и это принципиально.</b>
        /// <c>TimeManager.LocalTick</c> — счётчик <b>каждой машины отдельно</b>: у клиента он
        /// стартует с нуля в момент подключения, а на сервере возвращает синхронизированный
        /// <c>Tick</c>. Номера в этих двух осях несравнимы, и хост, сравнивая присланную
        /// клиентом границу режима со своим тиком, не увидел бы боевой режим вовсе.
        /// Единственное место, где обе величины заведомо в одной оси, — сам
        /// <see cref="Move"/>: там граница только что посчитана из <c>input.Tick</c>.
        /// Поэтому сравнение живёт там, а по сети едет уже результат.
        ///
        /// Владелец оба значения берёт не отсюда, а из своей предсказанной сущности: там
        /// они посчитаны в этом же тике и в его собственной оси.
        /// </remarks>
        private readonly SyncVar<ushort> _equippedWeaponId = new SyncVar<ushort>();
        private readonly SyncVar<bool> _isInCombatMode = new SyncVar<bool>();

        /// <remarks>
        /// Команда и флаг PvP едут синхронизируемыми полями, а не читаются из сущности:
        /// у зрителя и у чистого клиента серверной сущности нет, а знать, кто с кем воюет,
        /// нужно всем. Владелец их не предсказывает — менять их вправе только сервер.
        /// </remarks>
        private readonly SyncVar<byte> _teamId = new SyncVar<byte>();

        /// <summary>Идентификатор сущности, выданный сервером.</summary>
        /// <remarks>
        /// Едет полем, а не выводится на месте, потому что выдаёт его <c>NetworkIdAllocator</c>
        /// сервера, и вывести его клиенту неоткуда. Раньше зеркало сущностей подставляло
        /// вместо него <c>ObjectId</c> FishNet — это другое пространство номеров, и всё, что
        /// сервер адресует по <c>NetworkId</c>, у клиента попадало не в ту сущность.
        /// </remarks>
        private readonly SyncVar<uint> _networkId = new SyncVar<uint>();
        private readonly SyncVar<bool> _isPvPEnabled = new SyncVar<bool>();
        private readonly SyncVar<bool> _isDead = new SyncVar<bool>();

        /// <summary>До какого тика цель нельзя ранить: защита появления и кадры рывка.</summary>
        /// <remarks>
        /// Едет зрителям затем, что предсказанную косметику попадания рисует клиент, а решает
        /// про урон сервер. Без этого числа клиент знает лишь про смерть цели и рисует цифры
        /// в защите появления и в i-frames рывка, где сервер урон не засчитал.
        /// </remarks>
        private readonly SyncVar<uint> _invulnerableUntilTick = new SyncVar<uint>();
        private readonly SyncVar<uint> _parryUntilTick = new SyncVar<uint>();

        /// <summary>До какого тика персонаж невидим.</summary>
        /// <remarks>
        /// Едет всем, а не только владельцу: призрака рисуют все, кто его видит. Владелец
        /// своё состояние тоже берёт отсюда, а не из предсказания — невидимость выдаёт
        /// серверный конвейер эффектов, и предсказывать за него нечего.
        /// </remarks>
        private readonly SyncVar<uint> _invisibleUntilTick = new SyncVar<uint>();

        /// <summary>До какого тика на персонаже висит чужая метка уязвимости.</summary>
        /// <remarks>
        /// Едет зрителям затем, что метку рисует обводка, а видеть её обязан прежде всего тот,
        /// кто её поставил. Само число выводится из статов и живёт в них же — здесь только
        /// готовый срок, как у неуязвимости.
        /// </remarks>
        private readonly SyncVar<uint> _markedUntilTick = new SyncVar<uint>();

        /// <remarks>
        /// Фаза действия едет зрителям тем же путём и по той же причине, что номер оружия:
        /// у зрителя нет ни ввода этого игрока, ни его предсказания, а от фазы зависит,
        /// что видно на экране — например лежит ли стрела на тетиве.
        /// </remarks>
        private readonly SyncVar<byte> _actionPhase = new SyncVar<byte>();

        /// <remarks>
        /// Вместе с фазой зрителю едут номер действия, номер удара в связке и счётчик
        /// запусков. Меньшим набором не обойтись: по одной фазе замах катаны неотличим
        /// от замаха способности, а второй удар связки — от продолжения первого, потому
        /// что фаза у них одна и та же. Все три поля меняются раз на действие, то есть
        /// стоят семь байт на удар, а не на тик.
        ///
        /// Счётчик запусков едет как есть, номером: он и на сервере, и у владельца растёт
        /// от одной и той же сущности, и сравнивать его ни с каким тиком не надо.
        /// </remarks>
        private readonly SyncVar<ushort> _actionId = new SyncVar<ushort>();
        private readonly SyncVar<byte> _actionComboIndex = new SyncVar<byte>();
        private readonly SyncVar<uint> _actionInstanceId = new SyncVar<uint>();

        /// <summary>Способности игрока в порядке слотов, как их назначил сервер.</summary>
        /// <remarks>
        /// <b>Едут полем, а не выводятся из каталога.</b> Способности динамические: игрок сам
        /// решает, какую поставить в какой слот, и порядок definition в каталоге про его
        /// выбор не говорит ничего. По сети при этом едет только номер слота
        /// (<c>_actionComboIndex</c>) — раскладывать его обратно обязан вот этот набор.
        /// Выведи его зритель из каталога, и на чужом персонаже он рисовал бы <b>свою</b>
        /// способность, а не ту, которую применили.
        ///
        /// Три отдельных поля вместо одной структуры: сериализатор и компаратор своему типу
        /// пришлось бы писать руками, а меняется набор раз на смену снаряжения, то есть
        /// стоит шесть байт не на тик, а на переодевание.
        /// </remarks>
        private readonly SyncVar<ushort> _abilityOneId = new SyncVar<ushort>();
        private readonly SyncVar<ushort> _abilityTwoId = new SyncVar<ushort>();
        private readonly SyncVar<ushort> _abilityThreeId = new SyncVar<ushort>();

        private GameEntity _entity;
        private IWorld _world;
        private MovementSettings _settings;
        private DodgeDefinition _dodge;
        private LastKnownInput _lastKnownInput;
        private HealthDefinition _health;
        private MeleeWeaponDefinition _katana;
        private BowWeaponDefinition _bow;
        private ProjectileDefinition _projectile;
        private CombatAimParams _aim;
        private CombatCatalog _catalog;
        private IPlayerInputSource _inputSource;
        private uint _lastPredictedProjectileKey;
        private bool _hasPublishedPredictedProjectile;

        /// <summary>Авторитетное или предсказанное окончание боевого режима этого игрока.</summary>
        public uint CombatModeUntilTick => _entity != null && _entity.isEnabled && _entity.hasCombatModeUntilTick
            ? _entity.combatModeUntilTick.Value
            : 0u;

        /// <summary>Номер надетого оружия: у владельца из предсказания, зрителю — синхронизируемым полем.</summary>
        public ushort EquippedWeaponId => IsOwnerPredicted && _entity.hasEquippedWeaponId
            ? _entity.equippedWeaponId.Value
            : _equippedWeaponId.Value;

        /// <summary>
        /// Включён ли у игрока боевой режим в указанном тике. По нему же оружие вынуто или убрано.
        /// </summary>
        /// <remarks>
        /// Номер тика принимается только от владельца — у него он в той же оси, что и граница
        /// режима. Всем остальным отдаётся присланный сервером флаг, и переданный тик
        /// сознательно не используется: сравнивать чужую границу со своим
        /// <c>LocalTick</c> нельзя, эти счётчики живут на разных машинах независимо.
        /// </remarks>
        public bool IsInCombatMode(uint tick)
        {
            return IsOwnerPredicted
                ? Combat.CombatMode.IsActive(CombatModeUntilTick, tick)
                : _isInCombatMode.Value;
        }

        /// <summary>Некому сгладить этого персонажа между тиками, кроме самого отображения.</summary>
        /// <remarks>
        /// Так выходит ровно в одном случае — на хосте у чужого игрока. Своего игрока
        /// сглаживает смузер предсказания FishNet, чужого на клиенте — интерполяция
        /// <c>NetworkTransform</c>. Но на сервере <c>NetworkTransform</c> ничего
        /// не интерполирует (он читает трансформ, чтобы разослать его дальше), а смузер
        /// предсказания у объекта без state forwarding работает только у его контроллера —
        /// см. <c>TransformTickSmoother.CanSmooth</c>. Хост чужому игроку не контроллер,
        /// и его трансформ меняется ступеньками раз в тик.
        ///
        /// Свойство живёт здесь, а не в отображении: это факт про сетевой слой, и знать
        /// его должен тот, кто с ним и граничит.
        /// </remarks>
        public bool NeedsOwnSmoothing => IsServerStarted && IsOwner == false;

        /// <summary>Свой ли это персонаж и посчитан ли он предсказанием прямо здесь.</summary>
        /// <remarks>
        /// Проверка именно на владельца, а не на <c>isPredictedMovement</c>: на хосте этот
        /// тег стоит у <b>всех</b> игроков, включая чужих, и хост читал бы чужое состояние
        /// в своей оси времени.
        /// </remarks>
        private bool IsOwnerPredicted => IsOwner && _entity != null && _entity.isEnabled && _entity.isPredictedMovement;

        /// <summary>Идёт ли у локально доступной сущности скользящий рывок в указанном тике.</summary>
        public bool IsDodging(uint tick)
        {
            return _entity != null
                && _entity.isEnabled
                && _entity.hasCombatActionState
                && _entity.combatActionState.ActionId == (ushort)CombatActionId.Dodge
                && tick < _entity.combatActionState.PhaseEndsAtTick;
        }

        /// <summary>Зафиксированный в момент нажатия курс текущего рывка.</summary>
        public float DodgeYaw => _entity != null && _entity.isEnabled && _entity.hasCombatActionState
            ? _entity.combatActionState.LockedYaw
            : 0f;

        /// <summary>
        /// Фаза действия для отображения: у владельца из предсказания, зрителю —
        /// синхронизируемым полем.
        /// </summary>
        public CombatActionPhase VisibleActionPhase => IsOwnerPredicted && _entity.hasCombatActionState
            ? (CombatActionPhase)_entity.combatActionState.PhaseIndex
            : (CombatActionPhase)_actionPhase.Value;

        /// <summary>
        /// Начавшееся действие для отображения: у владельца из предсказания вместе
        /// со стартовым тиком, зрителю — присланное сервером без него.
        /// </summary>
        /// <remarks>
        /// Стартовый тик отдаётся <b>только владельцу</b>, и это то же правило, что
        /// у боевого режима: номер тика имеет смысл лишь в оси того, кто его посчитал.
        /// Зритель получает действие без тика и начинает клип со своего текущего —
        /// на экране это опоздание на половину RTT, а не разъехавшаяся анимация.
        ///
        /// Возвращает <c>false</c>, когда действия нет вовсе: клипу тогда нечего играть.
        /// </remarks>
        public bool TryGetVisibleAction(out VisibleCombatAction action)
        {
            if (IsOwnerPredicted && _entity.hasCombatActionState)
            {
                CombatActionStateComponent state = _entity.combatActionState;

                action = new VisibleCombatAction(
                    state.ActionId,
                    state.ComboIndex,
                    state.ActionInstanceId,
                    state.ActionStartedAtTick,
                    true,
                    state.PhaseIndex,
                    state.PhaseStartedAtTick,
                    state.PhaseEndsAtTick);

                return state.ActionId != (ushort)CombatActionId.None;
            }

            action = new VisibleCombatAction(
                _actionId.Value,
                _actionComboIndex.Value,
                _actionInstanceId.Value,
                0u,
                false,
                _actionPhase.Value);

            return _actionId.Value != (ushort)CombatActionId.None;
        }

        /// <summary>Отдаёт отображению уже посчитанное состояние действия без собственной логики.</summary>
        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            actionId = 0;
            phaseIndex = 0;
            comboIndex = 0;
            lockedYaw = 0f;

            if (_entity == null || _entity.isEnabled == false || _entity.hasCombatActionState == false)
                return false;

            actionId = _entity.combatActionState.ActionId;
            phaseIndex = _entity.combatActionState.PhaseIndex;
            comboIndex = _entity.combatActionState.ComboIndex;
            lockedYaw = _entity.combatActionState.LockedYaw;

            return true;
        }

        /// <summary>Отдаёт всё локально известное состояние игрока отладочному оверлею.</summary>
        /// <remarks>
        /// Тот же снимок, который мост кладёт в reconcile, — второго источника чисел для HUD
        /// заводить нельзя: разойдись он с настоящим состоянием, и отладка будет врать ровно
        /// там, где на неё смотрят.
        ///
        /// <b>Числа принадлежат оси тиков владельца.</b> У чужого персонажа они прочитаются,
        /// но сравнивать их со своим <c>LocalTick</c> нельзя, и HUD этим не занимается:
        /// он показывает только своего игрока.
        /// </remarks>
        public bool TryGetSimulationState(out PlayerSimulationState state)
        {
            state = default(PlayerSimulationState);

            if (IsLinked() == false)
                return false;

            state = StateOfEntity();

            return true;
        }

        /// <summary>Команда и добровольный PvP: они не входят в предсказываемый снимок.</summary>
        /// <remarks>
        /// В снимке их нет потому, что владелец их не предсказывает — команду и флаг меняет
        /// сервер. Читаются они из синхронизируемых полей, а не из сущности: у зрителя
        /// серверной сущности нет вовсе.
        /// </remarks>
        public bool TryGetTeam(out byte teamId, out bool isPvPEnabled)
        {
            teamId = _teamId.Value;
            isPvPEnabled = _isPvPEnabled.Value;

            return IsSpawned;
        }

        /// <summary>Рассылает команду и флаг PvP всем, кто видит этого игрока.</summary>
        /// <remarks>
        /// Зовёт только сервер, и только он: игровое состояние здесь — компоненты сущности,
        /// а эти поля лишь их отражение для отображения и отладки.
        /// </remarks>
        public void WriteTeam(byte teamId, bool isPvPEnabled)
        {
            _teamId.Value = teamId;
            _isPvPEnabled.Value = isPvPEnabled;
        }

        /// <summary>Сообщает зрителям, какой сущностью этот объект является в симуляции.</summary>
        /// <remarks>Зовёт фабрика игроков до спавна, чтобы номер уехал вместе с объектом.</remarks>
        public void WriteNetworkId(uint networkId)
        {
            _networkId.Value = networkId;
            ApplyMirrorNetworkId(networkId);
        }

        /// <summary>Назначает игроку набор способностей по слотам. Зовёт только сервер.</summary>
        /// <remarks>
        /// Ставится до спавна, тем же путём, что номер сущности: зеркало клиента создаётся
        /// раньше, чем приезжают поля, и второй шаг доставки делает <c>OnChange</c>.
        /// </remarks>
        public void WriteAbilityLoadout(AbilityLoadout loadout)
        {
            _abilityOneId.Value = loadout.FirstId;
            _abilityTwoId.Value = loadout.SecondId;
            _abilityThreeId.Value = loadout.ThirdId;

            ApplyAbilityLoadout();
        }

        /// <summary>Способности этого игрока по слотам. Пустой слот — обычное состояние.</summary>
        public AbilitySlots Abilities => AbilitiesOf();

        /// <summary>Идентификатор сущности, выданный сервером. Ноль до того, как мост связан.</summary>
        public uint NetworkId => IsLinked() && _entity.hasNetworkId
            ? _entity.networkId.Value
            : _networkId.Value;

        /// <summary>Мёртв ли персонаж: владельцу из предсказания, зрителю — с сервера.</summary>
        public bool IsDead => IsOwnerPredicted && _entity != null && _entity.isEnabled
            ? _entity.isDead
            : _isDead.Value;

        /// <summary>До какого тика игрока нельзя ранить. Ноль означает «можно всегда».</summary>
        /// <remarks>
        /// Едет отдельным полем, а не считается на месте: у чистого клиента нет ни сущности
        /// с эффектами, ни серверных систем, и отладке дыма с отскоком показывать было бы
        /// нечего.
        /// </remarks>
        public uint InvulnerableUntilTick => _invulnerableUntilTick.Value;

        /// <summary>До какого тика у игрока открыто окно парирования.</summary>
        public uint ParryUntilTick => _parryUntilTick.Value;

        /// <summary>До какого тика персонаж невидим. Нужно отладочному HUD.</summary>
        public uint InvisibleUntilTick => _invisibleUntilTick.Value;

        /// <summary>Нельзя ли ранить этого игрока в указанном тике общей оси.</summary>
        public bool IsInvulnerable(uint tick)
        {
            return tick < _invulnerableUntilTick.Value;
        }

        /// <summary>Невидим ли персонаж в этом тике.</summary>
        public bool IsInvisible(uint tick)
        {
            return tick < _invisibleUntilTick.Value;
        }

        /// <summary>Висит ли на персонаже чужая метка уязвимости.</summary>
        public bool IsMarked(uint tick)
        {
            return tick < _markedUntilTick.Value;
        }

        /// <summary>Открыто ли у персонажа окно парирования.</summary>
        public bool IsParrying(uint tick)
        {
            return tick < _parryUntilTick.Value;
        }

        private HealthDefinition Health => _health ?? HealthDefinition.Default;

        /// <summary>Длина буфера ввода из боевого каталога. До рукопожатия — значение по умолчанию.</summary>
        private int InputBufferTicks => _catalog != null
            ? _catalog.Definitions.InputBufferTicks
            : CombatCatalogData.DEFAULT_INPUT_BUFFER_TICKS;

        /// <summary>Связан ли мост с живой сущностью, у которой уже есть боевые компоненты.</summary>
        private bool IsLinked()
        {
            return _entity != null && _entity.isEnabled && _entity.hasCombatActionState;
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
        }

        private void OnNetworkIdChanged(uint previous, uint next, bool asServer)
        {
            ApplyMirrorNetworkId(next);
        }

        private void OnAbilitySlotChanged(ushort previous, ushort next, bool asServer)
        {
            ApplyAbilityLoadout();
        }

        /// <summary>Кладёт приехавший набор способностей в сущность.</summary>
        /// <remarks>
        /// Сущность сервера уже получила его от фабрики, и повторная запись ничего не меняет;
        /// зеркало клиента получает его только отсюда. Раньше зеркало добавляло себе набор
        /// «три первые способности каталога» — это работало ровно до появления выбора.
        /// </remarks>
        private void ApplyAbilityLoadout()
        {
            if (_entity == null || _entity.isEnabled == false)
                return;

            if (_entity.hasAbilityLoadout == false)
            {
                _entity.AddAbilityLoadout(_abilityOneId.Value, _abilityTwoId.Value, _abilityThreeId.Value);

                return;
            }

            _entity.ReplaceAbilityLoadout(_abilityOneId.Value, _abilityTwoId.Value, _abilityThreeId.Value);
        }

        /// <summary>Заводит слоты с полным запасом зарядов: у каждого слота потолок свой.</summary>
        private void AddFullCharges()
        {
            AbilitySlots slots = AbilitiesOf();

            _entity.AddAbilityCharges(
                AbilityRules.FullChargesOf(slots, 0),
                AbilityRules.FullChargesOf(slots, 1),
                AbilityRules.FullChargesOf(slots, 2));
        }

        /// <summary>Проставляет зеркальной сущности клиента номер, который назвал сервер.</summary>
        /// <remarks>
        /// Серверную сущность это не трогает: у неё номер уже стоит от фабрики. Зеркало же
        /// создаётся раньше, чем приезжает поле, поэтому номер приходится доставлять сюда
        /// вторым шагом. Ноль не ставится никогда: у <c>NetworkId</c> первичный индекс,
        /// и второе зеркало с тем же нулём уронило бы контекст.
        /// </remarks>
        private void ApplyMirrorNetworkId(uint networkId)
        {
            if (networkId == 0u || _entity == null || _entity.isEnabled == false)
                return;

            if (_entity.hasNetworkId == false)
            {
                _entity.AddNetworkId(networkId);

                return;
            }

            if (_entity.networkId.Value != networkId)
                _entity.ReplaceNetworkId(networkId);
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();

            TimeManager.OnTick += OnTick;
            TimeManager.OnPostTick += OnPostTick;
        }

        /// <remarks>
        /// Полноценной сущность собственного персонажа становится только здесь: до
        /// <c>OnStartClient</c> вопрос «мой ли это объект» задавать рано — владелец ещё
        /// не назначен. Зеркало сущностей заводит заготовку, а мост её достраивает.
        /// </remarks>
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

        /// <summary>
        /// Связывает сетевой объект с сущностью и даёт мосту всё, что нужно шагу движения.
        /// </summary>
        /// <remarks>
        /// Мир и настройки приходят снаружи, потому что контейнер объекты FishNet не трогает.
        /// Оба обязаны быть теми же экземплярами, что видят системы: на хосте сервер и клиент
        /// живут в одном процессе и обязаны считать по одному и тому же миру.
        /// </remarks>
        public void LinkEntity(
            GameEntity entity,
            IWorld world,
            MovementSettings settings,
            CombatCatalog catalog)
        {
            _entity = entity;
            _world = world;
            _settings = settings;
            _catalog = catalog;
            _dodge = catalog.Definitions.Dodge;
            _health = catalog.Definitions.Health;
            _katana = catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana);
            _bow = catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
            _projectile = _bow == null ? null : _bow.Projectile;
            _aim = catalog.Aim;

            ApplyBodyToEntity(_body.Value);
            ApplyMirrorNetworkId(_networkId.Value);
            ApplyAbilityLoadout();
            TryBecomePredicted();
        }

        /// <summary>
        /// Задаёт источник ввода владельца. Ставится только на своём объекте и только
        /// на клиенте.
        /// </summary>
        /// <remarks>
        /// Мост забирает ввод сам, в нужный момент тика, вместо того чтобы кто-то присылал
        /// ему команду заранее. Так снимается зависимость от порядка подписки
        /// на <c>OnTick</c>: перепутанный порядок дал бы ввод, опоздавший на тик, и это
        /// выглядело бы как задержка управления, которую предсказание и должно убирать.
        /// </remarks>
        public void SetInputSource(IPlayerInputSource inputSource)
        {
            _inputSource = inputSource;
        }

        /// <summary>
        /// Кладёт посчитанное сервером состояние в синхронизируемые поля для зрителей.
        /// Зовётся системой синхронизации после шага симуляции.
        /// </summary>
        /// <remarks>
        /// Сюда едут <b>компоненты симуляции</b>, а не готовое «состояние анимации». Решение
        /// «идёт он или бежит» принимает клиент, и пороги скорости — данные клиента. Сервер
        /// про клипы и анимации не знает ничего.
        /// </remarks>
        public void WriteSimulationState(
            float3 velocity,
            bool isGrounded,
            float2 look,
            bool isDead,
            uint invulnerableUntilTick,
            uint parryUntilTick,
            uint invisibleUntilTick,
            uint markedUntilTick)
        {
            _velocity.Value = velocity;
            _isGrounded.Value = isGrounded;
            _look.Value = new Vector2(look.x, look.y);
            _isDead.Value = isDead;
            _invulnerableUntilTick.Value = invulnerableUntilTick;
            _parryUntilTick.Value = parryUntilTick;
            _invisibleUntilTick.Value = invisibleUntilTick;
            _markedUntilTick.Value = markedUntilTick;
        }

        /// <summary>
        /// Куда смотрит игрок: <c>x</c> — курс вокруг вертикальной оси <b>без свёртки</b>
        /// в один оборот, <c>y</c> — наклон вверх-вниз.
        /// </summary>
        /// <remarks>
        /// У владельца и на сервере углы берутся из сущности — там они свежие, посчитанные
        /// в этом же тике. Зрителю чужого персонажа они приезжают синхронизируемым полем
        /// и потому отстают на дорогу: голова у чужого игрока доворачивается чуть позже,
        /// чем у него на экране, и это ровно та же задержка, с которой едет его позиция.
        /// </remarks>
        public float2 Look
        {
            get
            {
                if (_entity != null && _entity.isEnabled && _entity.isPredictedMovement && _entity.hasInput)
                    return new float2(_entity.input.Value.Yaw, _entity.input.Value.Pitch);

                return new float2(_look.Value.x, _look.Value.y);
            }
        }

        /// <summary>
        /// Стоит ли персонаж на опоре, как это посчитала симуляция.
        /// </summary>
        /// <remarks>
        /// Отображению этот флаг нужен затем, что от него зависят и поджатие ног в полёте,
        /// и присед при ударе о землю. Выводить его самому щупом вниз нельзя: щуп находит
        /// землю за метр с лишним до касания, и «приземление» случается в воздухе — присед
        /// успевает распрямиться раньше, чем персонаж коснётся земли.
        ///
        /// У владельца и на сервере берётся из сущности — там он свежий, посчитанный
        /// в этом же тике. Зрителю чужого персонажа приезжает синхронизируемым полем
        /// и отстаёт ровно на ту же дорогу, что и позиция.
        /// </remarks>
        public bool IsGrounded
        {
            get
            {
                if (_entity != null && _entity.isEnabled && _entity.isPredictedMovement)
                    return _entity.isGrounded;

                return _isGrounded.Value;
            }
        }

        private DodgeDefinition Dodge => _dodge ?? DodgeDefinition.Default;

        /// <summary>Способности владельца по его loadout: сервер и клиент читают один каталог.</summary>
        private AbilitySlots AbilitiesOf()
        {
            if (_catalog == null || _entity == null || _entity.isEnabled == false || _entity.hasAbilityLoadout == false)
                return default(AbilitySlots);

            AbilityLoadoutComponent loadout = _entity.abilityLoadout;

            return AbilitySlots.FromCatalog(
                _catalog.Definitions,
                loadout.AbilityOneId,
                loadout.AbilityTwoId,
                loadout.AbilityThreeId);
        }

        /// <summary>
        /// Габариты и подвижность, как их прислал сервер. Отображению нужна высота:
        /// из неё выводится масштаб модели.
        /// </summary>
        public MovementBody Body => _body.Value;

        /// <summary>Рассылает габариты и подвижность персонажа. Зовётся сервером один раз, при спавне.</summary>
        public void WriteBody(MovementBody body)
        {
            _body.Value = body;
            ApplyBodyToEntity(body);
        }

        /// <summary>
        /// Внешность персонажа, как её назначил сервер. По ней отображение собирает модель.
        /// </summary>
        /// <remarks>
        /// Отображение читает внешность отсюда, а не из компонента сущности, и это не обход
        /// правила: у зрителя чужого персонажа сущности в контексте может не быть вовсе,
        /// а сетевой объект есть всегда.
        /// </remarks>
        public AppearanceSet Appearance => _appearance.Value;

        /// <summary>
        /// Рассылает внешность персонажа. Зовётся только сервером — при спавне и при смене.
        /// </summary>
        /// <remarks>
        /// Мост только возит набор и в сущность его не кладёт: компонент внешности ведёт
        /// серверная сторона (<c>AppearanceAuthority</c>), у которой есть и каталог, и сама
        /// сущность. Так граница «сеть не знает про Entitas» остаётся на месте, а состояние
        /// не оказывается в двух хозяевах.
        ///
        /// Проверять набор здесь тоже нечем: каталог мосту недоступен, потому что контейнер
        /// объекты FishNet не обрабатывает. Проверку делает тот, кто зовёт этот метод, —
        /// фабрика игрока при спавне и <c>AppearanceAuthority</c> при смене.
        /// </remarks>
        public void WriteAppearance(AppearanceSet appearance)
        {
            _appearance.Value = appearance;
        }

        /// <summary>Рассылает подтверждённое сервером появление стрелы всем наблюдателям.</summary>
        /// <remarks>
        /// Вызывает только серверный sync-слой после того, как сущность стрелы уже создана
        /// общей симуляцией. Мост не вычисляет полёт и не знает причин попадания.
        /// </remarks>
        public void BroadcastProjectileSpawn(ProjectileVisualMessage message)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeProjectileSpawn(message);
        }

        /// <summary>Убирает visual-стрелу после попадания, стены, истечения или отказа сервера.</summary>
        public void BroadcastProjectileCancel(uint sourceNetworkId, uint predictionKey)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeProjectileCancel(sourceNetworkId, predictionKey);
        }

        /// <summary>Рассылает появление зоны всем, кто видит её хозяина.</summary>
        /// <remarks>
        /// Зона едет через мост своего хозяина, потому что своего сетевого объекта у неё нет,
        /// а обзервёры хозяина — это ровно те, кому она интересна: поставить её дальше, чем
        /// видно самого игрока, ни одна способность не может.
        /// </remarks>
        public void BroadcastZoneSpawn(ZoneVisualMessage message)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeZoneSpawn(message);
        }

        /// <summary>Убирает область, когда зона истекла.</summary>
        public void BroadcastZoneRemoved(uint key)
        {
            if (IsServerStarted == false)
                return;

            ReceiveAuthoritativeZoneRemoved(key);
        }

        /// <summary>Досылает уже стоящую зону одному игроку — тому, чей это мост.</summary>
        /// <remarks>
        /// Появление зоны уходит разовым сообщением, и тот, кто подключился позже, его не
        /// застал: без досылки ловушка, поставленная до его входа, оставалась для него
        /// невидимой все десять секунд. Отправляется это <b>его собственным</b> мостом,
        /// потому что свой объект наблюдает каждый, а объект поставившего зону — не всякий.
        ///
        /// Срок жизни в сообщении при этом остаточный, а не полный: зона к этому моменту
        /// уже сколько-то простояла.
        /// </remarks>
        public void SendZoneSnapshot(ZoneVisualMessage message)
        {
            if (IsServerStarted == false || Owner == null || Owner.IsValid == false)
                return;

            ReceiveZoneSnapshot(Owner, message);
        }

        /// <summary>
        /// Снимает состояние движения для сверки. FishNet зовёт это на сервере после тика.
        /// </summary>
        public override void CreateReconcile()
        {
            if (IsServerStarted == false || IsPredicted() == false)
                return;

            PlayerReconcileSnapshot snapshot = new PlayerReconcileSnapshot(TimeManager.LocalTick, StateOfEntity());

            Reconcile(snapshot);
        }

        /// <summary>
        /// Один тик движения персонажа. У владельца выполняется наперёд и переигрывается
        /// при откате, на сервере — по пришедшей команде.
        /// </summary>
        /// <remarks>
        /// Никакой логики в самом методе нет и быть не должно: он берёт состояние
        /// из компонентов, зовёт <see cref="PlayerSimulationStep.Execute"/> и кладёт результат
        /// обратно. Всё, что окажется здесь мимо <c>PlayerSimulationStep</c>, сервер и клиент
        /// посчитают по-разному.
        /// </remarks>
        [Replicate]
        private void Move(InputCommand input, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (IsPredicted() == false)
                return;

            input = WithKnownLook(input, state);

            // Команда кладётся в сущность, а не только уходит в шаг: это объявленная роль
            // компонента Input, и отсюда её читает слой синхронизации, чтобы зритель узнал
            // угол взгляда. Систему движения по вводу это не задевает — она предсказываемые
            // сущности пропускает.
            _entity.ReplaceInput(input);

            PlayerSimulationState result = PlayerSimulationStep.Execute(
                StateOfEntity(),
                input,
                _body.Value,
                _world,
                _settings,
                Dodge,
                _katana,
                _bow,
                AbilitiesOf(),
                InputBufferTicks);

            ApplyToEntity(result);
            WriteTransform(result.Movement.Position, result.Movement.Rotation);
            PublishPredictedProjectile(result, input, state);
            WriteCombatViewState(result, input, state);
        }

        /// <summary>Достраивает команду, которой на самом деле не было.</summary>
        /// <remarks>
        /// FishNet вызывает шаг и на тиках, за которые команда не пришла: пакет опоздал,
        /// потерялся или очередь опустела. Такая команда — нули, и опасны в ней ровно два поля:
        /// курс взгляда и заявленный тик. Что именно они ломают и почему достраиваются только
        /// они — в <see cref="LastKnownInput"/>.
        /// </remarks>
        private InputCommand WithKnownLook(InputCommand input, ReplicateState state)
        {
            if (state.ContainsCreated())
            {
                _lastKnownInput.Remember(input);

                return input;
            }

            return _lastKnownInput.Filled(input);
        }

        /// <summary>Рассылает зрителям оружие и боевой режим, посчитанные в одном и том же тике.</summary>
        /// <remarks>
        /// Пишет только сервер и только по настоящей команде: на переигрывании и на
        /// достроенной команде будущего номер тика не тот, за который отвечает результат.
        /// </remarks>
        private void WriteCombatViewState(PlayerSimulationState result, InputCommand input, ReplicateState state)
        {
            if (IsServerStarted == false || state.ContainsCreated() == false)
                return;

            _equippedWeaponId.Value = result.EquippedWeaponId;
            _isInCombatMode.Value = Combat.CombatMode.IsActive(result.CombatModeUntilTick, input.ClaimedTick);
            _actionPhase.Value = result.ActionPhaseIndex;
            _actionId.Value = result.ActionId;
            _actionComboIndex.Value = result.ComboIndex;
            _actionInstanceId.Value = result.ActionInstanceId;
        }

        /// <summary>
        /// Возвращает предсказанное состояние к серверному. Дальше FishNet сам переигрывает
        /// тики, которые случились после этого снимка.
        /// </summary>
        [Reconcile]
        private void Reconcile(PlayerReconcileSnapshot snapshot, Channel channel = Channel.Unreliable)
        {
            if (IsPredicted() == false)
                return;

            PlayerSimulationState state = snapshot.ToState();

            ApplyToEntity(state);

            WriteTransform(state.Movement.Position, state.Movement.Rotation);
        }

        private void OnTick()
        {
            Move(ReadInput());
        }

        private void OnPostTick()
        {
            CreateReconcile();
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
            Channel channel = Channel.Reliable)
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
            Channel channel = Channel.Reliable)
        {
            ZoneSpawned?.Invoke(message);
        }

        /// <summary>Показывает владельцу стрелу без ожидания серверного round-trip.</summary>
        /// <remarks>
        /// Повторный replay того же действия здесь не создаёт ещё один visual: ключ — это
        /// номер action instance, который сервер затем использует в своём подтверждении.
        /// При отказе сервер пришлёт отмену тем же ключом.
        /// </remarks>
        private void PublishPredictedProjectile(
            PlayerSimulationState result,
            InputCommand input,
            ReplicateState state)
        {
            if (IsClientStarted == false || IsOwner == false || state.ContainsReplayed())
                return;

            if (result.ActionId != (ushort)CombatActionId.Bow
                || result.ActionPhaseIndex != (byte)CombatActionPhase.Release
                || _entity == null
                || _entity.isEnabled == false
                || _projectile == null
                || _bow == null)
            {
                return;
            }

            uint predictionKey = result.ActionInstanceId;

            if (_hasPublishedPredictedProjectile && _lastPredictedProjectileKey == predictionKey)
                return;

            float speed = BowMath.Speed(_bow, result.ActionClaimedTick, input.ClaimedTick);
            float3 position = result.Movement.Position + new float3(
                0f,
                _body.Value.Height * PROJECTILE_LAUNCH_HEIGHT_RATIO,
                0f);
            float lifetimeSeconds = _projectile.LifetimeTicks * SimulationTime.TICK_DELTA;
            float3 aimPoint = ProjectileAim.PointOf(
                _world,
                _aim,
                result.Movement.Position,
                input,
                ProjectileAim.SightDistance(speed, _projectile.Gravity, speed * lifetimeSeconds));
            float3 velocity = ProjectileAim.VelocityToward(position, aimPoint, speed, _projectile.Gravity);
            ProjectileVisualMessage message = new ProjectileVisualMessage(
                NetworkId,
                predictionKey,
                _projectile.Id,
                position,
                velocity,
                _projectile.Gravity,
                lifetimeSeconds);

            _lastPredictedProjectileKey = predictionKey;
            _hasPublishedPredictedProjectile = true;
            ProjectileSpawned?.Invoke(message);
        }

        /// <summary>
        /// Переносит посчитанное состояние в <c>Transform</c> персонажа.
        /// </summary>
        /// <remarks>
        /// Зовётся <b>внутри</b> шага и сверки, а не после них, и это принципиально.
        /// Сглаживание графики у FishNet снимает положение корня в момент реплицируемого
        /// вызова; запись, сделанная позже — например, на <c>OnPostTick</c>, — опаздывает
        /// на тик, и сглаживатель каждый кадр тянет меш к устаревшей цели. Снаружи это
        /// выглядит как мелкая тряска при любом движении, причём только у клиента:
        /// у хоста корень успевает переставить система синхронизации.
        ///
        /// На клиенте без этой записи персонаж считался бы правильно, но не двигался бы
        /// на экране: систем на клиенте не тикает ни одна, а <c>NetworkTransform</c>
        /// владельцу ничего не шлёт (FishNet сам ставит ему <c>sendToOwner = false</c>,
        /// когда объект предсказывается).
        /// </remarks>
        private void WriteTransform(float3 position, quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>
        /// Достраивает заготовку зеркала до сущности, которую можно двигать предсказанием.
        /// </summary>
        /// <remarks>
        /// Зовётся дважды — из <c>OnStartClient</c> и из <see cref="LinkEntity"/>, — потому
        /// что порядок этих двух событий не гарантирован: сущность может появиться и раньше
        /// назначения владельца, и позже. Повторный вызов безобиден.
        ///
        /// На хосте не делает ничего: там сущность создала фабрика игроков, и она уже полная.
        /// Габариты в этот момент могут ещё не приехать — их доставит
        /// <see cref="ApplyBodyToEntity"/>, а до тех пор предсказание не запускается.
        /// </remarks>
        private void TryBecomePredicted()
        {
            if (_entity == null || _entity.isEnabled == false)
                return;

            if (IsOwner == false || IsServerStarted || _entity.isPredictedMovement)
                return;

            _entity.ReplacePosition(transform.position);
            _entity.ReplaceRotation(transform.rotation);
            _entity.ReplaceVelocity(float3.zero);
            _entity.ReplaceDirection(float3.zero);
            _entity.ReplaceInput(default(InputCommand));
            _entity.ReplaceBodyYaw(MovementStep.YawOf(transform.rotation));
            _entity.isGrounded = false;
            _entity.isLocalPlayer = true;
            _entity.isPredictedMovement = true;

            if (_entity.hasCombatModeUntilTick == false)
                _entity.AddCombatModeUntilTick(0u);

            if (_entity.hasEquippedWeaponId == false)
                _entity.AddEquippedWeaponId((ushort)CombatActionId.Katana);

            if (_entity.hasCombatActionState == false)
                _entity.AddCombatActionState((ushort)CombatActionId.None, (byte)CombatActionPhase.Neutral, 0u, 0u, 0u, 0u, 0, 0f, 0u, 0);

            if (_entity.hasCombatInputBuffer == false)
                _entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);

            if (_entity.hasStamina == false)
                _entity.AddStamina(Dodge.StaminaMax);

            if (_entity.hasStaminaRegenBlockedUntilTick == false)
                _entity.AddStaminaRegenBlockedUntilTick(0u);

            if (_entity.hasDodgeIFramesUntilTick == false)
                _entity.AddDodgeIFramesUntilTick(0u);

            if (_entity.hasHealth == false)
                _entity.AddHealth(Health.MaxHealth, Health.MaxHealth);

            if (_entity.hasLastDamagedTick == false)
                _entity.AddLastDamagedTick(0u);

            if (_entity.hasDeathTick == false)
                _entity.AddDeathTick(0u);

            if (_entity.hasRespawnAtTick == false)
                _entity.AddRespawnAtTick(0u);

            if (_entity.hasSpawnProtectionUntilTick == false)
                _entity.AddSpawnProtectionUntilTick(0u);

            if (_entity.hasSpawnPosition == false)
                _entity.AddSpawnPosition(transform.position);

            if (_entity.hasTeamId == false)
                _entity.AddTeamId(0);

            if (_entity.hasPvPEnabled == false)
                _entity.AddPvPEnabled(false);

            if (_entity.hasAbilityCharges == false)
                AddFullCharges();

            if (_entity.hasAbilityCooldowns == false)
                _entity.AddAbilityCooldowns(0u, 0u, 0u);

            if (_entity.hasAbilityLoadout == false)
                ApplyAbilityLoadout();

            if (_entity.hasCombatStatuses == false)
                _entity.AddCombatStatuses(default(CombatStatusBuffer));

            if (_entity.hasPendingImpulse == false)
                _entity.AddPendingImpulse(float3.zero);

            if (_entity.hasMoveSpeed == false)
                _entity.AddMoveSpeed(_body.Value.Speed);

            ApplyBodyToEntity(_body.Value);
        }

        /// <summary>
        /// Снимает намерение владельца и переводит заявленный тик в общую ось сети.
        /// </summary>
        /// <remarks>
        /// <b>Перевести его может только владелец, и только здесь.</b> У каждой машины свой
        /// <c>LocalTick</c>, а <c>LocalTickToTick</c> считает смещение по собственным часам —
        /// на сервере она вырождается в тождество и чужую локальную ось не восстановит.
        /// Поэтому по сети едет уже переведённое число.
        ///
        /// <c>Tick</c> при этом остаётся локальным: его ведёт FishNet и по нему же сопоставляет
        /// reconcile. Перештамповывать его нельзя — в <c>NetworkBehaviour.Prediction</c> строка
        /// с таким перештамповыванием закомментирована сознательно, сервер берёт номер ровно
        /// таким, каким его поставил клиент.
        ///
        /// Отсюда правило: <b>«сейчас» внутри симуляции — это <c>ClaimedTick</c></b>, а
        /// <c>Tick</c> — служебный номер сетевой очереди. Все границы предсказываемого
        /// состояния считаются от первого и потому сравнимы с серверным тиком напрямую.
        /// </remarks>
        private InputCommand ReadInput()
        {
            if (IsOwner == false || _inputSource == null)
                return default(InputCommand);

            InputCommand command = _inputSource.ReadCommand(TimeManager.LocalTick);
            command.ClaimedTick = TimeManager.LocalTickToTick(command.Tick);

            return command;
        }

        /// <summary>
        /// Считать ли движение этого персонажа здесь и сейчас.
        /// </summary>
        /// <remarks>
        /// Три условия. Сущность должна существовать и быть помеченной как предсказываемая —
        /// иначе её двигают системы, и второй расчёт дал бы двойную скорость. Габариты должны
        /// приехать: до этого высота нулевая, и коробка столкновений вырождается. И считать
        /// имеют право только сервер и владелец: зритель чужого персонажа не предсказывает.
        /// </remarks>
        private bool IsPredicted()
        {
            if (_entity == null || _entity.isEnabled == false || _entity.isPredictedMovement == false)
                return false;

            if (_body.Value.Height <= 0f)
                return false;

            return IsServerStarted || IsOwner;
        }

        private PlayerSimulationState StateOfEntity()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = _entity.position.Value,
                    Velocity = _entity.velocity.Value,
                    Direction = _entity.direction.Value,
                    Rotation = _entity.rotation.Value,
                    Yaw = _entity.bodyYaw.Value,
                    IsGrounded = _entity.isGrounded,
                    IsJumpRequested = false
                },
                CombatModeUntilTick = _entity.combatModeUntilTick.Value,
                EquippedWeaponId = _entity.equippedWeaponId.Value,
                ActionId = _entity.combatActionState.ActionId,
                ActionPhaseIndex = _entity.combatActionState.PhaseIndex,
                ActionPhaseStartedAtTick = _entity.combatActionState.PhaseStartedAtTick,
                ActionPhaseEndsAtTick = _entity.combatActionState.PhaseEndsAtTick,
                ActionStartedAtTick = _entity.combatActionState.ActionStartedAtTick,
                ActionInstanceId = _entity.combatActionState.ActionInstanceId,
                ComboIndex = _entity.combatActionState.ComboIndex,
                LockedYaw = _entity.combatActionState.LockedYaw,
                ActionClaimedTick = _entity.combatActionState.ClaimedTick,
                ActionRequestId = _entity.combatActionState.RequestId,
                BufferedInputUntilTick = _entity.combatInputBuffer.ExpiresAtTick,
                BufferedButtons = _entity.combatInputBuffer.Buttons,
                BufferedActionYaw = _entity.combatInputBuffer.LockedYaw,
                Stamina = _entity.stamina.Value,
                StaminaRegenBlockedUntilTick = _entity.staminaRegenBlockedUntilTick.Value,
                DodgeIFramesUntilTick = _entity.dodgeIFramesUntilTick.Value,
                HealthCurrent = _entity.health.Current,
                HealthMax = _entity.health.Max,
                LastDamagedTick = _entity.lastDamagedTick.Value,
                DeathTick = _entity.deathTick.Value,
                RespawnAtTick = _entity.respawnAtTick.Value,
                SpawnProtectionUntilTick = _entity.spawnProtectionUntilTick.Value,
                IsDead = _entity.isDead,
                AbilityOneCharges = _entity.abilityCharges.AbilityOne,
                AbilityTwoCharges = _entity.abilityCharges.AbilityTwo,
                AbilityThreeCharges = _entity.abilityCharges.AbilityThree,
                AbilityOneReadyAtTick = _entity.abilityCooldowns.AbilityOneReadyAtTick,
                AbilityTwoReadyAtTick = _entity.abilityCooldowns.AbilityTwoReadyAtTick,
                AbilityThreeReadyAtTick = _entity.abilityCooldowns.AbilityThreeReadyAtTick,
                PredictedStatusCount = (byte)_entity.combatStatuses.Value.Count,
                MoveSpeed = _entity.moveSpeed.Value,
                PendingImpulse = _entity.pendingImpulse.Value
            };
        }

        private void ApplyToEntity(PlayerSimulationState state)
        {
            MovementState movement = state.Movement;

            _entity.ReplacePosition(movement.Position);
            _entity.ReplaceVelocity(movement.Velocity);
            _entity.ReplaceDirection(movement.Direction);
            _entity.ReplaceRotation(movement.Rotation);
            _entity.ReplaceBodyYaw(movement.Yaw);
            _entity.isGrounded = movement.IsGrounded;
            _entity.ReplaceCombatModeUntilTick(state.CombatModeUntilTick);
            _entity.ReplaceEquippedWeaponId(state.EquippedWeaponId);
            _entity.ReplaceCombatActionState(
                state.ActionId,
                state.ActionPhaseIndex,
                state.ActionPhaseStartedAtTick,
                state.ActionPhaseEndsAtTick,
                state.ActionStartedAtTick,
                state.ActionInstanceId,
                state.ComboIndex,
                state.LockedYaw,
                state.ActionClaimedTick,
                state.ActionRequestId);
            _entity.ReplaceCombatInputBuffer(state.BufferedInputUntilTick, state.BufferedButtons, state.BufferedActionYaw);
            _entity.ReplaceStamina(state.Stamina);
            _entity.ReplaceStaminaRegenBlockedUntilTick(state.StaminaRegenBlockedUntilTick);
            _entity.ReplaceDodgeIFramesUntilTick(state.DodgeIFramesUntilTick);
            _entity.ReplaceHealth(state.HealthCurrent, state.HealthMax);
            _entity.ReplaceLastDamagedTick(state.LastDamagedTick);
            _entity.ReplaceDeathTick(state.DeathTick);
            _entity.ReplaceRespawnAtTick(state.RespawnAtTick);
            _entity.ReplaceSpawnProtectionUntilTick(state.SpawnProtectionUntilTick);
            _entity.isDead = state.IsDead;
            _entity.ReplaceAbilityCharges(state.AbilityOneCharges, state.AbilityTwoCharges, state.AbilityThreeCharges);
            _entity.ReplaceAbilityCooldowns(
                state.AbilityOneReadyAtTick,
                state.AbilityTwoReadyAtTick,
                state.AbilityThreeReadyAtTick);
            _entity.ReplaceMoveSpeed(state.MoveSpeed);
            _entity.ReplacePendingImpulse(state.PendingImpulse);
        }

        private void ApplyBodyToEntity(MovementBody body)
        {
            if (_entity == null || _entity.isEnabled == false || body.Height <= 0f)
                return;

            _entity.ReplaceCapsuleShape(body.Radius, body.Height);
            _entity.ReplaceJumpSpeed(body.JumpSpeed);
            ApplyBaseMoveSpeed(body.Speed);
        }

        /// <summary>
        /// Кладёт присланную скорость в базу статов, а не прямо в движение.
        /// </summary>
        /// <remarks>
        /// Габариты — контракт сервера, статы — владелец числа. У предсказывающего клиента
        /// систем нет и резолвер не отработает, поэтому там присланная скорость сразу
        /// становится текущей: дальше её всё равно уточнит снимок.
        /// </remarks>
        private void ApplyBaseMoveSpeed(float speed)
        {
            if (_entity.hasCombatStats)
            {
                CombatStatBuffer stats = _entity.combatStats.Value;
                stats.SetBase(CombatStatKind.MoveSpeed, speed);
                _entity.ReplaceCombatStats(stats);
                _entity.isCombatStatsDirty = true;
            }

            if (_entity.hasMoveSpeed == false || _entity.moveSpeed.Value <= 0f)
                _entity.ReplaceMoveSpeed(speed);
        }

        private void OnBodyChanged(MovementBody previous, MovementBody next, bool asServer)
        {
            ApplyBodyToEntity(next);
        }

        private void OnVelocityChanged(Vector3 previous, Vector3 next, bool asServer)
        {
            if (IsMirrorLinked() == false)
                return;

            _entity.ReplaceVelocity(next);
        }

        private void OnGroundedChanged(bool previous, bool next, bool asServer)
        {
            if (IsMirrorLinked() == false)
                return;

            _entity.isGrounded = next;
        }

        /// <summary>
        /// Связан ли мост с зеркалом <b>чужого</b> персонажа.
        /// </summary>
        /// <remarks>
        /// Проверка по тегам, а не по флагу «мы клиент», и это важно дважды. На хосте мост
        /// связан с настоящей серверной сущностью, и запись пришедшего значения поверх
        /// посчитанного затёрла бы результат симуляции её же собственным эхом. А у владельца
        /// состояние ведёт предсказание, и приехавшая с задержкой скорость сбила бы его.
        /// </remarks>
        private bool IsMirrorLinked()
        {
            if (_entity == null || _entity.isEnabled == false)
                return false;

            return _entity.isClientMirror && _entity.isPredictedMovement == false;
        }

    }
}
