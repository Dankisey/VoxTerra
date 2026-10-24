using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Shared.AI
{
    public sealed class MobProvocation
    {
        private readonly MobAttackerHistory _mobAttackerHistory;
        private readonly TeamAllianceJudge _teamAllianceJudge;

        public MobProvocation(MobAttackerHistory mobAttackerHistoryDependency, TeamAllianceJudge teamAllianceJudgeDependency)
        {
            _mobAttackerHistory = mobAttackerHistoryDependency;
            _teamAllianceJudge = teamAllianceJudgeDependency;
        }

        public bool IsProvokedBy(GameEntity mob, GameEntity offender)
        {
            if (_mobAttackerHistory.TryFind(mob, offender, out MobAttackerMemory attack))
                return attack.IsProvoked && _teamAllianceJudge.AreAllies(mob, offender) == false;

            bool hasProvokedMemory = mob != null && mob.hasMobTarget && mob.mobTarget.IsProvoked;
            bool hasOffender = offender != null && offender.hasNetworkId;

            if (hasProvokedMemory == false || hasOffender == false)
                return false;

            bool wasCleared = mob.hasMobAttackers && mob.mobTarget.LastSeenTick <= mob.mobAttackers.ClearedAtTick;

            return wasCleared == false && mob.mobTarget.NetworkId == offender.networkId.Value;
        }
    }
}
