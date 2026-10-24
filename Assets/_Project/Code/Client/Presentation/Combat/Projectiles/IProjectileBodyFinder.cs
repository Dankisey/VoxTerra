using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    public interface IProjectileBodyFinder
    {
        bool TryFindContact(
            float3 start,
            float3 end,
            float radius,
            uint sourceNetworkId,
            uint passedNetworkId,
            uint tick,
            out float3 center,
            out uint bodyNetworkId
        );
    }
}
