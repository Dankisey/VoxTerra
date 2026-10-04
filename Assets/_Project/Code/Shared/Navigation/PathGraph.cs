using System;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Граф связности: области кусков 8³ и переходы между ними, для прогруженных вокруг игроков чанков.</summary>
    /// <remarks>
    /// Нативная память и смена данных только на главном потоке: граф достраивает конвейер чанков между
    /// тиками, а поиски пути читают его заданиями, которые кончаются внутри тика. Одновременно граф
    /// никто не читает и не пишет.
    ///
    /// Чанк попадает в граф, когда построен со всеми соседями, и уходит вместе с выгрузкой. Переходы
    /// соседей в выгруженный чанк остаются и ведут в пустоту: поиск считает такую область неизвестной,
    /// а не стеной.
    /// </remarks>
    public sealed class PathGraph : IDisposable
    {
        private const int INITIAL_CAPACITY = 4096;

        private NativeParallelHashMap<int3, PathGraphRegion> _regions =
            new NativeParallelHashMap<int3, PathGraphRegion>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelMultiHashMap<int3, PathGraphLink> _links =
            new NativeParallelMultiHashMap<int3, PathGraphLink>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelMultiHashMap<int3, int3> _regionsByChunk =
            new NativeParallelMultiHashMap<int3, int3>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelHashSet<int3> _builtChunks = new NativeParallelHashSet<int3>(INITIAL_CAPACITY, Allocator.Persistent);

        public int BuiltChunkCount => _builtChunks.Count();

        public int RegionCount => _regions.Count();

        public PathGraphView View => new PathGraphView(_regions, _links, _builtChunks);

        public bool IsBuilt(int3 chunk)
        {
            return _builtChunks.Contains(chunk);
        }

        /// <summary>Кладёт построенный чанк, заменяя прежнюю его постройку.</summary>
        public void Apply(int3 chunk, NativeList<PathGraphRegion> regions, NativeList<PathGraphLink> links, NativeList<int3> linkSources)
        {
            Remove(chunk);

            for (int index = 0; index < regions.Length; index++)
            {
                PathGraphRegion region = regions[index];
                _regions[region.Key] = region;
                _regionsByChunk.Add(chunk, region.Key);
            }

            for (int index = 0; index < links.Length; index++)
                _links.Add(linkSources[index], links[index]);

            _builtChunks.Add(chunk);
        }

        public void Remove(int3 chunk)
        {
            if (_builtChunks.Remove(chunk) == false)
                return;

            if (_regionsByChunk.TryGetFirstValue(chunk, out int3 key, out NativeParallelMultiHashMapIterator<int3> iterator))
            {
                do
                {
                    _regions.Remove(key);
                    _links.Remove(key);
                }
                while (_regionsByChunk.TryGetNextValue(out key, ref iterator));
            }

            _regionsByChunk.Remove(chunk);
        }

        public void Dispose()
        {
            _regions.Dispose();
            _links.Dispose();
            _regionsByChunk.Dispose();
            _builtChunks.Dispose();
        }
    }

    /// <summary>Граф глазами задания: только чтение.</summary>
    public readonly struct PathGraphView
    {
        [ReadOnly] private readonly NativeParallelHashMap<int3, PathGraphRegion> _regions;
        [ReadOnly] private readonly NativeParallelMultiHashMap<int3, PathGraphLink> _links;
        [ReadOnly] private readonly NativeParallelHashSet<int3> _builtChunks;

        public PathGraphView(
            NativeParallelHashMap<int3, PathGraphRegion> regions,
            NativeParallelMultiHashMap<int3, PathGraphLink> links,
            NativeParallelHashSet<int3> builtChunks
        )
        {
            _regions = regions;
            _links = links;
            _builtChunks = builtChunks;
        }

        public bool TryGetRegion(int3 key, out PathGraphRegion region)
        {
            return _regions.TryGetValue(key, out region);
        }

        public bool IsBuilt(int3 chunk)
        {
            return _builtChunks.Contains(chunk);
        }

        public bool TryGetFirstLink(int3 from, out PathGraphLink link, out NativeParallelMultiHashMapIterator<int3> iterator)
        {
            return _links.TryGetFirstValue(from, out link, out iterator);
        }

        public bool TryGetNextLink(out PathGraphLink link, ref NativeParallelMultiHashMapIterator<int3> iterator)
        {
            return _links.TryGetNextValue(out link, ref iterator);
        }
    }
}
