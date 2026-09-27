using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>Намерение игрока на один конкретный тик — то, что едет от клиента к серверу.</summary>
    /// <remarks>
    /// Именно «команда на тик», а не состояние клавиатуры: предсказание переигрывает прошлые тики
    /// сохранёнными командами. Не <c>readonly</c>, потому что <see cref="IReplicateData"/> требует
    /// <c>SetTick</c> — номер проставляет сам FishNet.
    /// </remarks>
    public struct InputCommand : IReplicateData
    {
        /// <summary>Локальный тик владельца: по нему FishNet сопоставляет reconcile.</summary>
        public uint Tick;

        /// <summary>Оси движения в системе координат камеры: X — вправо, Y — вперёд.</summary>
        /// <remarks>Длина не больше единицы, но проверяет это симуляция, а не отправитель.</remarks>
        public float2 MoveAxis;

        /// <summary>Курс взгляда в радианах.</summary>
        /// <remarks>
        /// В мировое направление его переводит симуляция, а не клиент: это обязаны одинаково
        /// сделать сервер и переигрывание, а сервер ещё и проверяет по нему попадание.
        /// </remarks>
        public float Yaw;

        /// <summary>Наклон взгляда в радианах: положительный смотрит вниз, как поворот вокруг X в Unity.</summary>
        /// <remarks>
        /// Движение его не читает, но выстрел направляется им, а попадание проверяет сервер.
        /// Свёрнут по построению: источник ввода зажимает его пределами камеры.
        /// </remarks>
        public float Pitch;

        public bool IsJumpHeld;

        public PlayerInputButtons HeldButtons;

        /// <summary>Боевые кнопки, нажатые между прошлым и этим тиком.</summary>
        public PlayerInputButtons PressedButtons;

        /// <summary>Нормализованный zoom боевой камеры: 0 — минимум, 255 — максимум.</summary>
        public byte CombatZoom;

        /// <summary>Последовательный номер боевого нажатия владельца.</summary>
        public ushort RequestId;

        /// <summary>Тот же момент, что <see cref="Tick"/>, в общей оси сети — «сейчас» симуляции.</summary>
        public uint ClaimedTick;

        /// <summary>Где стояла камера игрока в этот тик.</summary>
        /// <remarks>
        /// Прицел выходит из камеры, а пока она летит к заплечной позе, формула боевой камеры
        /// дала бы не ту точку. Клиенту не доверяют: сервер обрезает её по расстоянию до
        /// персонажа (<c>CombatAimOrigin</c>).
        /// </remarks>
        public float3 CameraPosition;

        /// <summary>Точка под перекрестием, которую клиент видел на экране в этот тик.</summary>
        /// <remarks>
        /// Намерение «целюсь сюда», а не «попал»: попадание по-прежнему считает полёт снаряда.
        /// Клиент ищет её тем, что видит, включая чужих персонажей, — у сервера их позиции другие,
        /// и своя точка развела бы траекторию стрелы у стрелка с серверной. Сервер проверяет,
        /// что точка лежит на луче из <see cref="CameraPosition"/> по взгляду (<c>ClaimedAimPoint</c>).
        /// </remarks>
        public float3 AimPoint;

        /// <summary>Чей персонаж был под перекрестием в этот тик; ноль — ничей.</summary>
        /// <remarks>Таргетная способность без цели не стартует, а цель сервер проверяет сам.</remarks>
        public uint AimTargetNetworkId;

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
                tick
            )
        {
        }

        /// <remarks>Нулевой заявленный тик означает «тот же, что локальный».</remarks>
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
            float3 cameraPosition = default(float3),
            float3 aimPoint = default(float3),
            uint aimTargetNetworkId = 0u
        )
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
            AimPoint = aimPoint;
            AimTargetNetworkId = aimTargetNetworkId;
        }

        /// <summary>Прежнее имя для систем M4; с M5 прыжок — удерживаемый ввод.</summary>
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
