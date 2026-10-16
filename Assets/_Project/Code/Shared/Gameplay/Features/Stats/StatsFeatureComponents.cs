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

    /// <remarks>Отдельно от статов: движение читает её каждый тик, а полного набора статов у клиента нет.</remarks>
    [Game]
    public sealed class MoveSpeedComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Доля скорости бега, с которой тело плывёт.</summary>
    /// <remarks>Стат, а не число настроек: плавание ускоряют маунты и эффекты.</remarks>
    [Game]
    public sealed class SwimSpeedShareComponent : IComponent
    {
        public float Value;
    }
}
