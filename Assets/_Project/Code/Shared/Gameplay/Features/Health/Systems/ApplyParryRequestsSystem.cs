using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <remarks>Сдача запоминается вместе со сроком: к попаданию открывшее окно действие уже кончится.</remarks>
    public sealed class ApplyParryRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyParryRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.ParryRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            ParryRequestComponent request = entity.parryRequest;

            if (request.TargetNetworkId == 0u || request.DurationTicks <= 0)
                return;

            GameEntity target = LivingEntityFinder.Find(_game, request.TargetNetworkId);

            if (target == null)
                return;

            uint until = (uint)_game.simulationTick.Value + (uint)request.DurationTicks;
            uint current = target.hasParryWindow ? target.parryWindow.UntilTick : 0u;

            target.ReplaceParryWindow(math.max(until, current), request.StaggerTicks);
        }
    }
}
