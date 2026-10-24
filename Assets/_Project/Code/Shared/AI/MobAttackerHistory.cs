using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Shared.AI
{
    public sealed class MobAttackerHistory
    {
        private readonly MobTargetMemory _mobTargetMemory;

        public MobAttackerHistory(MobTargetMemory mobTargetMemoryDependency)
        {
            _mobTargetMemory = mobTargetMemoryDependency;
        }

        public bool TryFind(GameEntity mob, GameEntity attacker, out MobAttackerMemory memory)
        {
            memory = default;
            bool hasHistory = mob != null && mob.hasMobAttackers && attacker != null && attacker.hasNetworkId;

            if (hasHistory == false)
                return false;

            foreach (MobAttackerMemory entry in mob.mobAttackers.Value)
            {
                bool isSameAttacker = entry.NetworkId == attacker.networkId.Value;

                if (isSameAttacker && _mobTargetMemory.CanRemember(attacker, entry.LastHitTick))
                {
                    memory = entry;

                    return true;
                }
            }

            return false;
        }
    }
}
