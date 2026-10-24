using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <remarks>Static: mob systems and the player owner step read the body the same way.</remarks>
    public static class MovementBodyReader
    {
        public static MovementBody Read(GameEntity entity)
        {
            return new MovementBody
            {
                Radius = entity.capsuleShape.Radius,
                Height = entity.capsuleShape.Height,
                Speed = entity.hasCombatStats ? entity.combatStats.Value.BaseOf(CombatStatKind.MoveSpeed) : 0f,
                JumpSpeed = entity.hasJumpSpeed ? entity.jumpSpeed.Value : 0f,
                StepHeight = entity.hasStepUp ? entity.stepUp.MaxHeight : 0f,
                StepSpeed = entity.hasStepUp ? entity.stepUp.Speed : 0f
            };
        }
    }
}
