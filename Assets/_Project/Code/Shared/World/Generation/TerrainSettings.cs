using UnityEngine;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Ассет с параметрами рельефа. Читает его <b>только сервер</b>.
    /// </summary>
    /// <remarks>
    /// Класс лежит в <c>Shared</c>, потому что рядом с ним лежит сам генератор, но биндится
    /// он в серверную половину и клиентом не читается. Причина в инварианте 4: ландшафт
    /// по сети не едет, каждый генерирует его сам, и два ассета в двух процессах обязаны
    /// были бы совпадать бит в бит. Вместо этого сервер превращает ассет в
    /// <see cref="TerrainParams"/> и шлёт клиенту вместе с сидом.
    ///
    /// Правка чисел здесь меняет мир при следующем запуске сервера. Уже сгенерированные
    /// и сохранённые чанки от неё не защищены — сейвов пока нет, но с их появлением
    /// это станет отдельной заботой.
    /// </remarks>
    [CreateAssetMenu(fileName = "TerrainSettings", menuName = "CubePG/Terrain Settings")]
    public sealed class TerrainSettings : ScriptableObject
    {
        [Tooltip("Numbers the terrain is generated from. Only the server reads them; the client receives them over the network, because two copies would drift and tear holes in the ground.")]
        [SerializeField] private TerrainParams _terrain = TerrainParams.Default;

        /// <summary>Параметры в том виде, в котором они едут по сети и попадают в задание генерации.</summary>
        public TerrainParams Terrain => _terrain;
    }
}
