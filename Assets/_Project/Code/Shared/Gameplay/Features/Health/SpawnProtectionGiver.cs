using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    public sealed class SpawnProtectionGiver
    {
        private const float FULL_POTENCY = 1f;
        private const uint NO_NETWORK_ID = 0u;
        private readonly StatusApplier _statusApplier;

        public SpawnProtectionGiver(StatusApplier statusApplierDependency)
        {
            _statusApplier = statusApplierDependency;
        }

        public void Give(GameEntity entity, HealthDefinition health, uint tick)
        {
            uint ownNetworkId = entity.hasNetworkId ? entity.networkId.Value : NO_NETWORK_ID;
            _statusApplier.Apply(entity, health.SpawnProtectionStatus, ownNetworkId, FULL_POTENCY, tick);
        }
    }
}
