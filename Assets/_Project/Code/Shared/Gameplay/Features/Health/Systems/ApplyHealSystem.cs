using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class ApplyHealSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly LivingEntityFinder _livingEntityFinder;

        public ApplyHealSystem(Contexts contexts, LivingEntityFinder livingEntityFinderDependency)
            : base(contexts.game, GameMatcher.HealRequest)
        {
            _livingEntityFinder = livingEntityFinderDependency;
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            HealRequestComponent request = entity.healRequest;

            bool isValidAmount = request.Amount > 0f && float.IsNaN(request.Amount) == false && float.IsInfinity(request.Amount) == false;

            if (isValidAmount == false)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            bool canBeHealed = _livingEntityFinder.IsLiving(target) && target.hasHealth && target.health.Current > 0f;

            if (canBeHealed == false)
                return;

            HealthComponent health = target.health;
            float amount;

            switch (request.Kind)
            {
                case HealAmountKind.Absolute:
                    amount = request.Amount;
                    break;

                case HealAmountKind.MaxHealthShare:
                    amount = health.Max * request.Amount;
                    break;

                default:
                    return;
            }

            bool isFiniteAmount = float.IsNaN(amount) == false && float.IsInfinity(amount) == false;

            if (isFiniteAmount == false)
                return;

            float healed = math.min(health.Max, health.Current + amount);

            target.ReplaceHealth(healed, health.Max);
        }
    }
}
