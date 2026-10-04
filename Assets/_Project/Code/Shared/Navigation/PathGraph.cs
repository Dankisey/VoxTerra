using System;
using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>
    /// Граф связности для прогруженных вокруг игроков чанков: области кусков 8³, переходы между ними
    /// и область каждой клетки.
    /// </summary>
    /// <remarks>
    /// Нативная память и смена данных только на главном потоке: граф достраивает конвейер чанков между
    /// тиками, а поиски пути читают его заданиями, которые кончаются внутри тика. Одновременно граф
    /// никто не читает и не пишет.
    ///
    /// Чанк попадает в граф, когда построен со всеми соседями, и уходит вместе с выгрузкой. Переходы
    /// соседей в выгруженный чанк остаются и ведут в пустоту: поиск считает такую область неизвестной,
    /// а не стеной. Области клеток живут в слотах по чанку; освобождённый слот берёт следующий чанк.
    ///
    /// Кэша проходимости клеток по телосложениям здесь нет: замер 2026-10-04 дал 10–15% к скорости поиска
    /// при втрое более дорогой постройке. Он лежит в истории git (коммит 396979a), если узкое место сменится.
    /// </remarks>
    public sealed class PathGraph : IDisposable
    {
        public const ushort NOT_STANDABLE = ushort.MaxValue;

        private const int INITIAL_CAPACITY = 4096;

        private readonly List<int> _freeCacheSlots = new List<int>();

        private NativeParallelHashMap<int3, PathGraphRegion> _regions =
            new NativeParallelHashMap<int3, PathGraphRegion>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelMultiHashMap<int3, PathGraphLink> _links =
            new NativeParallelMultiHashMap<int3, PathGraphLink>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelMultiHashMap<int3, int3> _regionsByChunk =
            new NativeParallelMultiHashMap<int3, int3>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelHashMap<int3, int> _cacheSlotByChunk = new NativeParallelHashMap<int3, int>(INITIAL_CAPACITY, Allocator.Persistent);
        private NativeList<ushort> _regionIndices = new NativeList<ushort>(Allocator.Persistent);
        private int _cacheSlotCount;

        public int BuiltChunkCount => _cacheSlotByChunk.Count();

        public int RegionCount => _regions.Count();

        public PathGraphView View => new PathGraphView(_regions, _links, _cacheSlotByChunk, _regionIndices);

        public bool IsBuilt(int3 chunk)
        {
            return _cacheSlotByChunk.ContainsKey(chunk);
        }

        /// <summary>Кладёт построенный чанк, заменяя прежнюю его постройку.</summary>
        public void Apply(
            int3 chunk,
            NativeList<PathGraphRegion> regions,
            NativeList<PathGraphLink> links,
            NativeList<int3> linkSources,
            NativeArray<ushort> regionIndices
        )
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

            int slot = TakeCacheSlot();
            NativeArray<ushort>.Copy(regionIndices, 0, _regionIndices.AsArray(), slot * WorldConstants.CHUNK_VOLUME, WorldConstants.CHUNK_VOLUME);

            _cacheSlotByChunk.Add(chunk, slot);
        }

        public void Remove(int3 chunk)
        {
            if (_cacheSlotByChunk.TryGetValue(chunk, out int slot) == false)
                return;

            _cacheSlotByChunk.Remove(chunk);
            _freeCacheSlots.Add(slot);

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
            _cacheSlotByChunk.Dispose();
            _regionIndices.Dispose();
        }

        private int TakeCacheSlot()
        {
            if (_freeCacheSlots.Count > 0)
            {
                int reused = _freeCacheSlots[_freeCacheSlots.Count - 1];
                _freeCacheSlots.RemoveAt(_freeCacheSlots.Count - 1);

                return reused;
            }

            int slot = _cacheSlotCount;
            _cacheSlotCount++;
            _regionIndices.ResizeUninitialized(_cacheSlotCount * WorldConstants.CHUNK_VOLUME);

            return slot;
        }
    }

    /// <summary>Граф и области клеток глазами задания: только чтение.</summary>
    public readonly struct PathGraphView
    {
        [ReadOnly] private readonly NativeParallelHashMap<int3, PathGraphRegion> _regions;
        [ReadOnly] private readonly NativeParallelMultiHashMap<int3, PathGraphLink> _links;
        [ReadOnly] private readonly NativeParallelHashMap<int3, int> _cacheSlotByChunk;
        [ReadOnly] private readonly NativeList<ushort> _regionIndices;

        public PathGraphView(
            NativeParallelHashMap<int3, PathGraphRegion> regions,
            NativeParallelMultiHashMap<int3, PathGraphLink> links,
            NativeParallelHashMap<int3, int> cacheSlotByChunk,
            NativeList<ushort> regionIndices
        )
        {
            _regions = regions;
            _links = links;
            _cacheSlotByChunk = cacheSlotByChunk;
            _regionIndices = regionIndices;
        }

        public bool TryGetRegion(int3 key, out PathGraphRegion region)
        {
            return _regions.TryGetValue(key, out region);
        }

        public bool IsBuilt(int3 chunk)
        {
            return _cacheSlotByChunk.ContainsKey(chunk);
        }

        public bool TryGetFirstLink(int3 from, out PathGraphLink link, out NativeParallelMultiHashMapIterator<int3> iterator)
        {
            return _links.TryGetFirstValue(from, out link, out iterator);
        }

        public bool TryGetNextLink(out PathGraphLink link, ref NativeParallelMultiHashMapIterator<int3> iterator)
        {
            return _links.TryGetNextValue(out link, ref iterator);
        }

        /// <summary>Область клетки из кэша; <c>false</c> — чанк не построен, кэш об этой клетке не знает.</summary>
        /// <param name="isStandable">Стоит ли в клетке эталонное тело; если нет, области у неё нет.</param>
        public bool TryGetRegionKey(int3 cell, out int3 key, out bool isStandable)
        {
            key = default(int3);
            isStandable = false;

            if (TryGetCellIndex(cell, out int slot, out int cellIndex) == false)
                return false;

            ushort regionIndex = _regionIndices[slot * WorldConstants.CHUNK_VOLUME + cellIndex];
            isStandable = regionIndex != PathGraph.NOT_STANDABLE;

            if (isStandable)
                key = PathGraphLimits.CellAt(PathGraphLimits.PieceOf(cell), regionIndex);

            return true;
        }

        private bool TryGetCellIndex(int3 cell, out int slot, out int cellIndex)
        {
            cellIndex = 0;

            if (_cacheSlotByChunk.TryGetValue(ChunkCoordinates.ToChunk(cell), out slot) == false)
                return false;

            int3 local = ChunkCoordinates.ToLocal(cell);
            cellIndex = (local.y * WorldConstants.CHUNK_SIZE + local.z) * WorldConstants.CHUNK_SIZE + local.x;

            return true;
        }
    }
}
