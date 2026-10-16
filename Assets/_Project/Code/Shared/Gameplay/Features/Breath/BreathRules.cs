using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    /// <remarks>Один ответ для сервера, фабрики игрока и экрана.</remarks>
    public static class BreathRules
    {
        /// <returns>Тики запаса; ноль — тело под водой не задыхается.</returns>
        public static int MaxTicksOf(CombatStatBuffer stats)
        {
            return (int)math.round(stats.ValueOf(CombatStatKind.MaxBreath));
        }
    }
}
