using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Melee.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Melee
{
    /// <summary>Урон от ближнего боя; источник эффектов после движения, по уже перемещённым телам.</summary>
    /// <remarks>История поз для лаг-компенсации пишется здесь же — до того, как её спросят.</remarks>
    public sealed class MeleeFeature : Feature
    {
        public MeleeFeature(SystemsFactory systems) : base(nameof(MeleeFeature))
        {
            Add(systems.Get<RecordCombatHistorySystem>());
            Add(systems.Get<CreateKatanaDamageRequestsSystem>());
            Add(systems.Get<DestroyExpiredMeleeHitRecordsSystem>());
        }
    }
}
