using _Project.Code.Shared.Combat.Aiming;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    /// <summary>Версия симуляционного боевого контента и параметры виртуального прицела сервера.</summary>
    /// <remarks>Клип и VFX здесь не едут: они не меняют исход симуляции и обновляются независимо.</remarks>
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
