using _Project.Code.Shared.Combat.Effects;
using Entitas;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    [Game, Replicated]
    public sealed class CombatStatsComponent : IComponent
    {
        public CombatStatBuffer Value;
    }

    [Game]
    public sealed class CombatStatModifiersComponent : IComponent
    {
        public CombatStatModifierBuffer Value;
    }

    [Game]
    public sealed class CombatStatsDirtyComponent : IComponent
    {
    }

    [Game]
    public sealed class MoveSpeedComponent : IComponent
    {
        public float Value;
    }

    [Game]
    public sealed class SwimSpeedShareComponent : IComponent
    {
        public float Value;
    }
}
