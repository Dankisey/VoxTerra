using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <summary>Убирает запросы толчка, прерывания, защит и очистки после всех фич тика.</summary>
    /// <remarks>
    /// <b>Запрос обязан жить ровно один тик, и забытый в этом списке вид ломает свою механику
    /// молча.</b> Процессоры запросов — <c>IteratingSystem</c> по группе: не уничтоженный запрос
    /// попадает в группу и на следующем тике, и на всех после него. Для срочных защит это
    /// означает срок, который переставляется каждый тик и не кончается никогда: невидимость
    /// дыма висела вечно (на HUD навсегда застывшие 899 тиков), а окно парирования не
    /// закрывалось после первого же нажатия. Разбор — в <c>.claude/pitfalls/determinism.md</c>.
    /// </remarks>
    public sealed class CleanupCombatEffectRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _knockbacks;
        private readonly IGroup<GameEntity> _staggers;
        private readonly IGroup<GameEntity> _invulnerabilities;
        private readonly IGroup<GameEntity> _invisibilities;
        private readonly IGroup<GameEntity> _parries;
        private readonly IGroup<GameEntity> _cleanses;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public CleanupCombatEffectRequestsSystem(Contexts contexts)
        {
            _knockbacks = contexts.game.GetGroup(GameMatcher.KnockbackRequest);
            _staggers = contexts.game.GetGroup(GameMatcher.StaggerRequest);
            _invulnerabilities = contexts.game.GetGroup(GameMatcher.InvulnerabilityRequest);
            _invisibilities = contexts.game.GetGroup(GameMatcher.InvisibilityRequest);
            _parries = contexts.game.GetGroup(GameMatcher.ParryRequest);
            _cleanses = contexts.game.GetGroup(GameMatcher.CleanseRequest);
        }

        public void Cleanup()
        {
            Destroy(_knockbacks);
            Destroy(_staggers);
            Destroy(_invulnerabilities);
            Destroy(_invisibilities);
            Destroy(_parries);
            Destroy(_cleanses);
        }

        private void Destroy(IGroup<GameEntity> group)
        {
            List<GameEntity> entities = group.GetEntities(_buffer);

            for (int index = 0; index < entities.Count; index++)
                entities[index].Destroy();
        }
    }
}
