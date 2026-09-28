using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Shared.World.Streaming;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.World
{
    /// <summary>
    /// Политика резидентности: сколько чанков нужно вокруг центров, в каком порядке
    /// их грузить и какие из них подземные.
    /// </summary>
    /// <remarks>
    /// Глазами эти правила не проверяются: ошибка в них выглядит как «мир иногда
    /// не догружается» или «фризит на ровном месте», и ищут её долго. Класс поэтому
    /// и сделан чистым — без заданий, нативной памяти и Unity.
    /// </remarks>
    [TestFixture]
    public sealed class ChunkResidencyPolicyTests
    {
        private const int SEED = 12345;

        /// <summary>
        /// Параметры рельефа задаются в коде, а не читаются из ассета: тест обязан проверять
        /// правила резидентности, а не содержимое файла в <c>Settings/</c>.
        /// </summary>
        private static readonly TerrainParams Terrain = TerrainParams.Default;
        private const int RADIUS = 3;
        private const int UNDERGROUND_MESH_RADIUS = 2;

        /// <summary>Насколько далеко от начала координат тест ищет колонну нужной высоты.</summary>
        private const int COLUMN_SEARCH_RANGE = 64;

        private ChunkResidencyPolicy _policy;

        [SetUp]
        public void SetUp()
        {
            _policy = new ChunkResidencyPolicy();
        }

        [Test]
        public void SingleCenter_CoversItsSquareTimesTheWholeHeight()
        {
            Rebuild(new ResidencyCenter(int3.zero, RADIUS, true));

            int side = 2 * RADIUS + 1;

            Assert.That(_policy.Requests.Count, Is.EqualTo(side * side * WorldConstants.WORLD_HEIGHT_CHUNKS));
        }

        [Test]
        public void OverlappingCenters_DoNotCountSharedChunksTwice()
        {
            Rebuild(new ResidencyCenter(int3.zero, RADIUS, true));

            int single = _policy.Requests.Count;

            Rebuild(
                new ResidencyCenter(int3.zero, RADIUS, true),
                new ResidencyCenter(new int3(1, 0, 0), RADIUS, true)
            );

            Assert.That(_policy.Requests.Count, Is.LessThan(single * 2));
            Assert.That(_policy.Requests.Count, Is.GreaterThan(single));
        }

        [Test]
        public void Requests_AreSortedFromTheNearestChunkToTheFarthest()
        {
            Rebuild(new ResidencyCenter(int3.zero, RADIUS, true));

            for (int request = 1; request < _policy.Requests.Count; request++)
                Assert.That(_policy.Requests[request].Priority, Is.GreaterThanOrEqualTo(_policy.Requests[request - 1].Priority));
        }

        [Test]
        public void NearChunk_HasSmallerPriorityThanFarChunk()
        {
            Rebuild(new ResidencyCenter(int3.zero, RADIUS, true));

            Assert.That(_policy.TryGet(int3.zero, out ChunkRequest near), Is.True);
            Assert.That(_policy.TryGet(new int3(RADIUS, 0, 0), out ChunkRequest far), Is.True);
            Assert.That(near.Priority, Is.LessThan(far.Priority));
        }

        [Test]
        public void CenterWithoutMesh_AsksForDataOnly()
        {
            Rebuild(new ResidencyCenter(int3.zero, RADIUS, false));

            for (int request = 0; request < _policy.Requests.Count; request++)
                Assert.That(_policy.Requests[request].NeedsMesh, Is.False, "Чанк " + _policy.Requests[request].Coordinate);
        }

        [Test]
        public void ChunkAboveEveryHill_IsNotUnderground()
        {
            int topLayer = WorldConstants.WORLD_HEIGHT_CHUNKS - 1;

            Assert.That(ChunkResidencyPolicy.IsUnderground(new int3(0, topLayer, 0), SEED, Terrain), Is.False);
        }

        [Test]
        public void BottomChunkUnderHighTerrain_IsUnderground()
        {
            int2 column = ColumnWithSurfaceAboveSeaLevel();

            Assert.That(ChunkResidencyPolicy.IsUnderground(new int3(column.x, 0, column.y), SEED, Terrain), Is.True);
        }

        [Test]
        public void UndergroundChunkOutsideItsMeshRadius_NeedsDataButNoMesh()
        {
            int2 column = ColumnWithSurfaceAboveSeaLevel();
            int3 center = new int3(column.x, 0, column.y);
            int3 far = center + new int3(RADIUS, 0, 0);

            Rebuild(new ResidencyCenter(center, RADIUS, true));

            Assert.That(ChunkResidencyPolicy.IsUnderground(far, SEED, Terrain), Is.True, "Чанк выбран не подземный, тест бессмыслен.");
            Assert.That(_policy.TryGet(far, out ChunkRequest request), Is.True);
            Assert.That(request.NeedsMesh, Is.False);
        }

        [Test]
        public void ChunkHoldingSurface_IsNeverCalledUnderground()
        {
            const int columnsAcross = 12;

            int undergroundFound = 0;

            for (int chunkX = 0; chunkX < columnsAcross; chunkX++)
            {
                for (int chunkZ = 0; chunkZ < columnsAcross; chunkZ++)
                {
                    int lowestSurface = ExactMinimumSurfaceOf(chunkX, chunkZ);
                    int layerHoldingSurface = lowestSurface / WorldConstants.CHUNK_SIZE;
                    int3 coordinate = new int3(chunkX, layerHoldingSurface, chunkZ);

                    Assert.That(
                        ChunkResidencyPolicy.IsUnderground(coordinate, SEED, Terrain),
                        Is.False,
                        $"Чанк {coordinate} объявлен подземным, хотя в нём есть поверхность на высоте {lowestSurface}."
                    );

                    if (ChunkResidencyPolicy.IsUnderground(new int3(chunkX, 0, chunkZ), SEED, Terrain))
                        undergroundFound++;
                }
            }

            // Если запас разросся настолько, что подземных чанков не осталось вовсе,
            // проверка выше проходит сама собой, а экономия на мешировании потеряна.
            Assert.That(undergroundFound, Is.GreaterThan(0), "Ни один чанк не признан подземным — оптимизация выключилась.");
        }

        /// <summary>
        /// Точная наименьшая высота поверхности по всем колоннам проекции чанка.
        /// </summary>
        /// <remarks>
        /// Тест сознательно считает то, что рабочий код считать не может: полный перебор
        /// тысячи колонн стоит миллисекунду на чанк и в кадровый проход не помещается.
        /// Смысл проверки в том, чтобы дешёвая сетка вместе с запасом никогда не соврала
        /// в опасную сторону.
        /// </remarks>
        private static int ExactMinimumSurfaceOf(int chunkX, int chunkZ)
        {
            int originX = chunkX * WorldConstants.CHUNK_SIZE;
            int originZ = chunkZ * WorldConstants.CHUNK_SIZE;
            int minimum = int.MaxValue;

            for (int x = 0; x < WorldConstants.CHUNK_SIZE; x++)
            {
                for (int z = 0; z < WorldConstants.CHUNK_SIZE; z++)
                {
                    float2 column = new float2(originX + x, originZ + z);
                    int height = TerrainShape.SurfaceHeight(column, SEED, Terrain);

                    if (height < minimum)
                        minimum = height;
                }
            }

            return minimum;
        }

        /// <summary>
        /// Колонна чанков, у которой поверхность заведомо выше уровня моря во всех точках,
        /// по которым политика берёт минимум.
        /// </summary>
        /// <remarks>
        /// Конкретную колонну прописать нельзя: рельеф зависит от сида, и тест, привязанный
        /// к одной точке, сломается при первой же правке генератора по причине, к нему
        /// не относящейся.
        /// </remarks>
        private static int2 ColumnWithSurfaceAboveSeaLevel()
        {
            for (int chunkX = 0; chunkX < COLUMN_SEARCH_RANGE; chunkX++)
            {
                if (IsColumnAboveSeaLevel(chunkX, 0))
                    return new int2(chunkX, 0);
            }

            Assert.Fail("В диапазоне поиска не нашлось колонны с поверхностью выше уровня моря.");

            return int2.zero;
        }

        private static bool IsColumnAboveSeaLevel(int chunkX, int chunkZ)
        {
            int last = WorldConstants.CHUNK_SIZE - 1;
            int originX = chunkX * WorldConstants.CHUNK_SIZE;
            int originZ = chunkZ * WorldConstants.CHUNK_SIZE;

            for (int cornerX = 0; cornerX <= last; cornerX += last)
            {
                for (int cornerZ = 0; cornerZ <= last; cornerZ += last)
                {
                    float2 sample = new float2(originX + cornerX, originZ + cornerZ);

                    if (TerrainShape.SurfaceHeight(sample, SEED, Terrain) <= Terrain.SeaLevel)
                        return false;
                }
            }

            float2 middle = new float2(originX + last / 2, originZ + last / 2);

            return TerrainShape.SurfaceHeight(middle, SEED, Terrain) > Terrain.SeaLevel;
        }

        private void Rebuild(params ResidencyCenter[] centers)
        {
            _policy.Rebuild(new List<ResidencyCenter>(centers), UNDERGROUND_MESH_RADIUS, SEED, Terrain);
        }
    }
}
