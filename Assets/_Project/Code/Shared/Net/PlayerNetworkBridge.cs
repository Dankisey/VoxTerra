using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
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
    /// Игровой логики здесь нет и быть не должно: вся арифметика движения лежит
    /// в <see cref="MovementStep"/>, и мост её только вызывает. Инвариант 5 держится тем,
    /// что мост — единственное место, где встречаются сеть и Entitas.
    ///
    /// <b>Как устроено предсказание.</b> Каждый тик мост зовёт реплицируемый метод
    /// <see cref="Move"/>. У владельца он считает движение немедленно, не дожидаясь сервера,
    /// и складывает команду в очередь на отправку. На сервере тот же метод выполняется
    /// по пришедшей команде и даёт истину. После шага систем сервер снимает
    /// <see cref="MovementSnapshot"/> и рассылает его; у владельца FishNet сравнивает снимок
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

        private GameEntity _entity;
        private IWorld _world;
        private MovementSettings _settings;
        private IPlayerInputSource _inputSource;

        private void Awake()
        {
            _velocity.OnChange += OnVelocityChanged;
            _isGrounded.OnChange += OnGroundedChanged;
            _body.OnChange += OnBodyChanged;
        }

        private void OnDestroy()
        {
            _velocity.OnChange -= OnVelocityChanged;
            _isGrounded.OnChange -= OnGroundedChanged;
            _body.OnChange -= OnBodyChanged;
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
        public void LinkEntity(GameEntity entity, IWorld world, MovementSettings settings)
        {
            _entity = entity;
            _world = world;
            _settings = settings;

            ApplyBodyToEntity(_body.Value);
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
        public void WriteSimulationState(float3 velocity, bool isGrounded, float2 look)
        {
            _velocity.Value = velocity;
            _isGrounded.Value = isGrounded;
            _look.Value = new Vector2(look.x, look.y);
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

        /// <summary>
        /// Снимает состояние движения для сверки. FishNet зовёт это на сервере после тика.
        /// </summary>
        public override void CreateReconcile()
        {
            if (IsServerStarted == false || IsPredicted() == false)
                return;

            MovementSnapshot snapshot = new MovementSnapshot(
                TimeManager.LocalTick,
                _entity.position.Value,
                _entity.velocity.Value,
                _entity.isGrounded);

            Reconcile(snapshot);
        }

        /// <summary>
        /// Один тик движения персонажа. У владельца выполняется наперёд и переигрывается
        /// при откате, на сервере — по пришедшей команде.
        /// </summary>
        /// <remarks>
        /// Никакой логики в самом методе нет и быть не должно: он берёт состояние
        /// из компонентов, зовёт <see cref="MovementStep.Execute"/> и кладёт результат
        /// обратно. Всё, что окажется здесь мимо <c>MovementStep</c>, сервер и клиент
        /// посчитают по-разному.
        /// </remarks>
        [Replicate]
        private void Move(InputCommand input, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (IsPredicted() == false)
                return;

            // Команда кладётся в сущность, а не только уходит в шаг: это объявленная роль
            // компонента Input, и отсюда её читает слой синхронизации, чтобы зритель узнал
            // угол взгляда. Систему движения по вводу это не задевает — она предсказываемые
            // сущности пропускает.
            _entity.ReplaceInput(input);

            MovementState result = MovementStep.Execute(StateOfEntity(), input, _body.Value, _world, _settings);

            ApplyToEntity(result);
            WriteTransform(result.Position, result.Rotation);
        }

        /// <summary>
        /// Возвращает предсказанное состояние к серверному. Дальше FishNet сам переигрывает
        /// тики, которые случились после этого снимка.
        /// </summary>
        [Reconcile]
        private void Reconcile(MovementSnapshot snapshot, Channel channel = Channel.Unreliable)
        {
            if (IsPredicted() == false)
                return;

            _entity.ReplacePosition(snapshot.Position);
            _entity.ReplaceVelocity(snapshot.Velocity);
            _entity.isGrounded = snapshot.IsGrounded;

            WriteTransform(snapshot.Position, _entity.rotation.Value);
        }

        private void OnTick()
        {
            Move(ReadInput());
        }

        private void OnPostTick()
        {
            CreateReconcile();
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

            ApplyBodyToEntity(_body.Value);
        }

        private InputCommand ReadInput()
        {
            if (IsOwner == false || _inputSource == null)
                return default(InputCommand);

            return _inputSource.ReadCommand(TimeManager.LocalTick);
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

        private MovementState StateOfEntity()
        {
            return new MovementState
            {
                Position = _entity.position.Value,
                Velocity = _entity.velocity.Value,
                Direction = _entity.direction.Value,
                Rotation = _entity.rotation.Value,
                Yaw = _entity.bodyYaw.Value,
                IsGrounded = _entity.isGrounded,
                IsJumpRequested = false
            };
        }

        private void ApplyToEntity(MovementState state)
        {
            _entity.ReplacePosition(state.Position);
            _entity.ReplaceVelocity(state.Velocity);
            _entity.ReplaceDirection(state.Direction);
            _entity.ReplaceRotation(state.Rotation);
            _entity.ReplaceBodyYaw(state.Yaw);
            _entity.isGrounded = state.IsGrounded;
        }

        private void ApplyBodyToEntity(MovementBody body)
        {
            if (_entity == null || _entity.isEnabled == false || body.Height <= 0f)
                return;

            _entity.ReplaceCapsuleShape(body.Radius, body.Height);
            _entity.ReplaceSpeed(body.Speed);
            _entity.ReplaceJumpSpeed(body.JumpSpeed);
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
