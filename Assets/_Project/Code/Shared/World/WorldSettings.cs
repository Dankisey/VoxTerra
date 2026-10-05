using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Настройки воксельного мира, которые крутят руками: сид, радиусы стриминга,
    /// бюджеты конвейера на кадр и материалы чанков.
    /// </summary>
    /// <remarks>
    /// Радиусы и бюджеты обязаны быть настройкой, а не константой: их перебирают при
    /// профилировании стриминга, и перекомпиляция ради каждого замера съест больше
    /// времени, чем сам замер.
    ///
    /// Параметров рельефа здесь нет: они лежат в отдельном <c>TerrainSettings</c>, который
    /// читает только сервер и рассылает клиентам вместе с сидом. Разделение не косметическое:
    /// от параметров рельефа зависит результат генерации, а он обязан совпадать у сервера
    /// и клиента побитово, и настройка, которую можно поменять на одной машине и забыть
    /// на другой, для таких чисел — прямой путь к дыркам в земле.
    ///
    /// Радиуса выгрузки как отдельного числа здесь нет — есть гистерезис, который к радиусу
    /// каждого центра прибавляется. Так выгрузка правильно ведёт себя и у клиента с большим
    /// визуальным радиусом, и у выделенного сервера с маленьким симуляционным: одно общее
    /// число выгрузки заставило бы сервер держать в памяти во много раз больше чанков,
    /// чем ему нужно.
    ///
    /// Симуляционный радиус обязан быть строго меньше визуального: на этом стоит правило
    /// «нерезидентный чанк отвечает камнем» — игрок не должен добегать до невидимой стены.
    /// </remarks>
    [CreateAssetMenu(fileName = "WorldSettings", menuName = "CubePG/World Settings")]
    public sealed class WorldSettings : ScriptableObject
    {
        [Header("Generation")]
        [Tooltip("Seed of the world. The same seed must build the same world on every machine. Zero picks a random one when the server starts.")]
        [SerializeField] private int _seed = 12345;

        [Header("Radii, in chunks")]
        [Tooltip("Radius around a player the server must hold real block data for, so collisions are correct. Strictly smaller than the visual radius: the player must not be able to run past the data.")]
        [SerializeField, Min(1)] private int _simulationRadiusChunks = 2;

        [Tooltip("Radius around the camera the client builds meshes for. This is the draw distance.")]
        [SerializeField, Min(1)] private int _visualRadiusChunks = 8;

        [Tooltip("Extra radius a chunk must fall outside of before it is unloaded. Without the gap chunks load and unload every step across a border.")]
        [SerializeField, Min(1)] private int _unloadHysteresisChunks = 2;

        [Tooltip("Radius within which chunks below the surface are meshed too. Beyond it only the surface is built, because nobody can see a cave from there.")]
        [SerializeField, Min(1)] private int _undergroundMeshRadiusChunks = 3;

        [Header("Per frame pipeline budget")]
        [Tooltip("How many chunk generation jobs may be scheduled in one frame.")]
        [SerializeField, Min(1)] private int _generationJobsPerFrame = 8;

        [Tooltip("How many meshing jobs may be scheduled in one frame.")]
        [SerializeField, Min(1)] private int _meshJobsPerFrame = 4;

        [Tooltip("How many finished meshes may be uploaded to the GPU in one frame. The most expensive step of the three, so keep it lowest.")]
        [SerializeField, Min(1)] private int _meshUploadsPerFrame = 2;

        [Tooltip("How many chunks may start building the path graph in one frame. Only the server builds it, and only around players.")]
        [SerializeField, Min(1)] private int _pathGraphJobsPerFrame = 2;

        [Header("Memory")]
        [Tooltip("How many chunks the store keeps room for. Must cover the unload radius around every resident centre at once.")]
        [SerializeField, Min(1)] private int _chunkSlotCapacity = 3072;

        [Header("Rendering")]
        [Tooltip("Material for the solid part of a chunk. Reads its colour from the vertex colour.")]
        [SerializeField] private Material _chunkMaterial;

        [Tooltip("Material for the water submesh of a chunk. Transparent, and also reads the vertex colour.")]
        [SerializeField] private Material _waterMaterial;

        [Header("Updraft")]
        [Tooltip("Streaks that show where the updraft wind blows. Only the look.")]
        [SerializeField] private UpdraftVisualSettings _updraft = new UpdraftVisualSettings();

        /// <summary>
        /// Сид мира. Один и тот же сид обязан давать один и тот же мир на любой машине.
        /// Ноль означает «взять случайный при старте сервера».
        /// </summary>
        public int Seed => _seed;

        /// <summary>Радиус вокруг игрока, в котором сервер обязан иметь данные для столкновений.</summary>
        public int SimulationRadiusChunks => _simulationRadiusChunks;

        /// <summary>Радиус вокруг камеры, в котором клиент строит меши.</summary>
        public int VisualRadiusChunks => _visualRadiusChunks;

        /// <summary>
        /// Насколько дальше своего радиуса чанк остаётся резидентным, прежде чем его выгрузят.
        /// Без этого зазора чанк на границе грузился бы и выгружался на каждом шаге игрока
        /// туда-сюда.
        /// </summary>
        public int UnloadHysteresisChunks => _unloadHysteresisChunks;

        /// <summary>
        /// Радиус меширования подземных чанков. Меньше визуального: пещеру не видно снаружи,
        /// а с её появлением число неоднородных чанков растёт втрое.
        /// </summary>
        public int UndergroundMeshRadiusChunks => _undergroundMeshRadiusChunks;

        /// <summary>Сколько заданий генерации ставится за кадр.</summary>
        public int GenerationJobsPerFrame => _generationJobsPerFrame;

        /// <summary>Сколько заданий меширования ставится за кадр.</summary>
        public int MeshJobsPerFrame => _meshJobsPerFrame;

        /// <summary>
        /// Сколько готовых мешей выгружается в <c>Mesh</c> за кадр. Самое дорогое место
        /// конвейера на главном потоке — превышение бюджета видно как фризы при движении.
        /// </summary>
        public int MeshUploadsPerFrame => _meshUploadsPerFrame;

        /// <summary>Сколько построек графа связности ставится за кадр.</summary>
        public int PathGraphJobsPerFrame => _pathGraphJobsPerFrame;

        /// <summary>
        /// Сколько неоднородных чанков помещается в хранилище одновременно, по 16 КБ на слот.
        /// </summary>
        /// <remarks>
        /// Число выведено из радиуса выгрузки, а не взято с потолка: при визуальном радиусе 8
        /// и гистерезисе 2 резидентна область 21 на 21 колонну по 8 слоёв — 3528 чанков.
        /// Однородные из них слота не занимают, а с появлением пещер неоднородными становятся
        /// и подземные слои. Слотов не хватило — в консоли появится ошибка от хранилища,
        /// и это то место, где надо поднять число, а не игнорировать сообщение.
        /// </remarks>
        public int ChunkSlotCapacity => _chunkSlotCapacity;

        /// <summary>Материал непрозрачной геометрии чанков. Один на всех — иначе SRP Batcher не собирает их в пакет.</summary>
        public Material ChunkMaterial => _chunkMaterial;

        /// <summary>Материал воды: второй сабмеш чанка, прозрачная очередь рендера.</summary>
        public Material WaterMaterial => _waterMaterial;

        public UpdraftVisualSettings Updraft => _updraft;
    }
}
