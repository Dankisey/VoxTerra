using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class CombatActionFeature : Feature
    {
        public CombatActionFeature(SystemsFactory systems) : base(nameof(CombatActionFeature))
        {
            Add(systems.Get<ResolvePlayerHitboxesSystem>());
            Add(systems.Get<ResolveMobHitboxesSystem>());
            Add(systems.Get<RecordCombatHistorySystem>());
            Add(systems.Get<TrackActionGroundContactSystem>());
            Add(systems.Get<AimMobRangedAttacksSystem>());
            Add(systems.Get<FireActionInstructionsSystem>());
            Add(systems.Get<DestroyExpiredActionHitRecordsSystem>());
        }
    }
}
