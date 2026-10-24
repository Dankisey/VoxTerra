using _Project.Code.Shared.World.Generation;
using UnityEngine;

namespace _Project.Code.Shared.World
{

    public sealed class WorldSeed
    {
        private int _value;
        private TerrainParams _terrain;
        private bool _isAssigned;

        public int Value => _value;

        public TerrainParams Terrain => _terrain;

        public bool IsAssigned => _isAssigned;

        public void Assign(int seed, TerrainParams terrain)
        {
            if (_isAssigned)
            {
                if (_value != seed)
                    Debug.LogError(MismatchMessage(seed));

                return;
            }

            _value = seed;
            _terrain = terrain;
            _isAssigned = true;
        }

        private string MismatchMessage(int seed)
        {
            return $"World seed was already set to {_value}, but received {seed}. Part of the world uses the old seed.";
        }
    }
}
