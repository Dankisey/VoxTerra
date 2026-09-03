using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Zone.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <summary>Авторитетный жизненный цикл зон, стоящих в мире.</summary>
    /// <remarks>
    /// <b>Место в тике:</b> источник эффектов, рядом со снарядами и до статусов. Потребляет
    /// запросы постановки от способностей, производит запросы урона, статусов и модификаторов —
    /// их разбирают <c>Status</c>, <c>Stats</c> и <c>Health</c> ниже по списку.
    ///
    /// Порядок систем внутри: сначала зона встаёт, потом тикает, и только потом истекает.
    /// Обратный порядок стоил бы зоне первого срабатывания, а зоне с нулевым сроком жизни
    /// дал бы одно лишнее.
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
