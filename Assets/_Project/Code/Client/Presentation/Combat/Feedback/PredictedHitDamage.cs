using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    public sealed class PredictedHitDamage
    {
        private readonly CombatDamage _combatDamage;

        public PredictedHitDamage(CombatDamage combatDamageDependency)
        {
            _combatDamage = combatDamageDependency;
        }

        public float Of(float effectAmount, float hitMultiplier, GameEntity source, GameEntity target)
        {
            float strike = effectAmount * hitMultiplier;

            return _combatDamage.FullAmount(strike, source, target);
        }
    }
}
