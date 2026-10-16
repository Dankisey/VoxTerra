using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    /// <summary>Во что на экране упрётся летящий снаряд: косметика, попадание решает сервер.</summary>
    public interface IProjectileBodyFinder
    {
        /// <param name="passedNetworkId">Тело, сквозь которое снаряд уже пропущен после ожидания.</param>
        /// <param name="center">Центр шара в момент касания.</param>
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
