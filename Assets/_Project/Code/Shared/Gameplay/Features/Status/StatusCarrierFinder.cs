namespace _Project.Code.Shared.Gameplay.Features.Status
{
    public static class StatusCarrierFinder
    {
        private const uint NO_ENTITY = 0u;

        public static GameEntity Find(GameContext game, uint networkId)
        {
            if (networkId == NO_ENTITY)
                return null;

            GameEntity entity = game.GetEntityWithNetworkId(networkId);
            bool canCarryStatuses = entity != null && entity.isEnabled && entity.hasCombatStatuses;

            return canCarryStatuses ? entity : null;
        }
    }
}
