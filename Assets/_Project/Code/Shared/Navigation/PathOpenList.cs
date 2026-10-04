using Unity.Collections;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Клетки, ждущие просмотра, — двоичная куча по оценке полного пути.</summary>
    /// <remarks>
    /// Равные оценки разводятся сначала остатком до цели, затем порядком добавления: при том же мире
    /// и запросе поиск всегда находит один и тот же путь. Подешевевшая клетка кладётся заново,
    /// старая запись пропускается при выемке.
    /// </remarks>
    public struct PathOpenList
    {
        private NativeList<PathOpenEntry> _entries;
        private int _addedCount;

        public PathOpenList(NativeList<PathOpenEntry> entries)
        {
            _entries = entries;
            _entries.Clear();
            _addedCount = 0;
        }

        public void Add(int node, float cost, float estimate)
        {
            PathOpenEntry entry = new PathOpenEntry
            {
                Node = node,
                Cost = cost,
                Estimate = estimate,
                Order = _addedCount
            };

            _addedCount++;
            _entries.Add(entry);
            MoveUp(_entries.Length - 1);
        }

        public bool TryTake(out int node, out float cost)
        {
            node = 0;
            cost = 0f;

            if (_entries.Length == 0)
                return false;

            PathOpenEntry first = _entries[0];
            int lastIndex = _entries.Length - 1;
            _entries[0] = _entries[lastIndex];
            _entries.RemoveAt(lastIndex);

            if (_entries.Length > 0)
                MoveDown(0);

            node = first.Node;
            cost = first.Cost;

            return true;
        }

        private void MoveUp(int index)
        {
            while (index > 0)
            {
                int parent = (index - 1) / 2;

                if (IsBefore(_entries[index], _entries[parent]) == false)
                    return;

                Swap(index, parent);
                index = parent;
            }
        }

        private void MoveDown(int index)
        {
            while (true)
            {
                int left = index * 2 + 1;
                int right = left + 1;
                int smallest = index;

                if (left < _entries.Length && IsBefore(_entries[left], _entries[smallest]))
                    smallest = left;

                if (right < _entries.Length && IsBefore(_entries[right], _entries[smallest]))
                    smallest = right;

                if (smallest == index)
                    return;

                Swap(index, smallest);
                index = smallest;
            }
        }

        private void Swap(int first, int second)
        {
            PathOpenEntry kept = _entries[first];
            _entries[first] = _entries[second];
            _entries[second] = kept;
        }

        private static bool IsBefore(PathOpenEntry first, PathOpenEntry second)
        {
            float firstTotal = first.Cost + first.Estimate;
            float secondTotal = second.Cost + second.Estimate;

            if (firstTotal != secondTotal)
                return firstTotal < secondTotal;

            if (first.Estimate != second.Estimate)
                return first.Estimate < second.Estimate;

            return first.Order < second.Order;
        }
    }

    /// <summary>Запись очереди: клетка, цена дороги до неё на момент записи и остаток до цели.</summary>
    public struct PathOpenEntry
    {
        public int Node;
        public float Cost;
        public float Estimate;
        public int Order;
    }
}
