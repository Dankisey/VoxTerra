using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    /// <summary>Полный запас дыхания по статам — один ответ для сервера, фабрики игрока и экрана.</summary>
    public static class BreathRules
    {
        /// <returns>Тики запаса; ноль — тело под водой не задыхается.</returns>
        public static int MaxTicksOf(CombatStatBuffer stats)
        {
            return (int)math.round(stats.ValueOf(CombatStatKind.MaxBreath));
        }
    }
}
