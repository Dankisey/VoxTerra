using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Вешает защиту появления — и при первом появлении, и при возрождении.</summary>
    /// <remarks>
    /// Защита — обычный статус из <see cref="HealthDefinition"/>, наложенный самим носителем:
    /// очистка его не снимает, а метка его не видит, потому что источник свой.
    /// </remarks>
    public static class SpawnProtectionGiver
    {
        private const float FULL_POTENCY = 1f;
        private const uint NO_NETWORK_ID = 0u;

        public static void Give(GameEntity entity, HealthDefinition health, uint tick)
        {
            uint ownNetworkId = entity.hasNetworkId ? entity.networkId.Value : NO_NETWORK_ID;

            StatusApplier.Apply(entity, health.SpawnProtectionStatus, ownNetworkId, FULL_POTENCY, tick);
        }
    }
}
