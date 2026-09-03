using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Открывает цели окно парирования, продлевая уже открытое.</summary>
    /// <remarks>
    /// Вместе со сроком запоминается и сдача: к моменту, когда в окно кто-то попадёт,
    /// действие, открывшее его, уже кончится, и спрашивать числа будет не у кого.
    /// </remarks>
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

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.isDead)
                return;

            uint until = (uint)_game.simulationTick.Value + (uint)request.DurationTicks;
            uint current = target.hasParryWindow ? target.parryWindow.UntilTick : 0u;

            target.ReplaceParryWindow(math.max(until, current), request.StaggerTicks);
        }
    }
}
