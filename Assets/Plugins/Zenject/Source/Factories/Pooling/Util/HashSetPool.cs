using System.Collections.Generic;
using ModestTree;

namespace Zenject
{
    public class HashSetPool<T> : StaticMemoryPool<HashSet<T>>
    {
        static HashSetPool<T> _instance = new HashSetPool<T>();

        public HashSetPool()
        {
            OnSpawnMethod = OnSpawned;
            OnDespawnedMethod = OnDespawned;
        }

        public static HashSetPool<T> Instance
        {
            get { return _instance; }
        }
        
        // ЛОКАЛЬНАЯ ПРАВКА (Jeboshim): удалён [RuntimeInitializeOnLoadMethod] ResetStaticValues.
        // Unity не вызывает такие методы в generic-классах и пишет ошибку в консоль при каждой
        // перезагрузке домена — то есть код и так никогда не выполнялся. При обновлении Zenject повторить.

        static void OnSpawned(HashSet<T> items)
        {
            Assert.That(items.IsEmpty());
        }

        static void OnDespawned(HashSet<T> items)
        {
            items.Clear();
        }
    }
}
