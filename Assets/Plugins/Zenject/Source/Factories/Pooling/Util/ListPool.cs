using System.Collections.Generic;

namespace Zenject
{
    public class ListPool<T> : StaticMemoryPool<List<T>>
    {
        static ListPool<T> _instance = new ListPool<T>();

        public ListPool()
        {
            OnDespawnedMethod = OnDespawned;
        }
        
        // ЛОКАЛЬНАЯ ПРАВКА (VoxTerra): удалён [RuntimeInitializeOnLoadMethod] ResetStaticValues.
        // Unity не вызывает такие методы в generic-классах и пишет ошибку в консоль при каждой
        // перезагрузке домена — то есть код и так никогда не выполнялся. При обновлении Zenject повторить.

        public static ListPool<T> Instance
        {
            get { return _instance; }
        }

        void OnDespawned(List<T> list)
        {
            list.Clear();
        }
    }
}
