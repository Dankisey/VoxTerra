using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Zone.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <summary>Источник эффектов рядом со снарядами, до статусов.</summary>
    /// <remarks>
    /// Внутри: зона встаёт, встречает вошедших, срабатывает пребыванием и только потом истекает.
    /// Обратный порядок стоил бы зоне первого срабатывания, а зоне с нулевым сроком жизни дал бы
    /// одно лишнее. Вход раньше пребывания: вошедший сначала вошёл, потом стоит.
    /// </remarks>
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
