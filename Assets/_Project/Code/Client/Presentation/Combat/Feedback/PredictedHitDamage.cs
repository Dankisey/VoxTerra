using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Число, которое владелец рисует над целью, не дожидаясь сервера.</summary>
    public static class PredictedHitDamage
    {
        public static float Of(float effectAmount, float hitMultiplier, GameEntity source, GameEntity target)
        {
            float strike = effectAmount * hitMultiplier;

            return CombatDamage.FullAmount(strike, source, target);
        }
    }
}
