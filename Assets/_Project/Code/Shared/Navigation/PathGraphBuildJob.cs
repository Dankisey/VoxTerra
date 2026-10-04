using System;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Строит граф одного чанка: области его 64 кусков и переходы из них — задание Burst.</summary>
    /// <remarks>
    /// Переходы ищутся из клеток своего чанка самыми дальними ходами, какие граф знает, и ведут
    /// в области своих и соседних кусков: соседние размечаются тут же, тем же кодом, поэтому ключи
    /// совпадают с теми, что построит сосед. Переходы в обратную сторону строит соседний чанк.
    /// Ширина и высота прохода — наибольшие по всем парам клеток перехода.
    ///
    /// Тем же заданием строится кэш клеток чанка: область каждой клетки и флаги проходимости для каждого
    /// заведённого телосложения (<see cref="PathBlockSums"/>).
    /// </remarks>
    [BurstCompile(CompileSynchronously = true)]
    public struct PathGraphBuildJob : IJob
    {
        private const int PIECES_PER_CHUNK_SIDE = WorldConstants.CHUNK_SIZE / PathGraphLimits.PIECE_SIZE;

        [ReadOnly] public ChunkBlockReader Blocks;
        public int3 Chunk;

        public NativeHashMap<int3, PathCellFact> Facts;
        public NativeArray<int> Parents;
        public NativeList<PathStep> RegionSteps;
        public NativeList<PathStep> LinkSteps;
        public NativeHashSet<int3> LabeledPieces;
        public NativeHashMap<int3, int3> KeyByCell;
        public NativeHashMap<int3, float4> Sums;
        public NativeHashMap<PathGraphLinkKey, int> LinkIndex;

        [ReadOnly] public NativeArray<PathBodyClass> BodyClasses;
        public NativeArray<int> SolidSums;
        public NativeArray<int> WaterSums;

        public NativeList<PathGraphRegion> Regions;
        public NativeList<PathGraphLink> Links;
        public NativeList<int3> LinkSources;
        public NativeArray<ushort> RegionIndices;
        public NativeArray<byte> BodyFlags;

        public void Execute()
        {
            Facts.Clear();
            LabeledPieces.Clear();
            KeyByCell.Clear();
            Sums.Clear();
            LinkIndex.Clear();
            Regions.Clear();
            Links.Clear();
            LinkSources.Clear();

            int3 firstPiece = Chunk * PIECES_PER_CHUNK_SIDE;
            PathCellFacts<ChunkBlockReader> regionCells = new PathCellFacts<ChunkBlockReader>(Blocks, PathGraphLimits.RegionBody(), Facts);

            for (int index = 0; index < PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE; index++)
            {
                Facts.Clear();
                PathRegionLabeler.LabelPiece(ref regionCells, firstPiece + PieceOffsetOf(index), Parents, RegionSteps, LabeledPieces, KeyByCell, Sums);
            }

            WriteRegions();
            WriteRegionIndices();
            WriteBodyFlags();

            for (int index = 0; index < PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE; index++)
                FindLinksFrom(firstPiece + PieceOffsetOf(index));

            WriteCosts();
        }

        private void WriteRegions()
        {
            NativeKeyValueArrays<int3, float4> ownSums = Sums.GetKeyValueArrays(Allocator.Temp);

            for (int index = 0; index < ownSums.Length; index++)
            {
                float4 sum = ownSums.Values[index];
                Regions.Add(new PathGraphRegion { Key = ownSums.Keys[index], Center = sum.xyz / sum.w, Chunk = Chunk });
            }

            ownSums.Dispose();
        }

        private void WriteRegionIndices()
        {
            int3 chunkOrigin = ChunkCoordinates.ToWorldOrigin(Chunk);

            for (int index = 0; index < WorldConstants.CHUNK_VOLUME; index++)
            {
                int3 cell = chunkOrigin + LocalCellAt(index);
                bool isStandable = KeyByCell.TryGetValue(cell, out int3 key);
                RegionIndices[index] = isStandable ? (ushort)PathGraphLimits.IndexOf(key) : PathGraph.NOT_STANDABLE;
            }
        }

        private void WriteBodyFlags()
        {
            if (BodyClasses.Length == 0)
                return;

            PathBlockSums.Fill(Blocks, Chunk, SolidSums, WaterSums);
            int3 chunkOrigin = ChunkCoordinates.ToWorldOrigin(Chunk);
            int3 sumsOrigin = PathBlockSums.OriginOf(Chunk);

            for (int classIndex = 0; classIndex < BodyClasses.Length; classIndex++)
            {
                PathBodyClass bodyClass = BodyClasses[classIndex];
                int classOffset = classIndex * WorldConstants.CHUNK_VOLUME;

                for (int index = 0; index < WorldConstants.CHUNK_VOLUME; index++)
                {
                    int3 cell = chunkOrigin + LocalCellAt(index);
                    BodyFlags[classOffset + index] = FlagsOf(bodyClass, cell, sumsOrigin);
                }
            }
        }

        /// <remarks>Те же блоки, что у <see cref="PathStepRules"/>: коробка тела, слой опоры под ней, вода у ступней и кольцом вокруг.</remarks>
        private byte FlagsOf(PathBodyClass bodyClass, int3 cell, int3 sumsOrigin)
        {
            int width = bodyClass.Width;
            int below = (width & 1) == 1 ? (width - 1) / 2 : width / 2;
            int above = width - 1 - below;
            int2 footMin = cell.xz - below;
            int2 footMax = cell.xz + above;
            int top = cell.y + bodyClass.HeightBlocks - 1;
            byte flags = 0;

            if (PathBlockSums.CountIn(SolidSums, sumsOrigin, new int3(footMin.x, cell.y, footMin.y), new int3(footMax.x, top, footMax.y)) == 0)
                flags |= PathCellFlags.ROOM;

            if (PathBlockSums.CountIn(SolidSums, sumsOrigin, new int3(footMin.x, cell.y - 1, footMin.y), new int3(footMax.x, cell.y - 1, footMax.y)) > 0)
                flags |= PathCellFlags.SUPPORT;

            if (PathBlockSums.CountIn(WaterSums, sumsOrigin, new int3(footMin.x, cell.y, footMin.y), new int3(footMax.x, cell.y, footMax.y)) > 0)
                flags |= PathCellFlags.IN_WATER;

            if (PathBlockSums.CountIn(WaterSums, sumsOrigin, new int3(footMin.x - 1, cell.y - 1, footMin.y - 1), new int3(footMax.x + 1, cell.y, footMax.y + 1)) > 0)
                flags |= PathCellFlags.NEAR_WATER;

            return flags;
        }

        private static int3 LocalCellAt(int index)
        {
            int x = index % WorldConstants.CHUNK_SIZE;
            int z = index / WorldConstants.CHUNK_SIZE % WorldConstants.CHUNK_SIZE;
            int y = index / (WorldConstants.CHUNK_SIZE * WorldConstants.CHUNK_SIZE);

            return new int3(x, y, z);
        }

        private void FindLinksFrom(int3 piece)
        {
            Facts.Clear();
            PathCellFacts<ChunkBlockReader> regionCells = new PathCellFacts<ChunkBlockReader>(Blocks, PathGraphLimits.RegionBody(), Facts);
            PathCellFacts<ChunkBlockReader> linkCells = new PathCellFacts<ChunkBlockReader>(Blocks, PathGraphLimits.LinkBody(), Facts);

            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                int3 cell = PathGraphLimits.CellAt(piece, index);

                if (KeyByCell.TryGetValue(cell, out int3 fromKey) == false)
                    continue;

                PathStepRules.FindSteps(ref linkCells, cell, LinkSteps);

                for (int stepIndex = 0; stepIndex < LinkSteps.Length; stepIndex++)
                {
                    PathStep step = LinkSteps[stepIndex];
                    bool hasTarget = PathRegionLabeler.TryGetKey(
                        ref regionCells,
                        step.To,
                        Parents,
                        RegionSteps,
                        LabeledPieces,
                        KeyByCell,
                        Sums,
                        out int3 toKey
                    );

                    if (hasTarget == false || math.all(toKey == fromKey))
                        continue;

                    AddLink(fromKey, toKey, cell, step);
                }
            }
        }

        private void AddLink(int3 fromKey, int3 toKey, int3 fromCell, PathStep step)
        {
            ClassifyMove(fromCell, step, out PathGraphMove move, out byte blocks);
            PathGraphLinkKey linkKey = new PathGraphLinkKey(fromKey, toKey, move, blocks);

            if (LinkIndex.TryGetValue(linkKey, out int index) == false)
            {
                index = Links.Length;
                LinkIndex.Add(linkKey, index);
                Links.Add(new PathGraphLink { To = toKey, Move = move, Blocks = blocks, MaxWidth = 1, MaxHeight = 1 });
                LinkSources.Add(fromKey);
            }

            PathGraphLink link = Links[index];
            WidenToFit(ref link, fromCell, step.To);
            Links[index] = link;
        }

        /// <remarks>Ступень и сход на блок умеет любой вид, поэтому для графа это просто шаг.</remarks>
        private static void ClassifyMove(int3 fromCell, PathStep step, out PathGraphMove move, out byte blocks)
        {
            int3 delta = step.To - fromCell;
            int rise = delta.y;
            int distance = math.max(math.abs(delta.x), math.abs(delta.z));
            bool isWalk = step.Move == PathMove.Walk || step.Move == PathMove.StepUp || (step.Move == PathMove.Fall && rise == -1);

            if (isWalk)
            {
                move = PathGraphMove.Walk;
                blocks = 0;
            }
            else if (step.Move == PathMove.Fall)
            {
                move = PathGraphMove.Fall;
                blocks = (byte)(-rise);
            }
            else if (step.Move == PathMove.Climb)
            {
                move = PathGraphMove.Rise;
                blocks = (byte)rise;
            }
            else
            {
                move = PathGraphMove.Jump;
                blocks = (byte)distance;
            }
        }

        private void WidenToFit(ref PathGraphLink link, int3 from, int3 to)
        {
            for (int width = link.MaxWidth + 1; width <= PathGraphLimits.MAX_WIDTH; width++)
            {
                PathAgent body = PathGraphLimits.BodyOfSize(width, 1);
                bool fits = PathStepRules.IsStandable(Blocks, body, from) && PathStepRules.IsStandable(Blocks, body, to);

                if (fits == false)
                    break;

                link.MaxWidth = (byte)width;
            }

            for (int height = link.MaxHeight + 1; height <= PathGraphLimits.MAX_HEIGHT; height++)
            {
                PathAgent body = PathGraphLimits.BodyOfSize(1, height);
                bool fits = PathStepRules.HasRoom(Blocks, body, from) && PathStepRules.HasRoom(Blocks, body, to);

                if (fits == false)
                    break;

                link.MaxHeight = (byte)height;
            }
        }

        private void WriteCosts()
        {
            for (int index = 0; index < Links.Length; index++)
            {
                PathGraphLink link = Links[index];
                float3 from = CenterOf(LinkSources[index]);
                float3 to = CenterOf(link.To);
                link.Cost = math.distance(from, to);
                Links[index] = link;
            }
        }

        private float3 CenterOf(int3 key)
        {
            float4 sum = Sums[key];

            return sum.xyz / sum.w;
        }

        private static int3 PieceOffsetOf(int index)
        {
            int x = index % PIECES_PER_CHUNK_SIDE;
            int z = index / PIECES_PER_CHUNK_SIDE % PIECES_PER_CHUNK_SIDE;
            int y = index / (PIECES_PER_CHUNK_SIDE * PIECES_PER_CHUNK_SIDE);

            return new int3(x, y, z);
        }
    }

    /// <summary>Переход без размеров: откуда, куда, каким ходом и на сколько блоков.</summary>
    public readonly struct PathGraphLinkKey : IEquatable<PathGraphLinkKey>
    {
        private readonly int3 _from;
        private readonly int3 _to;
        private readonly byte _move;
        private readonly byte _blocks;

        public PathGraphLinkKey(int3 from, int3 to, PathGraphMove move, byte blocks)
        {
            _from = from;
            _to = to;
            _move = (byte)move;
            _blocks = blocks;
        }

        public bool Equals(PathGraphLinkKey other)
        {
            return math.all(_from == other._from) && math.all(_to == other._to) && _move == other._move && _blocks == other._blocks;
        }

        public override int GetHashCode()
        {
            return (int)math.hash(new uint4(math.hash(_from), math.hash(_to), _move, _blocks));
        }
    }
}
