using _Project.Code.Shared.Combat;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>Локальная проекция режима камеры и нормализованного combat zoom.</summary>
    /// <remarks>
    /// Это не игровое состояние: режим каждый кадр выводится из предсказываемой сущности,
    /// а zoom только упаковывает намерение игрока в <c>InputCommand</c>. Сервер остаётся
    /// источником истины для фактического положения камеры и aim ray.
    /// </remarks>
    public sealed class CombatCameraInputState
    {
        private byte _zoom = CombatCameraMath.MIDDLE_ZOOM;

        public bool IsCombatMode { get; private set; }
        public uint CurrentTick { get; private set; }
        public float TickPercent { get; private set; }
        public uint ChangedAtTick { get; private set; }
        public byte Zoom => _zoom;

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
