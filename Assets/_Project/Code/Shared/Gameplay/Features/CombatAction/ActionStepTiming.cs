namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class ActionStepTiming
    {
        public uint JudgedTickOf(GameEntity actor, uint currentTick)
        {
            bool hasClaimedTick = actor.hasInput;

            return hasClaimedTick ? actor.input.Value.ClaimedTick : currentTick;
        }
    }
}
