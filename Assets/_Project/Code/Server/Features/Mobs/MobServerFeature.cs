using _Project.Code.Server.Features.Mobs.Systems;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Server.Features.Mobs
{
    /// <summary>Серверная половина существ: решения и уход из мира.</summary>
    /// <remarks>
    /// Стоит после здоровья: мёртвое этого тика уже отмечено и не начнёт атаку, а тело убирается
    /// по сроку от тика смерти. Начатая здесь атака двинется по фазам со следующего тика
    /// (<c>MobFeature</c>), и её инструкции сработают в свой момент из definition.
    /// Слой синхронизации идёт следом и видит уже итог тика.
    /// </remarks>
    public sealed class MobServerFeature : Feature
    {
        public MobServerFeature(SystemsFactory systems) : base(nameof(MobServerFeature))
        {
            Add(systems.Get<StartMobAttackOnNearbyPlayerSystem>());
            Add(systems.Get<DespawnDeadMobsSystem>());
        }
    }
}
