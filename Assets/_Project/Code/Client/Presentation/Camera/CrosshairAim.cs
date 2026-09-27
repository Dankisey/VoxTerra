using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Что лежит под перекрестием: точка и, если первым попался персонаж, его номер.</summary>
    public readonly struct CrosshairAim
    {
        public const uint NO_TARGET = 0u;

        public static readonly CrosshairAim None = new CrosshairAim(float3.zero, NO_TARGET);

        public readonly float3 Point;
        public readonly uint TargetNetworkId;

        public CrosshairAim(float3 point, uint targetNetworkId)
        {
            Point = point;
            TargetNetworkId = targetNetworkId;
        }
    }
}
