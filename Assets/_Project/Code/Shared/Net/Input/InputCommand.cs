using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Input
{
    /// <summary>Намерение игрока на один тик.</summary>
    /// <remarks>
    /// Команда на тик, а не состояние клавиатуры: предсказание переигрывает прошлые тики сохранёнными командами.
    /// Не <c>readonly</c>: <see cref="IReplicateData"/> требует <c>SetTick</c>, номер проставляет FishNet.
    /// </remarks>
    public struct InputCommand : IReplicateData
    {
        public uint Tick;

        /// <summary>Оси движения в системе координат камеры: X — вправо, Y — вперёд.</summary>
        /// <remarks>Длину не больше единицы проверяет симуляция, а не отправитель.</remarks>
        public float2 MoveAxis;

        /// <summary>Курс взгляда в радианах.</summary>
        /// <remarks>В мировое направление его переводит симуляция, а не клиент: одинаково на сервере и в переигрывании.</remarks>
        public float Yaw;

        /// <summary>Наклон взгляда в радианах: положительный смотрит вниз, как поворот вокруг X в Unity.</summary>
        /// <remarks>Свёрнут по построению: источник ввода зажимает его пределами камеры.</remarks>
        public float Pitch;

        public bool IsJumpHeld;

        public PlayerInputButtons HeldButtons;

        /// <summary>Боевые кнопки, нажатые между прошлым и этим тиком.</summary>
        public PlayerInputButtons PressedButtons;

        /// <summary>Нормализованный zoom боевой камеры: 0 — минимум, 255 — максимум.</summary>
        public byte CombatZoom;

        /// <summary>Последовательный номер боевого нажатия владельца.</summary>
        public ushort RequestId;

        public uint ClaimedTick;

        /// <remarks>
        /// Прицел выходит из камеры, а пока она летит к заплечной позе, формула боевой камеры
        /// дала бы не ту точку. Сервер обрезает её по расстоянию до персонажа (<c>CombatAimOrigin</c>).
        /// </remarks>
        public float3 CameraPosition;

        /// <summary>Точка под перекрестием, которую клиент видел на экране в этот тик.</summary>
        /// <remarks>
        /// Намерение «целюсь сюда», а не «попал». Точка сервера по его позициям персонажей
        /// развела бы траекторию стрелы у стрелка с серверной.
        /// </remarks>
        public float3 AimPoint;

        /// <summary>Ноль — под перекрестием никого.</summary>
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

        public uint GetTick()
        {
            return Tick;
        }

        public void SetTick(uint value)
        {
            Tick = value;
        }

        public void Dispose()
        {
        }
    }
}
