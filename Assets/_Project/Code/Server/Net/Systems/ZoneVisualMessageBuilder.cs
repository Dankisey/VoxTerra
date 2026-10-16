using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Zone;
using _Project.Code.Shared.Net.Messages;

namespace _Project.Code.Server.Net.Systems
{
    /// <remarks>
    /// Ключ зоны — <c>creationIndex</c> серверной сущности: он нужен только чтобы связать
    /// «появилась» с «исчезла» и за пределы слоя синхронизации не уходит.
    /// </remarks>
    public static class ZoneVisualMessageBuilder
    {
        public static uint KeyOf(GameEntity zone)
        {
            return (uint)zone.creationIndex;
        }

        public static bool TryBuild(GameEntity zone, CombatCatalog catalog, uint tick, out ZoneVisualMessage message)
        {
            ZoneComponent state = zone.zone;
            ZoneDefinition definition = catalog.Definitions.ZoneById(state.DefinitionId);
            bool isAlive = state.ExpiresAtTick > tick;

            if (definition == null || isAlive == false)
            {
                message = default;

                return false;
            }

            float lifetimeSeconds = RemainingSeconds(state.ExpiresAtTick, tick);

            message = new ZoneVisualMessage(
                KeyOf(zone),
                state.DefinitionId,
                zone.position.Value,
                definition.Radius,
                definition.Height,
                lifetimeSeconds
            );

            return true;
        }

        private static float RemainingSeconds(uint expiresAtTick, uint tick)
        {
            bool isAlive = expiresAtTick > tick;

            return isAlive ? (expiresAtTick - tick) * SimulationTime.TICK_DELTA : 0f;
        }
    }
}
