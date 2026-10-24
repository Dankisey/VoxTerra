using _Project.Code.Shared.Combat.Aiming;
using Unity.Mathematics;

namespace _Project.Code.Client.Features.Input
{
    public sealed class CombatCameraInputState
    {
        private readonly CombatCameraMath _combatCameraMath;

        public CombatCameraInputState(CombatCameraMath combatCameraMathDependency)
        {
            _combatCameraMath = combatCameraMathDependency;
        }

        public bool IsCombatMode { get; private set; }
        public uint CurrentTick { get; private set; }
        public float TickPercent { get; private set; }
        public uint ChangedAtTick { get; private set; }

        public bool IsAiming { get; private set; }

        public uint AimChangedAtTick { get; private set; }
        public byte Zoom { get; private set; } = CombatCameraMath.MIDDLE_ZOOM;

        public float3 Position { get; private set; }

        public void SetPosition(float3 position)
        {
            Position = position;
        }

        public void SetMode(bool isCombatMode, bool isAiming, uint tick, float tickPercent)
        {
            CurrentTick = tick;
            TickPercent = tickPercent;

            if (IsAiming != isAiming)
            {
                IsAiming = isAiming;
                AimChangedAtTick = tick;
            }

            if (IsCombatMode == isCombatMode)
                return;

            IsCombatMode = isCombatMode;
            ChangedAtTick = tick;
        }

        public void ApplyZoomDelta(float scrollDelta, CombatAimParams aim, float step)
        {
            float distanceDelta = -scrollDelta * step;
            Zoom = _combatCameraMath.ZoomByteAfterDistanceDelta(Zoom, distanceDelta, aim);
        }
    }
}
