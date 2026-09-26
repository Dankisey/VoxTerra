using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Положение камеры лежит здесь потому, что прицел считается от камеры на экране, а не
    /// от конечной позы боевой камеры: пока камера летит к плечу, они не совпадают.
    /// Сервер присланное положение обрезает — доверять клиенту точку выстрела нельзя.
    /// </remarks>
    public sealed class CombatCameraInputState
    {
        public bool IsCombatMode { get; private set; }
        public uint CurrentTick { get; private set; }
        public float TickPercent { get; private set; }
        public uint ChangedAtTick { get; private set; }
        public byte Zoom { get; private set; } = CombatCameraMath.MIDDLE_ZOOM;

        /// <summary>Ноль означает «камеры ещё нет».</summary>
        public float3 Position { get; private set; }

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
            float distanceDelta = -scrollDelta * step;
            Zoom = CombatCameraMath.ZoomByteAfterDistanceDelta(Zoom, distanceDelta, aim);
        }
    }
}
