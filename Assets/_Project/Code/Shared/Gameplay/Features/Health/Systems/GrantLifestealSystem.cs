using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Открывает источнику окно вампиризма на заданное число тиков.</summary>
    public sealed class GrantLifestealSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public GrantLifestealSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.LifestealRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            LifestealRequestComponent request = entity.lifestealRequest;

            if (request.Fraction <= 0f || request.DurationTicks <= 0 || request.SourceNetworkId == 0u)
                return;

            GameEntity source = _game.GetEntityWithNetworkId(request.SourceNetworkId);

            if (source == null || source.isEnabled == false)
                return;


            uint expiresAtTick = (uint)_game.simulationTick.Value + (uint)request.DurationTicks;
            float fraction = request.Fraction;

            if (source.hasLifesteal)
            {
                fraction = math.max(fraction, source.lifesteal.Fraction);
                expiresAtTick = math.max(expiresAtTick, source.lifesteal.ExpiresAtTick);
            }

            source.ReplaceLifesteal(fraction, expiresAtTick);
        }
    }
}
