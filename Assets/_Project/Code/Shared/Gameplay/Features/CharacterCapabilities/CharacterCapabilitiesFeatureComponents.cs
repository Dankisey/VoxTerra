using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    /// <summary>Можно самостоятельно двигаться; внешний толчок этим флагом не запрещён.</summary>
    [Game]
    public sealed class CanMoveComponent : IComponent
    {
    }

    /// <summary>Можно запросить прыжок; опору проверяет исполнитель.</summary>
    [Game]
    public sealed class CanJumpComponent : IComponent
    {
    }

    /// <summary>Можно выполнять атаки, способности, рывок и смену оружия; фазовые окна и ресурсы проверяются отдельно.</summary>
    [Game]
    public sealed class CanPerformCombatActionsComponent : IComponent
    {
    }

    /// <summary>Персонаж жив: нет флага или фазы смерти; его движение и фазы действий продолжают рассчитываться.</summary>
    [Game]
    public sealed class AliveComponent : IComponent
    {
    }
}
