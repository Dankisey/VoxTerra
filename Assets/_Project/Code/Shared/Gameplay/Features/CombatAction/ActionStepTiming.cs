namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public static class ActionStepTiming
    {
        public static uint JudgedTickOf(GameEntity actor, uint currentTick)
        {
            bool hasClaimedTick = actor.hasInput;

            return hasClaimedTick ? actor.input.Value.ClaimedTick : currentTick;
        }
    }
}
