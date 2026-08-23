using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Каждый кадр дорисовывает все отображения между двумя последними тиками.
    /// </summary>
    /// <remarks>
    /// Один общий проход вместо LateUpdate в каждом вью: так порядок «сначала все объекты,
    /// потом камера» задаётся явно, а не зависит от порядка исполнения скриптов, который
    /// Unity не обещает.
    /// </remarks>
    public sealed class EntityViewInterpolator : ILateTickable
    {
        private readonly EntityViewRegistry _registry;
        private readonly ISimulationClock _clock;

        public EntityViewInterpolator(EntityViewRegistry registry, ISimulationClock clock)
        {
            _registry = registry;
            _clock = clock;
        }

        public void LateTick()
        {
            float alpha = math.saturate(_clock.Alpha);
            IReadOnlyList<EntityView> views = _registry.Views;

            for (int i = 0; i < views.Count; i++)
                views[i].Render(alpha);
        }
    }
}
