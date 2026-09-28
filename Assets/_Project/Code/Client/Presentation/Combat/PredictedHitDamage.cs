using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Число, которое владелец рисует над целью, не дожидаясь сервера.</summary>
    /// <remarks>
    /// Та же дорога, что у урона на сервере: база эффекта на множитель зоны попадания, затем
    /// множители обеих сторон через <see cref="CombatDamage"/>. Без обрезки по здоровью.
    /// </remarks>
    public static class PredictedHitDamage
    {
        public static float Of(float effectAmount, float hitMultiplier, GameEntity source, GameEntity target)
        {
            float strike = effectAmount * hitMultiplier;

            return CombatDamage.FullAmount(strike, source, target);
        }
    }
}
