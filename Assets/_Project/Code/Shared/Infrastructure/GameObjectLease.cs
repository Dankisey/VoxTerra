using System;
using UnityEngine;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Экземпляр фабрики или одно получение из пула. Dispose уничтожает или возвращает экземпляр.</summary>
    public sealed class GameObjectLease : IDisposable
    {
        private readonly GameObject _instance;
        private readonly object _owner;
        private Action<GameObjectLease> _release;

        internal GameObjectLease(GameObject instance, object owner, Action<GameObjectLease> release)
        {
            _instance = instance;
            _owner = owner;
            _release = release;
        }

        public GameObject Instance
        {
            get
            {
                if (IsValid == false)
                    throw new ObjectDisposedException(nameof(GameObjectLease));

                return _instance;
            }
        }

        public bool IsValid => _release != null && _instance != null;

        public void Dispose()
        {
            _release?.Invoke(this);
        }

        internal bool TryClose(object owner)
        {
            bool canClose = _owner == owner && _release != null;

            if (canClose == false)
                return false;

            _release = null;
            return true;
        }
    }
}
