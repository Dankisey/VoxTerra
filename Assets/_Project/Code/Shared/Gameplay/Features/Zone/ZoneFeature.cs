using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Zone.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <summary>Источник эффектов рядом со снарядами, до статусов.</summary>
    /// <remarks>
    /// Внутри: зона встаёт, срабатывает и только потом истекает. Обратный порядок стоил бы зоне
    /// первого срабатывания, а зоне с нулевым сроком жизни дал бы одно лишнее.
    /// </remarks>
    public sealed class ZoneFeature : Feature
    {
        public ZoneFeature(SystemsFactory systems) : base(nameof(ZoneFeature))
        {
            Add(systems.Get<SpawnRequestedZonesSystem>());
            Add(systems.Get<EmitZoneEffectsSystem>());
            Add(systems.Get<DestroyExpiredZonesSystem>());
            Add(systems.Get<CleanupZoneSpawnRequestsSystem>());
        }
    }
}
