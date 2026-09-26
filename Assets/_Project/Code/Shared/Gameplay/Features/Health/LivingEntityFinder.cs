namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Находит по номеру сущность, которая существует и жива.</summary>
    public static class LivingEntityFinder
    {
        private const uint NO_ENTITY = 0u;

        public static GameEntity Find(GameContext game, uint networkId)
        {
            if (networkId == NO_ENTITY)
                return null;

            GameEntity entity = game.GetEntityWithNetworkId(networkId);
            bool isLiving = entity != null && entity.isEnabled && entity.isDead == false;

            return isLiving ? entity : null;
        }
    }
}
