using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Намерение игрока на один конкретный тик. Именно эта структура едет по сети
    /// от клиента к серверу и именно она складывается в <see cref="InputHistory"/>.
    /// </summary>
    /// <remarks>
    /// Ввод смоделирован как «команда на тик», а не как «текущее состояние клавиатуры»,
    /// потому что клиентское предсказание переигрывает прошлые тики заново и подставляет
    /// сохранённые команды. Состояние клавиатуры к моменту переигрывания уже другое.
    /// Клиент сообщает только намерение: оси, взгляд и факт нажатия. Результат
    /// (новая позиция, попадание, урон) считает сервер.
    ///
    /// Реализует <see cref="IReplicateData"/> — это входные данные предсказания FishNet.
    /// Отсюда два следствия. Структура перестала быть <c>readonly</c>: интерфейс требует
    /// <c>SetTick</c>, потому что номер тика проставляет сам FishNet при постановке команды
    /// в очередь. И номер тика хранится в <c>uint</c>, как его ведёт <c>TimeManager</c>.
    ///
    /// Инвариант 5 при этом не нарушен: структура живёт в сетевом слое <c>Shared/Net</c>,
    /// а не в Entitas. Компонент <c>Input</c> держит её значением и сам ни от чего сетевого
    /// не наследуется.
    /// </remarks>
    public struct InputCommand : IReplicateData
    {
        public uint Tick;

        /// <summary>
        /// Оси движения в системе координат камеры: X — вправо, Y — вперёд.
        /// Длина не больше единицы, но проверяет это симуляция, а не отправитель.
        /// </summary>
        public float2 MoveAxis;

        /// <summary>
        /// Куда смотрит игрок — поворот вокруг вертикальной оси в радианах.
        /// </summary>
        /// <remarks>
        /// Едет по сети вместе с осями движения, а не превращается в мировое направление
        /// на клиенте, по двум причинам. Первая: перевод осей в мировое направление —
        /// часть симуляции, и его обязаны одинаково выполнить сервер и переигрывание.
        /// Вторая: в вехе M5 этот же угол станет направлением атаки — сервер должен знать,
        /// куда игрок смотрел в тике T, чтобы проверить попадание.
        /// </remarks>
        public float Yaw;

        /// <summary>
        /// Наклон взгляда вверх-вниз в радианах: положительный смотрит вниз, как поворот
        /// вокруг X в Unity.
        /// </summary>
        /// <remarks>
        /// Движение питч не читает вовсе — по вертикали персонаж ходить не умеет, — но едет
        /// он всё равно в намерении, а не остаётся на клиенте. Причина одна: со стрелковым
        /// оружием направление выстрела задаётся питчем, а проверять попадание обязан сервер.
        /// Держать питч в отображении, а потом добавлять его второй дорогой в бою — значит
        /// получить два разных угла взгляда у одного игрока.
        ///
        /// Свёрнут по построению: источник ввода зажимает его пределами камеры, за оборот
        /// он не уходит.
        /// </remarks>
        public float Pitch;

        /// <summary>Удерживается ли прыжок в этом тике.</summary>
        public bool IsJumpHeld;

        /// <summary>Боевые кнопки, удерживаемые в этом тике.</summary>
        public PlayerInputButtons HeldButtons;

        /// <summary>Боевые кнопки, нажатые между прошлым и этим тиком.</summary>
        public PlayerInputButtons PressedButtons;

        /// <summary>Нормализованный zoom боевой камеры: 0 — минимум, 255 — максимум.</summary>
        public byte CombatZoom;

        /// <summary>Последовательный номер боевого нажатия владельца.</summary>
        public ushort RequestId;

        /// <summary>Тик, в который владелец увидел нажатие до очереди FishNet.</summary>
        public uint ClaimedTick;

        /// <summary>
        /// Где стояла камера игрока в этот тик.
        /// </summary>
        /// <remarks>
        /// Прицел выходит из середины камеры, поэтому её положение — часть намерения, как
        /// и углы взгляда. Считать его в симуляции по формуле боевой камеры нельзя: пока
        /// камера летит от свободной позы к заплечной, формула даёт конечную позу, а игрок
        /// смотрит через ту, что на экране.
        ///
        /// <b>Клиенту тут не доверяют.</b> Точка, из которой он стреляет, обрезается сервером
        /// по расстоянию до самого персонажа (<c>CombatAimOrigin</c>): иначе камера,
        /// отправленная за угол, стреляла бы из-за стены.
        /// </remarks>
        public float3 CameraPosition;

        public InputCommand(uint tick, float2 moveAxis, float yaw, float pitch, bool isJumpRequested)
            : this(
                tick,
                moveAxis,
                yaw,
                pitch,
                isJumpRequested,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                0,
                tick)
        {
        }

        public InputCommand(
            uint tick,
            float2 moveAxis,
            float yaw,
            float pitch,
            bool isJumpHeld,
            PlayerInputButtons heldButtons,
            PlayerInputButtons pressedButtons,
            byte combatZoom,
            ushort requestId,
            uint claimedTick = 0u,
            float3 cameraPosition = default(float3))
        {
            Tick = tick;
            MoveAxis = moveAxis;
            Yaw = yaw;
            Pitch = pitch;
            IsJumpHeld = isJumpHeld;
            HeldButtons = heldButtons;
            PressedButtons = pressedButtons;
            CombatZoom = combatZoom;
            RequestId = requestId;
            ClaimedTick = claimedTick == 0u ? tick : claimedTick;
            CameraPosition = cameraPosition;
        }

        /// <summary>Временное имя для систем M4; в M5 запрос стал удерживаемым вводом.</summary>
        public bool IsJumpRequested => IsJumpHeld;

        public uint GetTick()
        {
            return Tick;
        }

        public void SetTick(uint value)
        {
            Tick = value;
        }

        /// <summary>Освобождать нечего: внутри только числа.</summary>
        public void Dispose()
        {
        }
    }
}
