using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Health;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    public sealed class StatusApplier
    {
        private const uint NO_NETWORK_ID = 0u;
        private readonly CombatStatusWriter _combatStatusWriter;
        private readonly LastingEffectFinder _lastingEffectFinder;
        private readonly LivingEntityFinder _livingEntityFinder;

        public StatusApplier(
            CombatStatusWriter combatStatusWriterDependency,
            LastingEffectFinder lastingEffectFinderDependency,
            LivingEntityFinder livingEntityFinderDependency
        )
        {
            _combatStatusWriter = combatStatusWriterDependency;
            _lastingEffectFinder = lastingEffectFinderDependency;
            _livingEntityFinder = livingEntityFinderDependency;
        }

        public CombatStatusApplyResult Apply(
            GameEntity carrier,
            StatusDefinition definition,
            uint sourceNetworkId,
            float potency,
            uint tick
        )
        {
            bool canReceiveStatus = definition != null
                && _lastingEffectFinder.CanCarryStatuses(carrier)
                && _livingEntityFinder.IsLiving(carrier);

            if (canReceiveStatus == false)
                return CombatStatusApplyResult.NoCarrier;

            CombatStatusBuffer statuses = carrier.combatStatuses.Value;
            CombatStatusApplyResult result = statuses.Apply(definition, sourceNetworkId, potency, tick);

            if (result == CombatStatusApplyResult.OverflowRejected)
            {
                LogOverflow(carrier, definition);

                return result;
            }

            if (result != CombatStatusApplyResult.IgnoredWeaker)
                _combatStatusWriter.Write(carrier, statuses);

            return result;
        }

        private void LogOverflow(GameEntity carrier, StatusDefinition definition)
        {
            uint carrierNetworkId = carrier.hasNetworkId ? carrier.networkId.Value : NO_NETWORK_ID;

            Debug.LogError(
                $"Status buffer is full: entity {carrierNetworkId} "
                + $"could not accept status {definition.Id}"
            );
        }
    }
}
