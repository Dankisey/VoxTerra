using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <remarks>
    /// Забытый в этом списке вид запроса ломает свою механику молча: запрос переживает тик и
    /// переставляет срок вечно — так невидимость дыма висела навсегда.
    /// </remarks>
    public sealed class CleanupCombatEffectRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _knockbacks;
        private readonly IGroup<GameEntity> _staggers;
        private readonly IGroup<GameEntity> _cleanses;

        public CleanupCombatEffectRequestsSystem(Contexts contexts)
        {
            _knockbacks = contexts.game.GetGroup(GameMatcher.KnockbackRequest);
            _staggers = contexts.game.GetGroup(GameMatcher.StaggerRequest);
            _cleanses = contexts.game.GetGroup(GameMatcher.CleanseRequest);
        }

        public void Cleanup()
        {
            Destroy(_knockbacks);
            Destroy(_staggers);
            Destroy(_cleanses);
        }

        private void Destroy(IGroup<GameEntity> group)
        {
            foreach (GameEntity request in group.GetEntities(_buffer))
                request.Destroy();
        }
    }
}
