using _Project.Code.Shared.World.Generation;
using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>Сид мира и параметры рельефа, действующие в этом мире. Один на мир: на хосте его делят обе половины.</summary>
    /// <remarks>
    /// Присвоение идемпотентно: на хосте сообщение приходит самому себе. Другой сид — ошибка, которую нельзя
    /// проглатывать: часть мира уже посчитана от прежнего числа.
    /// </remarks>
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
            return $"Сид мира уже был назначен как {_value}, а пришёл {seed}. Часть мира посчитана от прежнего сида.";
        }
    }
}
