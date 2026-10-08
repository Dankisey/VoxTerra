using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Намерение, скорость, перемещение, контакт с землёй и водой — в этом порядке.</summary>
    /// <remarks>
    /// Сразу после оси времени и до боя. <c>MoveSpeed</c> берётся от статов прошлого тика — сознательно.
    /// Лазание моба до обычного движения: активный хват забирает его шаг, освобождённое тело сразу падает.
    /// Земля и перекрытия разбираются после перемещения, иначе персонаж дрожит на границе.
    /// </remarks>
    public sealed class MovementFeature : Feature
    {
        public MovementFeature(SystemsFactory systems) : base(nameof(MovementFeature))
        {
            Add(systems.Get<ApplyInputToMovementSystem>());
            Add(systems.Get<ApplyMobClimbSystem>());
            Add(systems.Get<ApplyMoveDirectionSystem>());
            Add(systems.Get<ApplyJumpSystem>());
            Add(systems.Get<ApplyGravitySystem>());
            Add(systems.Get<MoveWithVoxelCollisionSystem>());
            Add(systems.Get<ResolveCapsuleOverlapsSystem>());
            Add(systems.Get<SeparatePersonalSpacesSystem>());
            Add(systems.Get<MarkGroundedSystem>());
            Add(systems.Get<MarkSwimmingSystem>());
            Add(systems.Get<DecayPendingImpulsesSystem>());
            Add(systems.Get<RotateTowardsMoveDirectionSystem>());
        }
    }
}
