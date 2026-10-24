using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public readonly struct PathRegionLabeler
    {
        private const int NOT_STANDABLE = -1;

        public void LabelPieceIfNew<TBlocks>(
            ref PathCellFacts<TBlocks> regionCells,
            int3 piece,
            NativeArray<int> parents,
            NativeList<PathStep> steps,
            NativeHashSet<int3> labeledPieces,
            NativeHashMap<int3, int3> keyByCell,
            NativeHashMap<int3, float4> sums
        )
            where TBlocks : struct, IBlockReader
        {
            if (labeledPieces.Add(piece) == false)
                return;

            FindStandable(ref regionCells, piece, parents);
            JoinNeighbours(ref regionCells, piece, parents, steps);
            WriteKeys(piece, parents, keyByCell, sums);
        }

        public bool TryGetKey<TBlocks>(
            ref PathCellFacts<TBlocks> regionCells,
            int3 cell,
            NativeArray<int> parents,
            NativeList<PathStep> steps,
            NativeHashSet<int3> labeledPieces,
            NativeHashMap<int3, int3> keyByCell,
            NativeHashMap<int3, float4> sums,
            out int3 key
        )
            where TBlocks : struct, IBlockReader
        {
            LabelPieceIfNew(ref regionCells, default(PathGraphLimits).PieceOf(cell), parents, steps, labeledPieces, keyByCell, sums);

            return keyByCell.TryGetValue(cell, out key);
        }

        private void FindStandable<TBlocks>(ref PathCellFacts<TBlocks> regionCells, int3 piece, NativeArray<int> parents)
            where TBlocks : struct, IBlockReader
        {
            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                int3 cell = default(PathGraphLimits).CellAt(piece, index);
                parents[index] = regionCells.IsStandable(cell) ? index : NOT_STANDABLE;
            }
        }

        private void JoinNeighbours<TBlocks>(
            ref PathCellFacts<TBlocks> regionCells,
            int3 piece,
            NativeArray<int> parents,
            NativeList<PathStep> steps
        )
            where TBlocks : struct, IBlockReader
        {
            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                if (parents[index] == NOT_STANDABLE)
                    continue;

                int3 cell = default(PathGraphLimits).CellAt(piece, index);
                default(PathStepRules).FindSteps(ref regionCells, cell, steps);

                for (int stepIndex = 0; stepIndex < steps.Length; stepIndex++)
                {
                    int3 target = steps[stepIndex].To;
                    bool isInsidePiece = math.all(default(PathGraphLimits).PieceOf(target) == piece);

                    if (isInsidePiece == false)
                        continue;

                    int targetIndex = default(PathGraphLimits).IndexOf(target);

                    if (parents[targetIndex] != NOT_STANDABLE)
                        Join(parents, index, targetIndex);
                }
            }
        }

        private void WriteKeys(int3 piece, NativeArray<int> parents, NativeHashMap<int3, int3> keyByCell, NativeHashMap<int3, float4> sums)
        {
            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                if (parents[index] == NOT_STANDABLE)
                    continue;

                int3 cell = default(PathGraphLimits).CellAt(piece, index);
                int3 key = default(PathGraphLimits).CellAt(piece, RootOf(parents, index));
                keyByCell[cell] = key;

                sums.TryGetValue(key, out float4 sum);
                sums[key] = sum + new float4(cell, 1f);
            }
        }

        private void Join(NativeArray<int> parents, int first, int second)
        {
            int firstRoot = RootOf(parents, first);
            int secondRoot = RootOf(parents, second);

            if (firstRoot == secondRoot)
                return;

            int smaller = math.min(firstRoot, secondRoot);
            int larger = math.max(firstRoot, secondRoot);
            parents[larger] = smaller;
        }

        private int RootOf(NativeArray<int> parents, int index)
        {
            int root = index;

            while (parents[root] != root)
                root = parents[root];

            while (parents[index] != root)
            {
                int next = parents[index];
                parents[index] = root;
                index = next;
            }

            return root;
        }
    }
}
