namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Единственное место, где спрашивают «видно ли эту сущность».</summary>
    /// <remarks>
    /// Невидимого не выбирает целью чужой ИИ; урон по нему проходит и снимает невидимость.
    /// ИИ, который появится, обязан звать <see cref="IsHidden"/> до выбора цели.
    /// </remarks>
    public static class CombatInvisibility
    {
        private const uint VISIBLE = 0u;

        public static bool IsHidden(GameEntity entity, uint tick)
        {
            return CanBeHidden(entity) && tick < entity.invisibleUntilTick.Value;
        }

        public static void Reveal(GameEntity entity)
        {
            bool isHiddenNow = CanBeHidden(entity) && entity.invisibleUntilTick.Value != VISIBLE;

            if (isHiddenNow)
                entity.ReplaceInvisibleUntilTick(VISIBLE);
        }

        private static bool CanBeHidden(GameEntity entity)
        {
            return entity != null && entity.isEnabled && entity.hasInvisibleUntilTick;
        }
    }
}
