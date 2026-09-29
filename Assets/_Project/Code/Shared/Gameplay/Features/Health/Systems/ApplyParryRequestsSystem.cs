using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <remarks>Чей это эффект, запоминается вместе со сроком: к попаданию открывшее окно действие уже кончится.</remarks>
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

            uint now = (uint)_game.simulationTick.Value;
            uint until = now + (uint)request.DurationTicks;
            uint current = target.hasParryWindow ? target.parryWindow.UntilTick : 0u;

            // Продление уже открытого окна не сдвигает его начало: удары внутри него по-прежнему пойманы.
            bool isOpenNow = target.hasParryWindow && ParryWindowRules.IsOpenAt(target.parryWindow, now);
            uint openedAt = isOpenNow ? target.parryWindow.OpenedAtTick : now;

            target.ReplaceParryWindow(openedAt, math.max(until, current), request.AbilityId, request.EffectIndex);
        }
    }
}
