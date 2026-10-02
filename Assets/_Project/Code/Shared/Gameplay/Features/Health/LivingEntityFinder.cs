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

            return IsLiving(entity) ? entity : null;
        }

        /// <remarks>Смерть у зеркала клиента — тот же флаг, что у серверной сущности: его привозит репликатор.</remarks>
        public static bool IsLiving(GameEntity entity)
        {
            return entity != null && entity.isEnabled && entity.isDead == false;
        }
    }
}
