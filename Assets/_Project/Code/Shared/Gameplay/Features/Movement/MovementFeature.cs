using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Кинематика персонажей: намерение — скорость — перемещение — контакт с землёй.
    /// </summary>
    /// <remarks>
    /// Порядок систем здесь не декоративный, он и есть содержание фичи:
    /// намерение читается до того, как из него считается скорость; прыжок задаёт
    /// вертикальную скорость до того, как её уменьшит гравитация; земля и перекрытия
    /// разбираются после перемещения, а не до, иначе персонаж дрожит на границе;
    /// флаг земли ставится последним из них — по положению, в котором персонаж
    /// действительно оказался; запрос прыжка снимается очисткой в самом конце тика,
    /// когда его уже увидели все фичи.
    /// </remarks>
    public sealed class MovementFeature : Feature
    {
        public MovementFeature(SystemsFactory systems) : base(nameof(MovementFeature))
        {
            Add(systems.Get<ApplyInputToMovementSystem>());
            Add(systems.Get<ApplyMoveDirectionSystem>());
            Add(systems.Get<ApplyJumpSystem>());
            Add(systems.Get<ApplyGravitySystem>());
            Add(systems.Get<MovePositionSystem>());
            Add(systems.Get<ResolveGroundCollisionSystem>());
            Add(systems.Get<ResolveCapsuleOverlapsSystem>());
            Add(systems.Get<MarkGroundedSystem>());
            Add(systems.Get<RotateTowardsMoveDirectionSystem>());
            Add(systems.Get<CleanupJumpRequestSystem>());
        }
    }
}
