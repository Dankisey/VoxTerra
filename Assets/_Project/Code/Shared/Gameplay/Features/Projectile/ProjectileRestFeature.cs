using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileRestFeature : Feature
    {
        public ProjectileRestFeature(SystemsFactory systems) : base(nameof(ProjectileRestFeature))
        {
            Add(systems.Get<ExpireRestingProjectilesSystem>());
        }
    }
}
