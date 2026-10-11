namespace _Project.Code.Shared.Gameplay.Features.Health
{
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

        public static bool IsLiving(GameEntity entity)
        {
            return entity != null && entity.isEnabled && entity.isDead == false;
        }
    }
}
