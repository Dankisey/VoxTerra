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
    /// а не стеной.
    ///
    /// Области клеток хранятся только для кусков 8³, где есть хоть одна клетка опоры — на рельефе с пещерами
    /// это около 6% кусков. Кусок построенного чанка, которого нет в хранилище, — «стоять негде».
    ///
    /// Кэша проходимости клеток по телосложениям здесь нет: замер 2026-10-04 дал 10–15% к скорости поиска
    /// при втрое более дорогой постройке. Он лежит в истории git (коммит 396979a), если узкое место сменится.
    /// </remarks>
    public sealed class PathGraph : IDisposable
    {
        public const ushort NOT_STANDABLE = ushort.MaxValue;

        private const int INITIAL_CAPACITY = 4096;

        private readonly List<int> _freeLabelSlots = new List<int>();

        private NativeParallelHashMap<int3, PathGraphRegion> _regions =
            new NativeParallelHashMap<int3, PathGraphRegion>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelMultiHashMap<int3, PathGraphLink> _links =
            new NativeParallelMultiHashMap<int3, PathGraphLink>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelMultiHashMap<int3, int3> _regionsByChunk =
            new NativeParallelMultiHashMap<int3, int3>(INITIAL_CAPACITY, Allocator.Persistent);

        private NativeParallelHashSet<int3> _builtChunks = new NativeParallelHashSet<int3>(INITIAL_CAPACITY, Allocator.Persistent);
        private NativeParallelHashMap<int3, int> _labelSlotByPiece = new NativeParallelHashMap<int3, int>(INITIAL_CAPACITY, Allocator.Persistent);
        private NativeList<ushort> _pieceLabels = new NativeList<ushort>(Allocator.Persistent);
        private int _labelSlotCount;

        public int BuiltChunkCount => _builtChunks.Count();

        /// <summary>Сколько кусков с опорой хранят области клеток.</summary>
        public int LabeledPieceCount => _labelSlotByPiece.Count();

        public int RegionCount => _regions.Count();

        public PathGraphView View => new PathGraphView(_regions, _links, _builtChunks, _labelSlotByPiece, _pieceLabels);

        public bool IsBuilt(int3 chunk)
        {
            return _builtChunks.Contains(chunk);
        }

        /// <summary>Кладёт построенный чанк, заменяя прежнюю его постройку.</summary>
        public void Apply(
            int3 chunk,
            NativeList<PathGraphRegion> regions,
            NativeList<PathGraphLink> links,
            NativeList<int3> linkSources,
            NativeList<int3> labeledPieces,
            NativeList<ushort> pieceLabels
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

            for (int index = 0; index < labeledPieces.Length; index++)
            {
                int slot = TakeLabelSlot();
                NativeArray<ushort>.Copy(
                    pieceLabels.AsArray(),
                    index * PathGraphLimits.PIECE_VOLUME,
                    _pieceLabels.AsArray(),
                    slot * PathGraphLimits.PIECE_VOLUME,
                    PathGraphLimits.PIECE_VOLUME
                );
                _labelSlotByPiece.Add(labeledPieces[index], slot);
            }

            _builtChunks.Add(chunk);
        }

        public void Remove(int3 chunk)
        {
            if (_builtChunks.Remove(chunk) == false)
                return;

            ForgetPieceLabels(chunk);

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
            _labelSlotByPiece.Dispose();
            _pieceLabels.Dispose();
        }

        private void ForgetPieceLabels(int3 chunk)
        {
            int3 firstPiece = chunk * PathGraphLimits.PIECES_PER_CHUNK_SIDE;

            for (int index = 0; index < PathGraphLimits.PIECES_PER_CHUNK; index++)
            {
                int3 piece = firstPiece + PathGraphLimits.PieceOffsetInChunk(index);

                if (_labelSlotByPiece.TryGetValue(piece, out int slot) == false)
                    continue;

                _labelSlotByPiece.Remove(piece);
                _freeLabelSlots.Add(slot);
            }
        }

        private int TakeLabelSlot()
        {
            if (_freeLabelSlots.Count > 0)
            {
                int reused = _freeLabelSlots[_freeLabelSlots.Count - 1];
                _freeLabelSlots.RemoveAt(_freeLabelSlots.Count - 1);

                return reused;
            }

            int slot = _labelSlotCount;
            _labelSlotCount++;
            _pieceLabels.ResizeUninitialized(_labelSlotCount * PathGraphLimits.PIECE_VOLUME);

            return slot;
        }
    }

    /// <summary>Граф и области клеток глазами задания: только чтение.</summary>
    public readonly struct PathGraphView
    {
        [ReadOnly] private readonly NativeParallelHashMap<int3, PathGraphRegion> _regions;
        [ReadOnly] private readonly NativeParallelMultiHashMap<int3, PathGraphLink> _links;
        [ReadOnly] private readonly NativeParallelHashSet<int3> _builtChunks;
        [ReadOnly] private readonly NativeParallelHashMap<int3, int> _labelSlotByPiece;
        [ReadOnly] private readonly NativeList<ushort> _pieceLabels;

        public PathGraphView(
            NativeParallelHashMap<int3, PathGraphRegion> regions,
            NativeParallelMultiHashMap<int3, PathGraphLink> links,
            NativeParallelHashSet<int3> builtChunks,
            NativeParallelHashMap<int3, int> labelSlotByPiece,
            NativeList<ushort> pieceLabels
        )
        {
            _regions = regions;
            _links = links;
            _builtChunks = builtChunks;
            _labelSlotByPiece = labelSlotByPiece;
            _pieceLabels = pieceLabels;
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

        /// <summary>Область клетки из кэша; <c>false</c> — чанк не построен, кэш об этой клетке не знает.</summary>
        /// <param name="isStandable">Стоит ли в клетке эталонное тело; если нет, области у неё нет.</param>
        public bool TryGetRegionKey(int3 cell, out int3 key, out bool isStandable)
        {
            key = default(int3);
            isStandable = false;

            if (_builtChunks.Contains(ChunkCoordinates.ToChunk(cell)) == false)
                return false;

            int3 piece = PathGraphLimits.PieceOf(cell);

            if (_labelSlotByPiece.TryGetValue(piece, out int slot) == false)
                return true;

            ushort regionIndex = _pieceLabels[slot * PathGraphLimits.PIECE_VOLUME + PathGraphLimits.IndexOf(cell)];
            isStandable = regionIndex != PathGraph.NOT_STANDABLE;

            if (isStandable)
                key = PathGraphLimits.CellAt(piece, regionIndex);

            return true;
        }
    }
}
