using System.Collections.Generic;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Клетки, ждущие просмотра, — двоичная куча по оценке полного пути.</summary>
    /// <remarks>
    /// Равные оценки разводятся сначала остатком до цели, затем порядком добавления: при том же мире
    /// и запросе поиск всегда находит один и тот же путь. Подешевевшая клетка кладётся заново,
    /// старая запись пропускается при выемке.
    /// </remarks>
    internal sealed class PathOpenList
    {
        private readonly List<Entry> _entries = new List<Entry>();

        private int _addedCount;

        public int Count => _entries.Count;

        public void Clear()
        {
            _entries.Clear();
            _addedCount = 0;
        }

        public void Add(int node, float cost, float estimate)
        {
            Entry entry = new Entry
            {
                Node = node,
                Cost = cost,
                Estimate = estimate,
                Order = _addedCount
            };

            _addedCount++;
            _entries.Add(entry);
            SiftUp(_entries.Count - 1);
        }

        public bool TryTake(out int node, out float cost)
        {
            node = 0;
            cost = 0f;

            if (_entries.Count == 0)
                return false;

            Entry first = _entries[0];
            int lastIndex = _entries.Count - 1;
            _entries[0] = _entries[lastIndex];
            _entries.RemoveAt(lastIndex);

            if (_entries.Count > 0)
                SiftDown(0);

            node = first.Node;
            cost = first.Cost;

            return true;
        }

        private void SiftUp(int index)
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

        private void SiftDown(int index)
        {
            while (true)
            {
                int left = index * 2 + 1;
                int right = left + 1;
                int smallest = index;

                if (left < _entries.Count && IsBefore(_entries[left], _entries[smallest]))
                    smallest = left;

                if (right < _entries.Count && IsBefore(_entries[right], _entries[smallest]))
                    smallest = right;

                if (smallest == index)
                    return;

                Swap(index, smallest);
                index = smallest;
            }
        }

        private void Swap(int first, int second)
        {
            (_entries[first], _entries[second]) = (_entries[second], _entries[first]);
        }

        private static bool IsBefore(Entry first, Entry second)
        {
            float firstTotal = first.Cost + first.Estimate;
            float secondTotal = second.Cost + second.Estimate;

            if (firstTotal != secondTotal)
                return firstTotal < secondTotal;

            if (first.Estimate != second.Estimate)
                return first.Estimate < second.Estimate;

            return first.Order < second.Order;
        }

        private struct Entry
        {
            public int Node;
            public float Cost;
            public float Estimate;
            public int Order;
        }
    }
}
