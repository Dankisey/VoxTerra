using _Project.Code.Client.Presentation.Systems;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Мост от состояния симуляции к сцене. Регистрируется в раннере последней:
    /// показывать имеет смысл только то, что уже посчитано.
    /// </summary>
    public sealed class PresentationFeature : Feature
    {
        public PresentationFeature(SystemsFactory systems) : base(nameof(PresentationFeature))
        {
            Add(systems.Get<SyncEntityViewsSystem>());
        }
    }
}
