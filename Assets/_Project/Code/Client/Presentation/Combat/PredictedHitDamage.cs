using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Число, которое владелец рисует над целью, не дожидаясь сервера.</summary>
    /// <remarks>
    /// Считается той же дорогой, что урон на сервере: база эффекта на множитель зоны попадания —
    /// как делает <c>CombatEffectEmitter</c>, — а дальше множители обеих сторон через
    /// <see cref="CombatDamage"/>. Обрезки по здоровью нет: цифра — полная сила удара.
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
