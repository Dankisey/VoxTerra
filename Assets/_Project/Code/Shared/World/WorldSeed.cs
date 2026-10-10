using _Project.Code.Shared.World.Generation;
using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Сид мира и параметры рельефа, действующие в этом мире. Один на мир: на хосте его делят
    /// серверная и клиентская половины.
    /// </summary>
    /// <remarks>
    /// И то и другое вынесено из настроек в отдельный сервис, потому что источник у них
    /// сетевой: сервер берёт сид из <see cref="WorldSettings"/>, параметры — из
    /// <see cref="TerrainSettings"/>, и рассылает клиентам. Клиент до получения сообщения
    /// не имеет права сгенерировать ни одного чанка — иначе он построит мир от чужих чисел
    /// и разойдётся с сервером (инвариант 3), а починить это будет нечем: ландшафт
    /// по сети не едет.
    ///
    /// Параметры лежат здесь же, а не в своём сервисе, ровно потому, что приезжают тем же
    /// сообщением и бессмысленны по отдельности: мир задают они вместе.
    ///
    /// Присвоение идемпотентно: на хосте сообщение приходит самому себе, и второй вызов
    /// с тем же числом обязан быть безобидным. Присвоение <b>другого</b> сида — это ошибка,
    /// которую нельзя проглатывать: она означает, что часть мира уже посчитана не от того
    /// числа, и выглядеть это будет как баг физики, а не как рассинхрон.
    /// </remarks>
    public sealed class WorldSeed
    {
        private int _value;
        private TerrainParams _terrain;
        private bool _isAssigned;

        /// <summary>Сид. До присвоения читать его бессмысленно — смотри <see cref="IsAssigned"/>.</summary>
        public int Value => _value;

        /// <summary>Параметры рельефа этой сессии. Приезжают вместе с сидом.</summary>
        public TerrainParams Terrain => _terrain;

        /// <summary>Приехал ли сид. Пока нет — конвейер чанков не ставит ни одного задания.</summary>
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
