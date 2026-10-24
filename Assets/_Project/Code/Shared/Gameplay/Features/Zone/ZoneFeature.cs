using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Zone.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    public sealed class ZoneFeature : Feature
    {
        public ZoneFeature(SystemsFactory systems) : base(nameof(ZoneFeature))
        {
            Add(systems.Get<SpawnRequestedZonesSystem>());
            Add(systems.Get<EmitZoneEnterEffectsSystem>());
            Add(systems.Get<EmitZoneStayEffectsSystem>());
            Add(systems.Get<DestroyExpiredZonesSystem>());
            Add(systems.Get<CleanupZoneSpawnRequestsSystem>());
        }
    }
}
