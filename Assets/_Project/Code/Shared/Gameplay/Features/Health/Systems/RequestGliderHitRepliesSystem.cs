using _Project.Code.Shared.EntitasCore;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Оставляет запрос ответа, когда прямой урон прошёл по пилоту раскрытого планера.</summary>
    /// <remarks>
    /// Стоит сразу после списания урона: читает однотиковый DamageApplied, как вампиризм. Непрямой урон
    /// (ловушка, горение, утопление) планер не сбивает. На пилота — один запрос, даже от залпа.
    /// </remarks>
    public sealed class RequestGliderHitRepliesSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly IGroup<GameEntity> _requests;

        public RequestGliderHitRepliesSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied))
        {
            _game = contexts.game;
            _requests = contexts.game.GetGroup(GameMatcher.GliderHitReplyRequest);
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent damage = entity.damageRequest;

            if (damage.IsIndirect)
                return;

            GameEntity pilot = _game.GetEntityWithNetworkId(damage.TargetNetworkId);
            bool isGliding = pilot != null && pilot.hasGlide && pilot.glide.Value.IsOpen;

            if (isGliding == false || HasRequestFor(damage.TargetNetworkId))
                return;

            GameEntity request = _game.CreateEntity();
            request.AddGliderHitReplyRequest(damage.TargetNetworkId, damage.SourceNetworkId);
        }

        private bool HasRequestFor(uint pilotNetworkId)
        {
            foreach (GameEntity request in _requests)
            {
                if (request.gliderHitReplyRequest.PilotNetworkId == pilotNetworkId)
                    return true;
            }

            return false;
        }
    }
}
