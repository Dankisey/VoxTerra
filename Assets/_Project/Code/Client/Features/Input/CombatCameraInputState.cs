using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>Локальная проекция режима камеры, зума и её фактического положения.</summary>
    /// <remarks>
    /// Это не игровое состояние: режим каждый кадр выводится из предсказываемой сущности,
    /// а zoom и положение только упаковывают намерение игрока в <c>InputCommand</c>.
    ///
    /// <b>Положение камеры кладётся сюда затем, что прицел считается от него.</b> Считать
    /// его в симуляции по формуле боевой камеры нельзя: пока камера летит от свободной позы
    /// к заплечной, формула даёт конечную позу, а игрок смотрит через ту, что на экране,
    /// — и перекрестие расходится с попаданием. Пишет сюда камера, читает ввод, а сервер
    /// полученное число обрезает: доверять клиенту точку, из которой он стреляет, нельзя.
    /// </remarks>
    public sealed class CombatCameraInputState
    {
        private byte _zoom = CombatCameraMath.MIDDLE_ZOOM;

        public bool IsCombatMode { get; private set; }
        public uint CurrentTick { get; private set; }
        public float TickPercent { get; private set; }
        public uint ChangedAtTick { get; private set; }
        public byte Zoom => _zoom;

        /// <summary>Где камера стоит на этом кадре. Ноль означает «камеры ещё нет».</summary>
        public float3 Position { get; private set; }

        /// <summary>Запоминает положение камеры этого кадра. Зовёт сама камера.</summary>
        public void SetPosition(float3 position)
        {
            Position = position;
        }

        public void SetMode(bool isCombatMode, uint tick, float tickPercent)
        {
            CurrentTick = tick;
            TickPercent = tickPercent;

            if (IsCombatMode == isCombatMode)
                return;

            IsCombatMode = isCombatMode;
            ChangedAtTick = tick;
        }

        public void ApplyZoomDelta(float scrollDelta, CombatAimParams aim, float step)
        {
            _zoom = CombatCameraMath.ZoomByteAfterDistanceDelta(_zoom, -scrollDelta * step, aim);
        }
    }
}
