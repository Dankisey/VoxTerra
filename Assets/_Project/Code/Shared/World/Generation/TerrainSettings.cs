using UnityEngine;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>Читает только сервер.</summary>
    [CreateAssetMenu(fileName = "TerrainSettings", menuName = "CubePG/Terrain Settings")]
    public sealed class TerrainSettings : ScriptableObject
    {
        [Tooltip("Numbers the terrain is generated from. Only the server reads them; the client receives them over the network, because two copies would drift and tear holes in the ground.")]
        [SerializeField] private TerrainParams _terrain = TerrainParams.Default;

        public TerrainParams Terrain => _terrain;
    }
}
