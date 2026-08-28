using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Возвращает здоровье живой цели, не поднимая мёртвых.</summary>
    public sealed class ApplyHealSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyHealSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.HealRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            HealRequestComponent request = entity.healRequest;

            if (request.Amount <= 0f || float.IsNaN(request.Amount) || float.IsInfinity(request.Amount))
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasHealth == false || target.isDead)
                return;

            HealthComponent health = target.health;

            if (health.Current <= 0f)
                return;

            target.ReplaceHealth(math.min(health.Max, health.Current + request.Amount), health.Max);
        }
    }
}
