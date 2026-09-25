namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Единственное место, где спрашивают «видно ли эту сущность».</summary>
    /// <remarks>
    /// Число нужно трём сторонам: выбору целей на сервере, отображению на клиенте
    /// и правилу «любой прошедший урон снимает невидимость». Считаться оно обязано одной
    /// формулой, иначе призрак у одного окажется видимым у другого.
    ///
    /// <b>Что это значит в игре.</b> Невидимого не замечает чужой ИИ: мобы не выбирают его
    /// целью и не начинают по нему действие. Это не «сквозь него проходит урон» — попавший
    /// по невидимому урон проходит как обычно, просто вместе с ним невидимость и кончается.
    ///
    /// <b>Мобов в игре пока нет</b>, и правило некому спросить. Проверку обязан звать тот,
    /// кто выбирает цель сам: появится ИИ — он зовёт <see cref="IsHidden"/> до выбора.
    /// Атаки игрока по невидимому сознательно не запрещены: игрок целится руками, а не
    /// поиском целей, и запрет означал бы неуязвимость на тридцать секунд.
    /// </remarks>
    public static class CombatInvisibility
    {
        /// <summary>Невидима ли сущность в этом тике.</summary>
        public static bool IsHidden(GameEntity entity, uint tick)
        {
            if (entity == null || entity.isEnabled == false || entity.hasInvisibleUntilTick == false)
                return false;

            return tick < entity.invisibleUntilTick.Value;
        }

        /// <summary>Снимает невидимость: так её кончает любой прошедший урон.</summary>
        public static void Reveal(GameEntity entity)
        {
            if (entity == null || entity.isEnabled == false || entity.hasInvisibleUntilTick == false)
                return;

            if (entity.invisibleUntilTick.Value == 0u)
                return;

            entity.ReplaceInvisibleUntilTick(0u);
        }
    }
}
