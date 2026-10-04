using System;
using System.Collections.Generic;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>
    /// Считает, какие чанки обязаны быть прогружены вокруг заданных центров и какие
    /// из них нуждаются в меше.
    /// </summary>
    /// <remarks>
    /// Класс чистый: ни заданий, ни нативной памяти, ни Unity — только арифметика над
    /// координатами. Это сделано ради тестов: правила резидентности глазами не проверяются,
    /// а ошибка в них выглядит как «мир иногда не догружается», и ищут её долго.
    ///
    /// <b>Вертикаль берётся целиком.</b> Для каждой колонны в радиусе нужны все слои мира.
    /// Выглядит расточительно, но большинство из них однородны и слота не занимают,
    /// а исключение вертикали из радиуса — отдельное правило, которое пришлось бы
    /// согласовывать и с коллизиями, и с мешированием.
    ///
    /// Радиус квадратный, а не круглый: круг экономит около четверти чанков, но даёт
    /// рваную границу прогрузки, которую видно на повороте камеры.
    /// </remarks>
    public sealed class ChunkResidencyPolicy
    {
        /// <summary>
        /// Запас под минимальной высотой поверхности, ниже которого чанк считается подземным.
        /// </summary>
        /// <remarks>
        /// Это <b>не косметика, а страховка</b>. Минимум высоты берётся по сетке точек, а не
        /// по всем 1024 колоннам чанка, и между точками рельеф может провалиться ниже любой
        /// из них. Ошибиться в одну сторону безобидно: лишний чанк получит меш, которого мог
        /// бы не получать. Ошибка в другую сторону — видимый баг: чанк, в котором на самом
        /// деле есть поверхность, объявляется невидимым снаружи, его меш прячется вдали
        /// и возвращается при подходе. Поэтому запас взят с большим перебором над реальным
        /// промахом сетки, а размер промаха закреплён тестом.
        /// </remarks>
        private const int UNDERGROUND_MARGIN = 16;

        /// <summary>
        /// Сколько колонн держится в кэше минимальных высот, прежде чем он сбрасывается целиком.
        /// </summary>
        /// <remarks>
        /// Кэш нужен потому, что минимум по колонне считается сотнями вызовов шума, а колонна
        /// одна и та же для всех восьми слоёв чанков и для всех пересчётов, пока игрок ходит
        /// поблизости. Сброс целиком, а не вытеснение по одной записи: путешествие через
        /// полмира — редкое событие, а очередь давности стоила бы памяти на каждом обращении.
        /// </remarks>
        private const int SURFACE_CACHE_CAPACITY = 8192;

        /// <summary>
        /// Узлы сетки, по которой берётся минимум высоты в проекции чанка: шаг восемь блоков
        /// плюс дальний край, чтобы угол чанка не остался неопрошенным.
        /// </summary>
        private static readonly int[] SamplePositions = { 0, 8, 16, 24, WorldConstants.CHUNK_SIZE - 1 };

        private static readonly Comparison<ChunkRequest> ByPriority =
            (first, second) => first.Priority.CompareTo(second.Priority);

        private readonly Dictionary<int3, ChunkRequest> _requestByChunk = new Dictionary<int3, ChunkRequest>();
        private readonly List<ChunkRequest> _requests = new List<ChunkRequest>();
        private readonly Dictionary<int2, int> _minimumSurfaceByColumn = new Dictionary<int2, int>();

        private int _cachedSeed;
        private bool _hasCachedSeed;

        /// <summary>Требования, отсортированные от ближайшего чанка к дальнему.</summary>
        public IReadOnlyList<ChunkRequest> Requests => _requests;

        /// <summary>
        /// Подземный ли чанк: его верхняя грань лежит ниже минимальной высоты поверхности
        /// в его горизонтальной проекции, с запасом.
        /// </summary>
        /// <remarks>
        /// Подземному чанку меш нужен только вблизи: снаружи его не видно, а с появлением
        /// пещер такие чанки перестали быть однородными и стали самой дорогой частью бюджета.
        /// Цена ошибки несимметрична — см. <see cref="UNDERGROUND_MARGIN"/>.
        ///
        /// Версия без кэша: ей пользуются тесты и всё, что зовёт предикат разово. Конвейер
        /// ходит через кэшированный путь, потому что зовёт его на каждую колонну радиуса
        /// при каждом пересчёте.
        /// </remarks>
        public static bool IsUnderground(int3 chunkCoordinate, int seed, TerrainParams terrain)
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(chunkCoordinate);

            return IsBelowSurface(origin.y, MinimumSurfaceHeightOf(origin.xz, seed, terrain));
        }

        public bool Contains(int3 chunkCoordinate)
        {
            return _requestByChunk.ContainsKey(chunkCoordinate);
        }

        public bool TryGet(int3 chunkCoordinate, out ChunkRequest request)
        {
            return _requestByChunk.TryGetValue(chunkCoordinate, out request);
        }

        /// <summary>
        /// Пересчитывает множество нужных чанков. Зовётся не каждый кадр, а только когда
        /// хоть один центр сменил чанк, в котором находится.
        /// </summary>
        public void Rebuild(IReadOnlyList<ResidencyCenter> centers, int undergroundMeshRadiusChunks, int seed, TerrainParams terrain)
        {
            _requestByChunk.Clear();
            _requests.Clear();

            for (int i = 0; i < centers.Count; i++)
                AddAround(centers[i], undergroundMeshRadiusChunks, seed, terrain);

            _requests.AddRange(_requestByChunk.Values);
            _requests.Sort(ByPriority);
        }

        private static bool IsBelowSurface(int chunkOriginY, int minimumSurfaceHeight)
        {
            int top = chunkOriginY + WorldConstants.CHUNK_SIZE;

            return top < minimumSurfaceHeight - UNDERGROUND_MARGIN;
        }

        /// <summary>
        /// Наименьшая высота поверхности в горизонтальной проекции чанка, взятая по сетке.
        /// </summary>
        /// <remarks>
        /// Сетка покрывает всю проекцию, включая дальний край: без него угол чанка остаётся
        /// неопрошенным, а именно там рельеф чаще всего и проваливается ниже остальных точек.
        /// Между узлами сетки минимум всё равно можно промахнуть, и на это рассчитан
        /// <see cref="UNDERGROUND_MARGIN"/>.
        /// </remarks>
        private static int MinimumSurfaceHeightOf(int2 chunkOriginXZ, int seed, TerrainParams terrain)
        {
            int minimum = int.MaxValue;

            for (int sampleX = 0; sampleX < SamplePositions.Length; sampleX++)
            {
                for (int sampleZ = 0; sampleZ < SamplePositions.Length; sampleZ++)
                {
                    float2 column = new float2(
                        chunkOriginXZ.x + SamplePositions[sampleX],
                        chunkOriginXZ.y + SamplePositions[sampleZ]
                    );

                    minimum = math.min(minimum, TerrainShape.SurfaceHeight(column, seed, terrain));
                }
            }

            return minimum;
        }

        private void AddAround(ResidencyCenter center, int undergroundMeshRadiusChunks, int seed, TerrainParams terrain)
        {
            int radius = center.RadiusChunks;

            for (int offsetX = -radius; offsetX <= radius; offsetX++)
            {
                for (int offsetZ = -radius; offsetZ <= radius; offsetZ++)
                {
                    int2 column = center.ChunkCoordinate.xz + new int2(offsetX, offsetZ);
                    int horizontalDistance = offsetX * offsetX + offsetZ * offsetZ;
                    bool isInsideUndergroundMeshRadius = center.RequiresMesh
                        && horizontalDistance <= undergroundMeshRadiusChunks * undergroundMeshRadiusChunks;

                    AddColumn(center, column, horizontalDistance, isInsideUndergroundMeshRadius, seed, terrain);
                }
            }
        }

        private void AddColumn(
            ResidencyCenter center,
            int2 column,
            int horizontalDistance,
            bool isInsideUndergroundMeshRadius,
            int seed,
            TerrainParams terrain
        )
        {
            for (int y = 0; y < WorldConstants.WORLD_HEIGHT_CHUNKS; y++)
            {
                int3 coordinate = new int3(column.x, y, column.y);
                int verticalDistance = y - center.ChunkCoordinate.y;
                int priority = horizontalDistance + verticalDistance * verticalDistance;
                bool needsMesh = center.RequiresMesh
                    && (isInsideUndergroundMeshRadius || IsUndergroundCached(coordinate, seed, terrain) == false);

                Merge(new ChunkRequest(coordinate, priority, needsMesh, center.RequiresPathGraph));
            }
        }

        private bool IsUndergroundCached(int3 chunkCoordinate, int seed, TerrainParams terrain)
        {
            int3 origin = ChunkCoordinates.ToWorldOrigin(chunkCoordinate);

            return IsBelowSurface(origin.y, CachedMinimumSurfaceOf(origin.xz, seed, terrain));
        }

        private int CachedMinimumSurfaceOf(int2 chunkOriginXZ, int seed, TerrainParams terrain)
        {
            bool isCacheStale = _hasCachedSeed == false
                || _cachedSeed != seed
                || _minimumSurfaceByColumn.Count >= SURFACE_CACHE_CAPACITY;

            if (isCacheStale)
            {
                _minimumSurfaceByColumn.Clear();
                _cachedSeed = seed;
                _hasCachedSeed = true;
            }

            if (_minimumSurfaceByColumn.TryGetValue(chunkOriginXZ, out int minimum))
                return minimum;

            minimum = MinimumSurfaceHeightOf(chunkOriginXZ, seed, terrain);
            _minimumSurfaceByColumn.Add(chunkOriginXZ, minimum);

            return minimum;
        }

        private void Merge(ChunkRequest request)
        {
            if (_requestByChunk.TryGetValue(request.Coordinate, out ChunkRequest existing) == false)
            {
                _requestByChunk.Add(request.Coordinate, request);

                return;
            }

            _requestByChunk[request.Coordinate] = new ChunkRequest(
                request.Coordinate,
                math.min(existing.Priority, request.Priority),
                existing.NeedsMesh || request.NeedsMesh,
                existing.NeedsPathGraph || request.NeedsPathGraph
            );
        }
    }
}
