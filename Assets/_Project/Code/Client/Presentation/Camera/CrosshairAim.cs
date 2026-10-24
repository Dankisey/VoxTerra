using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    public readonly struct CrosshairAim
    {
        public const uint NO_TARGET = 0u;

        public readonly float3 Point;
        public readonly uint TargetNetworkId;

        public CrosshairAim(float3 point, uint targetNetworkId)
        {
            Point = point;
            TargetNetworkId = targetNetworkId;
        }
    }
}
