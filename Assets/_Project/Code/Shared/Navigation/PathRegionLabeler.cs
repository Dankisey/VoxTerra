using _Project.Code.Shared.World;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Делит кусок 8³ на связные области и даёт каждой клетке ключ её области.</summary>
    /// <remarks>
    /// Статический ради заданий Burst: им пользуются и строитель графа, и поиск пути — первый размечает
    /// куски чанка, второй узнаёт область старта и цели. Код один, поэтому ключи у них совпадают.
    ///
    /// Клетки объединяются, если эталонное тело переходит из одной в другую шагом, ступенью или сходом
    /// на блок, не выходя из куска. Объединение без учёта направления: если ход есть хоть в одну сторону,
    /// клетки в одной области. Это может только расширить связность, а не потерять её, и ответ графа
    /// «пути нет» остаётся честным. Корень объединения — клетка с меньшим номером, поэтому ключ области —
    /// её первая клетка, при любом порядке обхода.
    /// </remarks>
    public static class PathRegionLabeler
    {
        private const int NOT_STANDABLE = -1;

        /// <summary>Размечает кусок, если он ещё не размечен.</summary>
        /// <param name="keyByCell">Сюда ложится ключ области каждой клетки, где тело стоит.</param>
        /// <param name="sums">Сюда ложится сумма координат клеток области (xyz) и их число (w).</param>
        public static void LabelPiece<TBlocks>(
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

        /// <summary>Ключ области клетки; <c>false</c> — тело в ней не стоит.</summary>
        public static bool TryGetKey<TBlocks>(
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
            LabelPiece(ref regionCells, PathGraphLimits.PieceOf(cell), parents, steps, labeledPieces, keyByCell, sums);

            return keyByCell.TryGetValue(cell, out key);
        }

        private static void FindStandable<TBlocks>(ref PathCellFacts<TBlocks> regionCells, int3 piece, NativeArray<int> parents)
            where TBlocks : struct, IBlockReader
        {
            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                int3 cell = PathGraphLimits.CellAt(piece, index);
                parents[index] = regionCells.IsStandable(cell) ? index : NOT_STANDABLE;
            }
        }

        private static void JoinNeighbours<TBlocks>(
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

                int3 cell = PathGraphLimits.CellAt(piece, index);
                PathStepRules.FindSteps(ref regionCells, cell, steps);

                for (int stepIndex = 0; stepIndex < steps.Length; stepIndex++)
                {
                    int3 target = steps[stepIndex].To;
                    bool isInsidePiece = math.all(PathGraphLimits.PieceOf(target) == piece);

                    if (isInsidePiece == false)
                        continue;

                    int targetIndex = PathGraphLimits.IndexOf(target);

                    if (parents[targetIndex] != NOT_STANDABLE)
                        Join(parents, index, targetIndex);
                }
            }
        }

        private static void WriteKeys(int3 piece, NativeArray<int> parents, NativeHashMap<int3, int3> keyByCell, NativeHashMap<int3, float4> sums)
        {
            for (int index = 0; index < PathGraphLimits.PIECE_VOLUME; index++)
            {
                if (parents[index] == NOT_STANDABLE)
                    continue;

                int3 cell = PathGraphLimits.CellAt(piece, index);
                int3 key = PathGraphLimits.CellAt(piece, RootOf(parents, index));
                keyByCell[cell] = key;

                sums.TryGetValue(key, out float4 sum);
                sums[key] = sum + new float4(cell, 1f);
            }
        }

        private static void Join(NativeArray<int> parents, int first, int second)
        {
            int firstRoot = RootOf(parents, first);
            int secondRoot = RootOf(parents, second);

            if (firstRoot == secondRoot)
                return;

            int smaller = math.min(firstRoot, secondRoot);
            int larger = math.max(firstRoot, secondRoot);
            parents[larger] = smaller;
        }

        private static int RootOf(NativeArray<int> parents, int index)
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
