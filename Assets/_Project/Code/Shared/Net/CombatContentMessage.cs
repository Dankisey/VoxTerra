using _Project.Code.Shared.Combat;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net
{
    /// <summary>Версия симуляционного боевого контента и параметры виртуального прицела сервера.</summary>
    /// <remarks>
    /// Состояние боя нельзя предсказывать на клиенте, пока этот пакет не совпал с его
    /// локальным catalog. Клип или VFX здесь не едут: presentation-контент не меняет исход
    /// симуляции и может обновляться независимо.
    /// </remarks>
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
