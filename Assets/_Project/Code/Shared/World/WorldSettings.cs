using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Настройки воксельного мира, которые крутят руками: сид, дальность и материал чанков.
    /// </summary>
    /// <remarks>
    /// Сид и дальность обязаны быть настройкой, а не константой: их придётся перебирать при
    /// профилировании стриминга в вехе M4, а перекомпиляция ради каждого замера съест больше
    /// времени, чем сам замер.
    ///
    /// Параметров рельефа здесь нет и не будет: они лежат константами в
    /// <c>TerrainShape</c>, потому что от них зависит результат генерации, а он обязан
    /// совпадать у сервера и клиента побитово. Настройка, которую можно поменять на одной
    /// машине и забыть на другой, для таких чисел — прямой путь к дыркам в земле.
    /// </remarks>
    [CreateAssetMenu(fileName = "WorldSettings", menuName = "Jeboshim/World Settings")]
    public sealed class WorldSettings : ScriptableObject
    {
        [Header("Генерация")]
        [SerializeField] private int _seed = 12345;

        [Header("Резидентность")]
        [SerializeField] private int _gridRadiusChunks = 2;

        [Header("Отображение")]
        [SerializeField] private Material _chunkMaterial;

        /// <summary>Сид мира. Один и тот же сид обязан давать один и тот же мир на любой машине.</summary>
        public int Seed => _seed;

        /// <summary>
        /// Радиус сетки чанков вокруг начала координат, в чанках по горизонтали.
        /// В вехе M4 станет радиусом резидентности вокруг игрока.
        /// </summary>
        public int GridRadiusChunks => _gridRadiusChunks;

        /// <summary>Материал всех чанков. Один на всех — иначе SRP Batcher не собирает их в пакет.</summary>
        public Material ChunkMaterial => _chunkMaterial;
    }
}
