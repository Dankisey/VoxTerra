using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <summary>Меняет общий ресурс способностей и держит его в границах.</summary>
    public sealed class ApplyResourceChangeRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyResourceChangeRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.ResourceChangeRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            ResourceChangeRequestComponent request = entity.resourceChangeRequest;

            if (request.TargetNetworkId == 0u || request.Amount == 0f)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasAbilityResource == false)
                return;

            AbilityResourceComponent resource = target.abilityResource;

            target.ReplaceAbilityResource(math.clamp(resource.Current + request.Amount, 0f, resource.Max), resource.Max);
        }
    }
}
