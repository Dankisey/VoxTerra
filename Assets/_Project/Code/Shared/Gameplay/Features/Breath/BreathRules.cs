using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    public sealed class BreathRules
    {
        public int MaxTicksOf(CombatStatBuffer stats)
        {
            return (int)math.round(stats.ValueOf(CombatStatKind.MaxBreath));
        }
    }
}
