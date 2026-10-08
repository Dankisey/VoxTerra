using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Финализация застрявших стрел после применения защиты и урона.</summary>
    /// <remarks>До синхронизации: парированная стрела заменяется отражённой, а лимит тела уже соблюдён.</remarks>
    public sealed class ProjectileRestFeature : Feature
    {
        public ProjectileRestFeature(SystemsFactory systems) : base(nameof(ProjectileRestFeature))
        {
            Add(systems.Get<ExpireRestingProjectilesSystem>());
        }
    }
}
