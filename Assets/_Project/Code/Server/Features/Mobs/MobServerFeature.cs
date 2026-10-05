using _Project.Code.Server.Features.Mobs.Systems;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Server.Features.Mobs
{
    /// <summary>Серверная половина существ: уход мёртвых из мира.</summary>
    /// <remarks>
    /// Стоит после здоровья: тело убирается по сроку от тика смерти этого или прошлых тиков.
    /// Решения существ — в общей <c>MobBehaviourFeature</c>; слой синхронизации идёт следом и видит итог тика.
    /// </remarks>
    public sealed class MobServerFeature : Feature
    {
        public MobServerFeature(SystemsFactory systems) : base(nameof(MobServerFeature))
        {
            Add(systems.Get<DespawnDeadMobsSystem>());
        }
    }
}
