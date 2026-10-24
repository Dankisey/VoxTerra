using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public enum CombatDebugRequest : byte
    {
        NextTeam = 0,
        TogglePvP = 1,
        NextAbilityInFirstSlot = 2,
        NextAbilityInSecondSlot = 3,
        NextAbilityInThirdSlot = 4
    }

    public readonly struct CombatDebugRequestMessage : IBroadcast
    {
        public readonly CombatDebugRequest Request;

        public CombatDebugRequestMessage(CombatDebugRequest request)
        {
            Request = request;
        }
    }
}
