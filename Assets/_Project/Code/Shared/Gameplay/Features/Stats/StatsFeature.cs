using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Stats.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    public sealed class StatsFeature : Feature
    {
        public StatsFeature(SystemsFactory systems) : base(nameof(StatsFeature))
        {
            Add(systems.Get<RebuildStatModifiersSystem>());
            Add(systems.Get<ResolveCombatStatsSystem>());
        }
    }
}
