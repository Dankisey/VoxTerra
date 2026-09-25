using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Делает цель невидимой на срок, продлевая уже висящую невидимость.</summary>
    /// <remarks>
    /// Стоит рядом с выдачей неуязвимости и по той же причине: запрос приходит от источников
    /// эффектов, которые идут выше по тику, и обязан лечь в состояние до того, как его
    /// прочитают.
    ///
    /// Срок продлевается, а не заменяется: два источника подряд не имеют права укоротить уже
    /// выданное укрытие, а порядок их применения в тике произволен. Кончить его досрочно
    /// может только урон — это правило живёт в <c>ApplyDamageSystem</c>.
    /// </remarks>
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

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.isDead)
                return;

            uint until = (uint)_game.simulationTick.Value + (uint)request.DurationTicks;
            uint current = target.hasInvisibleUntilTick ? target.invisibleUntilTick.Value : 0u;

            target.ReplaceInvisibleUntilTick(math.max(until, current));
        }
    }
}
