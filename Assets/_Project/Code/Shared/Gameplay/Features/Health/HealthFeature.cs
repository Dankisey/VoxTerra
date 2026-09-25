using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Авторитетный pipeline урона, здоровья, смерти и возрождения.</summary>
    /// <remarks>
    /// Порядок систем — часть правил: запрос сначала проверяется, затем проходит PvP и
    /// неуязвимость, и только после этого меняет здоровье. Выданные эффектом неуязвимость
    /// и окно парирования применяются самыми первыми: их запросы приходят от источников
    /// эффектов выше по тику и обязаны успеть до фильтров, иначе дым и парирование
    /// не спасают от удара, пришедшего тем же тиком.
    ///
    /// Парирование стоит <b>до</b> неуязвимости, а не после: оно не просто гасит урон,
    /// а отвечает атакующему, и отдать его удар неуязвимости значило бы потерять сдачу. Вампиризм идёт сразу за уроном —
    /// он складывает уже применённый урон своей пачки, и до применения складывать нечего.
    /// Cleanup удаляет request-entity после всех фич, чтобы применённый урон увидели и VFX.
    /// </remarks>
    public sealed class HealthFeature : Feature
    {
        public HealthFeature(SystemsFactory systems) : base(nameof(HealthFeature))
        {
            Add(systems.Get<ApplyInvulnerabilityRequestsSystem>());
            Add(systems.Get<ApplyInvisibilityRequestsSystem>());
            Add(systems.Get<ApplyParryRequestsSystem>());
            Add(systems.Get<GrantLifestealSystem>());
            Add(systems.Get<ValidateDamageRequestsSystem>());
            Add(systems.Get<FilterDamageByPvPSystem>());
            Add(systems.Get<FilterParriedDamageSystem>());
            Add(systems.Get<FilterInvulnerableDamageSystem>());
            Add(systems.Get<ApplyDamageSystem>());
            Add(systems.Get<ApplyLifestealSystem>());
            Add(systems.Get<ApplyHealSystem>());
            Add(systems.Get<MarkDeadSystem>());
            Add(systems.Get<RegenerateHealthSystem>());
            Add(systems.Get<RespawnDeadSystem>());
            Add(systems.Get<CleanupDamageRequestsSystem>());
            Add(systems.Get<CleanupHealRequestsSystem>());
        }
    }
}
