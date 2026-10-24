using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public static class MobTurnRules
    {
        public static bool CanTurn(GameEntity mob)
        {
            bool isClimbing = mob.hasClimb && mob.climb.Value.Mode != ClimbMode.None;

            return mob.isGrounded || mob.hasSteppingUp || mob.isSwimming || mob.hasFlight || isClimbing;
        }
    }
}
