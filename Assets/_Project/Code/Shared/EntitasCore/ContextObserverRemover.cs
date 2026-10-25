#if !ENTITAS_DISABLE_VISUAL_DEBUGGING && UNITY_EDITOR
using System;
using Entitas.VisualDebugging.Unity;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Shared.EntitasCore
{
    // Generated Contexts put the Editor observer into DontDestroyOnLoad, so it would keep every past session alive.
    public sealed class ContextObserverRemover : IDisposable
    {
        private readonly Contexts _contexts;

        public ContextObserverRemover(Contexts contexts)
        {
            _contexts = contexts;
        }

        public void Dispose()
        {
            ContextObserverBehaviour[] observers = Object.FindObjectsByType<ContextObserverBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int index = 0; index < observers.Length; index++)
            {
                ContextObserver observer = observers[index].contextObserver;
                bool isOwnObserver = observer != null && observer.context == _contexts.game;

                if (isOwnObserver == false)
                    continue;

                observer.Deactivate();
                Object.Destroy(observers[index].gameObject);
            }
        }
    }
}
#endif
