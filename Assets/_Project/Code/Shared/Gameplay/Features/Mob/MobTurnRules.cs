using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Наземное существо сохраняет курс без опоры; управляемый полёт разрешает поворот.</summary>
    /// <remarks>Общий чистый запрос для движения и начала атаки: они не должны по-разному менять курс в воздухе.</remarks>
    public static class MobTurnRules
    {
        public static bool CanTurn(GameEntity mob)
        {
            bool isClimbing = mob.hasClimb && mob.climb.Value.Mode != ClimbMode.None;

            return mob.isGrounded || mob.hasSteppingUp || mob.isSwimming || mob.hasFlight || isClimbing;
        }
    }
}
