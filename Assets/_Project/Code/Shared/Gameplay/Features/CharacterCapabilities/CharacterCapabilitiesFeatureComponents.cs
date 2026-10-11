using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.CharacterCapabilities
{
    /// <summary>Можно самостоятельно двигаться; внешний толчок этим флагом не запрещён.</summary>
    [Game]
    public sealed class CanMoveComponent : IComponent
    {
    }

    /// <summary>Можно доворачивать корпус к цели взгляда: курс начатого боевого действия сохраняется.</summary>
    [Game]
    public sealed class CanTurnToLookGoalComponent : IComponent
    {
    }

    /// <remarks>Опору проверяет исполнитель.</remarks>
    [Game]
    public sealed class CanJumpComponent : IComponent
    {
    }

    /// <summary>Можно выполнять атаки, способности, рывок и смену оружия; фазовые окна и ресурсы проверяются отдельно.</summary>
    [Game]
    public sealed class CanPerformCombatActionsComponent : IComponent
    {
    }

    /// <remarks>Уже <see cref="CanPerformCombatActionsComponent"/>: пловец бьёт и стреляет, но не рвётся вперёд.</remarks>
    [Game]
    public sealed class CanPerformLandOnlyActionsComponent : IComponent
    {
    }

    /// <summary>Нет флага или фазы смерти; движение и фазы действий продолжают рассчитываться.</summary>
    [Game]
    public sealed class AliveComponent : IComponent
    {
    }
}
