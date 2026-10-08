using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour;

namespace _Project.Code.Shared.AI
{
    /// <summary>Отвечает, мстит ли существо обидчику: нейтрал, ударивший его или его стаю, становится врагом.</summary>
    /// <remarks>
    /// Прямой нейтральный обидчик остаётся врагом до полного лечения, даже после смены или забывания цели.
    /// Оповещение стаи живёт в обычной памяти цели; старый сигнал до полного лечения не возвращает провокацию.
    /// Общая чистая формула для боя (<c>TeamRelation</c>) и стаи — поэтому статическая.
    /// </remarks>
    public static class MobProvocation
    {
        public static bool IsProvokedBy(GameEntity mob, GameEntity offender)
        {
            if (MobAttackerHistory.TryFind(mob, offender, out MobAttackerMemory attack))
                return attack.IsProvoked && TeamRelation.AreAllies(mob, offender) == false;

            bool hasProvokedMemory = mob != null && mob.hasMobTarget && mob.mobTarget.IsProvoked;
            bool hasOffender = offender != null && offender.hasNetworkId;

            if (hasProvokedMemory == false || hasOffender == false)
                return false;

            bool wasCleared = mob.hasMobAttackers && mob.mobTarget.LastSeenTick <= mob.mobAttackers.ClearedAtTick;

            return wasCleared == false && mob.mobTarget.NetworkId == offender.networkId.Value;
        }
    }
}
