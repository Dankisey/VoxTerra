using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <remarks>Срок продлевается, а не заменяется: порядок источников в тике произволен. Досрочно кончает урон.</remarks>
    public sealed class ApplyInvisibilityRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyInvisibilityRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.InvisibilityRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            InvisibilityRequestComponent request = entity.invisibilityRequest;

            if (request.TargetNetworkId == 0u || request.DurationTicks <= 0)
                return;

            GameEntity target = LivingEntityFinder.Find(_game, request.TargetNetworkId);

            if (target == null)
                return;

            uint until = (uint)_game.simulationTick.Value + (uint)request.DurationTicks;
            uint current = target.hasInvisibleUntilTick ? target.invisibleUntilTick.Value : 0u;

            target.ReplaceInvisibleUntilTick(math.max(until, current));
        }
    }
}
