using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Shared.AI
{
    /// <summary>Общий вопрос зрения, выбора цели и провокации: бил ли этот персонаж существо после полного лечения.</summary>
    /// <remarks>Чистое чтение ECS-значений; состояние меняет только NoticeMobAttackersSystem.</remarks>
    public static class MobAttackerHistory
    {
        public static bool TryFind(GameEntity mob, GameEntity attacker, out MobAttackerMemory memory)
        {
            memory = default;
            bool hasHistory = mob != null && mob.hasMobAttackers && attacker != null && attacker.hasNetworkId;

            if (hasHistory == false)
                return false;

            foreach (MobAttackerMemory entry in mob.mobAttackers.Value)
            {
                bool isSameAttacker = entry.NetworkId == attacker.networkId.Value;

                if (isSameAttacker && MobTargetMemory.CanRemember(attacker, entry.LastHitTick))
                {
                    memory = entry;

                    return true;
                }
            }

            return false;
        }
    }
}
