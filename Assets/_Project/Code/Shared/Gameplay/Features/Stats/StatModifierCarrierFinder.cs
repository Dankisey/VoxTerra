namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    public static class StatModifierCarrierFinder
    {
        private const uint NO_ENTITY = 0u;

        public static GameEntity Find(GameContext game, uint networkId)
        {
            if (networkId == NO_ENTITY)
                return null;

            GameEntity entity = game.GetEntityWithNetworkId(networkId);
            bool canCarryModifiers = entity != null && entity.isEnabled && entity.hasCombatStatModifiers;

            return canCarryModifiers ? entity : null;
        }
    }
}
