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
        [Header("Генерация")]
        [SerializeField] private int _seed = 12345;

        [Header("Радиусы, в чанках")]
        [SerializeField, Min(1)] private int _simulationRadiusChunks = 2;
        [SerializeField, Min(1)] private int _visualRadiusChunks = 8;
        [SerializeField, Min(1)] private int _unloadHysteresisChunks = 2;
        [SerializeField, Min(1)] private int _undergroundMeshRadiusChunks = 3;

        [Header("Бюджет конвейера на кадр")]
        [SerializeField, Min(1)] private int _generationJobsPerFrame = 8;
        [SerializeField, Min(1)] private int _meshJobsPerFrame = 4;
        [SerializeField, Min(1)] private int _meshUploadsPerFrame = 2;

        [Header("Память")]
        [SerializeField, Min(1)] private int _chunkSlotCapacity = 3072;

        [Header("Отображение")]
        [SerializeField] private Material _chunkMaterial;
        [SerializeField] private Material _waterMaterial;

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
    }
}
