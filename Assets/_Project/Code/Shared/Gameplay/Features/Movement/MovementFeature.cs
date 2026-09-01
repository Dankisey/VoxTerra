using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>
    /// Кинематика персонажей: намерение — скорость — перемещение — контакт с землёй.
    /// </summary>
    /// <remarks>
    /// <b>Место в тике:</b> сразу после оси времени и до всего боевого конвейера. Потребляет
    /// ввод и <c>MoveSpeed</c>, посчитанный статами <b>прошлого</b> тика, и производит
    /// положение, которым дальше пользуются и объёмы попадания, и лаг-компенсация. Отставание
    /// статов на тик здесь сознательное: считать их дважды за тик дороже, чем стоит разница.
    ///
    /// Порядок систем здесь не декоративный, он и есть содержание фичи:
    /// намерение читается до того, как из него считается скорость; прыжок задаёт
    /// вертикальную скорость до того, как её уменьшит гравитация; земля и перекрытия
    /// разбираются после перемещения, а не до, иначе персонаж дрожит на границе;
    /// флаг земли ставится последним из них — по положению, в котором персонаж
    /// действительно оказался, и щупом вниз, а не по результату перемещения; запрос прыжка снимается очисткой в самом конце тика,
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
            Add(systems.Get<MoveWithVoxelCollisionSystem>());
            Add(systems.Get<ResolveCapsuleOverlapsSystem>());
            Add(systems.Get<MarkGroundedSystem>());
            Add(systems.Get<RotateTowardsMoveDirectionSystem>());
            Add(systems.Get<CleanupJumpRequestSystem>());
        }
    }
}
