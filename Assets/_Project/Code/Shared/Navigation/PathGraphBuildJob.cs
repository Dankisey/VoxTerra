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
    /// Тем же заданием записываются области клеток — только для кусков, где есть опора; поиск берёт их готовыми.
    ///
    /// Однородный чанк почти не стоит работы. В сплошном камне стоять негде. В сплошном воздухе или воде
    /// стоять можно только в нижнем слое — на верхней грани чанка под ним, — поэтому размечается лишь нижний
    /// ряд его кусков.
    /// </remarks>
    [BurstCompile(CompileSynchronously = true)]
    public struct PathGraphBuildJob : IJob
    {
        [ReadOnly] public ChunkBlockReader Blocks;
        public int3 Chunk;

        public NativeHashMap<int3, PathCellFact> Facts;
        public NativeArray<int> Parents;
        public NativeList<PathStep> RegionSteps;
        public NativeList<PathStep> LinkSteps;
        public NativeHashSet<int3> PiecesSeen;
        public NativeHashMap<int3, int3> KeyByCell;
        public NativeHashMap<int3, float4> Sums;
        public NativeHashMap<PathGraphLinkKey, int> LinkIndex;

        public NativeList<PathGraphRegion> Regions;
        public NativeList<PathGraphLink> Links;
        public NativeList<int3> LinkSources;
        public NativeList<int3> LabeledPieces;
        public NativeList<ushort> PieceLabels;

        public void Execute()
        {
            Facts.Clear();
            PiecesSeen.Clear();
            KeyByCell.Clear();
            Sums.Clear();
            LinkIndex.Clear();
            Regions.Clear();
            Links.Clear();
            LinkSources.Clear();
            LabeledPieces.Clear();
            PieceLabels.Clear();

            int piecesToLabel = PiecesThatMayHoldGround();
            int3 firstPiece = Chunk * PathGraphLimits.PIECES_PER_CHUNK_SIDE;
            PathCellFacts<ChunkBlockReader> regionCells = new PathCellFacts<ChunkBlockReader>(Blocks, PathGraphLimits.RegionBody(), Facts);

            for (int index = 0; index < piecesToLabel; index++)
            {
                Facts.Clear();
                PathRegionLabeler.LabelPiece(ref regionCells, firstPiece + PathGraphLimits.PieceOffsetInChunk(index), Parents, RegionSteps, PiecesSeen, KeyByCell, Sums);
            }

            WriteRegions();
            WritePieceLabels(firstPiece, piecesToLabel);

            for (int index = 0; index < piecesToLabel; index++)
                FindLinksFrom(firstPiece + PathGraphLimits.PieceOffsetInChunk(index));

            WriteCosts();
        }

        /// <summary>Сколько первых кусков чанка (снизу вверх) может держать опору.</summary>
        /// <remarks>
        /// В однородном воздухе или воде опора только у нижнего ряда — на верхней грани чанка под ним.
        /// Исключение — вода, над которой уже не вода: её поверхность в верхнем ряду держит пловца.
        /// </remarks>
        private int PiecesThatMayHoldGround()
        {
            if (Blocks.TryGetUniformChunk(Chunk, out bool isSolid) == false)
                return PathGraphLimits.PIECES_PER_CHUNK;

            if (isSolid)
                return 0;

            if (HasSurfaceOnTop())
                return PathGraphLimits.PIECES_PER_CHUNK;

            return PathGraphLimits.PIECES_PER_CHUNK_SIDE * PathGraphLimits.PIECES_PER_CHUNK_SIDE;
        }

        private bool HasSurfaceOnTop()
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(Chunk);
            int3 aboveTop = origin + new int3(0, WorldConstants.CHUNK_SIZE, 0);
            bool isWater = Blocks.GetBlock(origin) == BlockType.Water;

            return isWater && Blocks.GetBlock(aboveTop) != BlockType.Water;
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

        /// <summary>Пишет области клеток кусков, где есть хоть одна клетка опоры.</summary>
        private void WritePieceLabels(int3 firstPiece, int piecesToLabel)
        {
            for (int pieceIndex = 0; pieceIndex < piecesToLabel; pieceIndex++)
            {
                int3 piece = firstPiece + PathGraphLimits.PieceOffsetInChunk(pieceIndex);

                if (HasGround(piece) == false)
                    continue;

                LabeledPieces.Add(piece);

                for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
                {
                    bool isStandable = KeyByCell.TryGetValue(PathGraphLimits.CellAt(piece, index), out int3 key);
                    PieceLabels.Add(isStandable ? (ushort)PathGraphLimits.IndexOf(key) : PathGraph.NOT_STANDABLE);
                }
            }
        }

        private bool HasGround(int3 piece)
        {
            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                if (KeyByCell.ContainsKey(PathGraphLimits.CellAt(piece, index)))
                    return true;
            }

            return false;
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
                        PiecesSeen,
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
            else if (step.Move == PathMove.Climb || step.Move == PathMove.JumpUp)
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
