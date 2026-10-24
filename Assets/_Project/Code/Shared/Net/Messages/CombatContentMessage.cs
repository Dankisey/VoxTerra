using _Project.Code.Shared.Combat.Aiming;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct CombatContentMessage : IBroadcast
    {
        public readonly ulong Hash;
        public readonly CombatAimParams Aim;

        public CombatContentMessage(ulong hash, CombatAimParams aim)
        {
            Hash = hash;
            Aim = aim;
        }
    }
}
