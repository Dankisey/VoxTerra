using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{

    public sealed class NavigationFeature : Feature
    {
        public NavigationFeature(SystemsFactory systems) : base(nameof(NavigationFeature))
        {
            Add(systems.Get<FindRequestedPathsSystem>());
        }
    }
}
