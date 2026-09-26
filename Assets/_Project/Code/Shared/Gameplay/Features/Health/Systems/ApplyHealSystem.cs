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

            bool isValidAmount = request.Amount > 0f && float.IsNaN(request.Amount) == false && float.IsInfinity(request.Amount) == false;

            if (isValidAmount == false)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            bool canBeHealed = target != null && target.isEnabled && target.hasHealth && target.isDead == false && target.health.Current > 0f;

            if (canBeHealed == false)
                return;

            HealthComponent health = target.health;
            float healed = math.min(health.Max, health.Current + request.Amount);

            target.ReplaceHealth(healed, health.Max);
        }
    }
}
