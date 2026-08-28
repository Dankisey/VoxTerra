using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Возвращает источнику долю урона, который он нанёс, пока открыто его окно.</summary>
    /// <remarks>
    /// Вампиризм не знает, чем нанесён урон: он реагирует на любой применённый урон своего
    /// источника. Поэтому один и тот же эффект работает и у удара, и у залпа стрел, которые
    /// долетят через несколько тиков, и любая новая комбинация получает его бесплатно.
    /// Система обязана стоять после применения урона: до него возвращать нечего.
    /// </remarks>
    public sealed class ApplyLifestealSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyLifestealSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            uint sourceNetworkId = entity.damageRequest.SourceNetworkId;

            if (sourceNetworkId == 0u)
                return;

            GameEntity source = _game.GetEntityWithNetworkId(sourceNetworkId);

            if (source == null || source.isEnabled == false || source.hasLifesteal == false)
                return;

            if ((uint)_game.simulationTick.Value > source.lifesteal.ExpiresAtTick)
                return;

            if (source.hasHealth == false || source.isDead || source.health.Current <= 0f)
                return;

            float healed = entity.damageApplied.Amount * source.lifesteal.Fraction;

            if (healed <= 0f)
                return;

            HealthComponent health = source.health;
            source.ReplaceHealth(math.min(health.Max, health.Current + healed), health.Max);
        }
    }
}
