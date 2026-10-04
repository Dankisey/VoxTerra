using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{
    /// <summary>Поиск путей по запросам существ.</summary>
    /// <remarks>
    /// Стоит после серверных решений существ: запрос, оставленный поведением в этом тике, может
    /// получить путь в том же тике, а пойдёт по нему существо со следующего.
    /// </remarks>
    public sealed class NavigationFeature : Feature
    {
        public NavigationFeature(SystemsFactory systems) : base(nameof(NavigationFeature))
        {
            Add(systems.Get<FindRequestedPathsSystem>());
        }
    }
}
