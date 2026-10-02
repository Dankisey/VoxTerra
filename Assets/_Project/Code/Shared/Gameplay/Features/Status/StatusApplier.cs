using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Combat;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Status
{
    /// <summary>Единственное место, где статус ложится на носителя.</summary>
    /// <remarks>
    /// Зовут его и процессор запросов, и те, кто вешает статус сам в свой тик: рывок, появление,
    /// возрождение. Запрос для них опоздал бы — процессор стоит выше по тику, и статус лёг бы
    /// следующим тиком, со сроком, сдвинутым на тик. Переполнение не молчит и отбрасывает
    /// только новый статус.
    /// </remarks>
    public static class StatusApplier
    {
        private const uint NO_NETWORK_ID = 0u;

        public static CombatStatusApplyResult Apply(
            GameEntity carrier,
            StatusDefinition definition,
            uint sourceNetworkId,
            float potency,
            uint tick
        )
        {
            bool canReceiveStatus = definition != null
                && LastingEffectFinder.CanCarryStatuses(carrier)
                && LivingEntityFinder.IsLiving(carrier);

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
                CombatStatusWriter.Write(carrier, statuses);

            return result;
        }

        private static void LogOverflow(GameEntity carrier, StatusDefinition definition)
        {
            uint carrierNetworkId = carrier.hasNetworkId ? carrier.networkId.Value : NO_NETWORK_ID;

            Debug.LogError(
                $"Набор статусов переполнен: сущность {carrierNetworkId} "
                + $"не приняла статус {definition.Id}"
            );
        }
    }
}
