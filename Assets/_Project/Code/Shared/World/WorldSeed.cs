using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Сид мира, действующий в этой сессии. Один на процесс.
    /// </summary>
    /// <remarks>
    /// Сид вынесен из настроек в отдельный сервис, потому что источник у него теперь
    /// сетевой: сервер берёт его из <see cref="WorldSettings"/> и рассылает клиентам,
    /// а клиент до получения сообщения не имеет права сгенерировать ни одного чанка —
    /// иначе он построит мир от чужого числа и разойдётся с сервером (инвариант 3).
    ///
    /// Присвоение идемпотентно: на хосте сообщение приходит самому себе, и второй вызов
    /// с тем же числом обязан быть безобидным. Присвоение <b>другого</b> сида — это ошибка,
    /// которую нельзя проглатывать: она означает, что часть мира уже посчитана не от того
    /// числа, и выглядеть это будет как баг физики, а не как рассинхрон.
    /// </remarks>
    public sealed class WorldSeed
    {
        private int _value;
        private bool _isAssigned;

        /// <summary>Сид. До присвоения читать его бессмысленно — смотри <see cref="IsAssigned"/>.</summary>
        public int Value => _value;

        /// <summary>Приехал ли сид. Пока нет — конвейер чанков не ставит ни одного задания.</summary>
        public bool IsAssigned => _isAssigned;

        public void Assign(int seed)
        {
            if (_isAssigned)
            {
                if (_value != seed)
                    Debug.LogError(MismatchMessage(seed));

                return;
            }

            _value = seed;
            _isAssigned = true;
        }

        private string MismatchMessage(int seed)
        {
            return $"Сид мира уже был назначен как {_value}, а пришёл {seed}. Часть мира посчитана от прежнего сида.";
        }
    }
}
