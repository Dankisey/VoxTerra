using _Project.Code.Shared.World.Chunks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>
    /// Строит геометрию одного чанка: на входе воксели мира, на выходе вершины
    /// и два набора индексов — непрозрачная геометрия и вода.
    /// </summary>
    /// <remarks>
    /// Задание живёт в <c>Shared</c>, потому что тестовая сборка ссылается только на неё,
    /// а проверять тут есть что: граничные грани, затенение углов и выбор диагонали
    /// глазами не ловятся и всплывают через неделю как «странный шов».
    ///
    /// <c>FloatMode.Strict</c> здесь сознательно не нужен: меширование не входит
    /// в симуляцию и не обязано совпадать между машинами побитово. Оно обязано быть
    /// одинаковым только с самим собой.
    ///
    /// Сосед берётся <b>через мировую координату</b>, а не по локальной с проверкой границы:
    /// тогда край чанка обрабатывается тем же кодом, что и середина. Следствие, о котором
    /// надо помнить: нерезидентный сосед отвечает камнем, то есть непрозрачен, то есть грань
    /// на границе будет отброшена. <b>Чанк, замешированный раньше своих соседей, получится
    /// с дырой в стене</b>, и сама она не зарастёт — нужно перемеширование.
    ///
    /// Вершинный буфер у обоих наборов индексов общий: сабмеши меша делят вершины,
    /// и разводить их по двум буферам значило бы дублировать геометрию.
    /// </remarks>
    [BurstCompile]
    public struct ChunkMeshJob : IJob
    {
        /// <summary>Половина стороны блока: от центра блока до его грани.</summary>
        private const float HALF_BLOCK = 0.5f;

        public int3 ChunkCoordinate;

        [ReadOnly] public ChunkStoreView World;
        [ReadOnly] public NativeArray<bool> IsOpaque;
        [ReadOnly] public NativeArray<Color32> BlockColors;

        public NativeList<ChunkVertex> Vertices;
        public NativeList<int> Indices;
        public NativeList<int> WaterIndices;

        public void Execute()
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(ChunkCoordinate);

            for (int y = 0; y < WorldConstants.CHUNK_SIZE; y++)
            {
                for (int z = 0; z < WorldConstants.CHUNK_SIZE; z++)
                {
                    for (int x = 0; x < WorldConstants.CHUNK_SIZE; x++)
                    {
                        int3 local = new int3(x, y, z);
                        BlockType block = World.GetBlock(origin + local);

                        if (IsEmpty(block))
                            continue;

                        for (int direction = 0; direction < ChunkFaces.DIRECTION_COUNT; direction++)
                            EmitFaceIfVisible(local, origin + local, block, direction);
                    }
                }
            }
        }

        private void EmitFaceIfVisible(int3 local, int3 world, BlockType block, int direction)
        {
            ChunkFaces.BasisOf(direction, out int3 normal, out int3 right, out int3 up);

            bool isWater = block == BlockType.Water;

            // Снизу на воду никто не смотрит, а прозрачные грани стоят дороже непрозрачных.
            if (isWater && normal.y < 0)
                return;

            BlockType neighbor = World.GetBlock(world + normal);

            if (IsFaceVisible(block, neighbor) == false)
                return;

            float3 faceCenter = local + new float3(HALF_BLOCK, HALF_BLOCK, HALF_BLOCK) + (float3)normal * HALF_BLOCK;
            Color32 blockColor = BlockColors[(int)block];
            int firstVertex = Vertices.Length;
            float4 occlusion = float4.zero;

            for (int corner = 0; corner < ChunkFaces.CORNER_COUNT; corner++)
            {
                int rightStep = ChunkFaces.RightStepOf(corner);
                int upStep = ChunkFaces.UpStepOf(corner);
                float multiplier = OcclusionAt(world + normal, right, up, rightStep, upStep);

                float3 position = faceCenter + (float3)right * (rightStep - HALF_BLOCK) + (float3)up * (upStep - HALF_BLOCK);

                occlusion[corner] = multiplier;

                Vertices.Add(new ChunkVertex
                {
                    Position = position,
                    Normal = normal,
                    Color = Shade(blockColor, multiplier)
                });
            }

            AddTriangles(firstVertex, occlusion, isWater);
        }

        /// <summary>
        /// Правило отбрасывания граней. Сформулировано через непрозрачность, а не через
        /// «сосед не воздух»: иначе дно под водой исчезает.
        /// </summary>
        private bool IsFaceVisible(BlockType block, BlockType neighbor)
        {
            if (IsOpaque[(int)block])
                return IsOpaque[(int)neighbor] == false;

            return block == BlockType.Water && IsEmpty(neighbor);
        }

        /// <summary>Поток — тот же воздух для глаза: граней у него нет, и вода рядом с ним видна.</summary>
        private static bool IsEmpty(BlockType block)
        {
            return block == BlockType.Air || block == BlockType.Updraft;
        }

        private float OcclusionAt(int3 outward, int3 right, int3 up, int rightStep, int upStep)
        {
            int3 sideRight = rightStep == 1 ? right : -right;
            int3 sideUp = upStep == 1 ? up : -up;

            bool isRightBlocked = IsOpaqueAt(outward + sideRight);
            bool isUpBlocked = IsOpaqueAt(outward + sideUp);
            bool isCornerBlocked = IsOpaqueAt(outward + sideRight + sideUp);

            // Два боковых соседа сразу — это глухой угол: угловой блок отсюда уже не виден,
            // и смотреть на него незачем.
            if (isRightBlocked && isUpBlocked)
                return ChunkFaces.OcclusionMultiplierOf(ChunkFaces.DARKEST_OCCLUSION_LEVEL);

            int blockedCount = CountOf(isRightBlocked) + CountOf(isUpBlocked) + CountOf(isCornerBlocked);

            return ChunkFaces.OcclusionMultiplierOf(ChunkFaces.BRIGHTEST_OCCLUSION_LEVEL - blockedCount);
        }

        private bool IsOpaqueAt(int3 worldPosition)
        {
            return IsOpaque[(int)World.GetBlock(worldPosition)];
        }

        /// <summary>
        /// Режет квад на два треугольника, выбирая диагональ по затенению углов.
        /// </summary>
        /// <remarks>
        /// Без выбора диагонали на плоской стене появляется заметный «ёлочный» шов:
        /// затенение интерполируется вдоль случайно выбранной диагонали, и соседние квады
        /// светлеют в разные стороны. Причину этого шва потом ищут долго.
        /// </remarks>
        private void AddTriangles(int firstVertex, float4 occlusion, bool isWater)
        {
            bool isFlipped = occlusion[0] + occlusion[2] > occlusion[1] + occlusion[3];

            if (isFlipped)
            {
                AddTriangle(firstVertex + 1, firstVertex + 2, firstVertex + 3, isWater);
                AddTriangle(firstVertex + 1, firstVertex + 3, firstVertex + 0, isWater);

                return;
            }

            AddTriangle(firstVertex + 0, firstVertex + 1, firstVertex + 2, isWater);
            AddTriangle(firstVertex + 0, firstVertex + 2, firstVertex + 3, isWater);
        }

        private void AddTriangle(int first, int second, int third, bool isWater)
        {
            if (isWater)
            {
                WaterIndices.Add(first);
                WaterIndices.Add(second);
                WaterIndices.Add(third);

                return;
            }

            Indices.Add(first);
            Indices.Add(second);
            Indices.Add(third);
        }

        private static Color32 Shade(Color32 color, float multiplier)
        {
            return new Color32(
                (byte)(color.r * multiplier),
                (byte)(color.g * multiplier),
                (byte)(color.b * multiplier),
                0
            );
        }

        private static int CountOf(bool isBlocked)
        {
            return isBlocked ? 1 : 0;
        }
    }
}
