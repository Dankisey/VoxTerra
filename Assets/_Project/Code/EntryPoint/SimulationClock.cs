using _Project.Code.Shared.EntitasCore;
using UnityEngine;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>
    /// Превращает время кадров в фиксированный тик симуляции 30 Гц.
    /// </summary>
    /// <remarks>
    /// Единственное место в проекте, где вообще читается Time.deltaTime применительно
    /// к симуляции. Системы получают шаг времени константой и о кадрах не знают: иначе
    /// игрок с 30 кадрами и игрок с 240 живут в разной физике, а сетевая репликация
    /// перестаёт быть воспроизводимой.
    ///
    /// В вехе M2 этот класс заменит обёртка над TimeManager из FishNet, чтобы клиент
    /// и сервер тикали по одной оси времени. Поэтому логика тика намеренно не размазана
    /// по проекту, а собрана здесь: подменить придётся ровно один класс.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class SimulationClock : MonoBehaviour, ISimulationClock
    {
        /// <summary>
        /// Предел догоняющих тиков за кадр. Без него после паузы в редакторе или фриза
        /// аккумулятор попытается отработать все пропущенные тики разом и повесит игру.
        /// </summary>
        private const int MAX_CATCHUP_TICKS = 5;

        private ECSRunner _runner;
        private float _accumulator;

        public float Alpha => _accumulator / SimulationTime.TICK_DELTA;

        [Inject]
        public void Construct(ECSRunner runner)
        {
            _runner = runner;
        }

        private void Update()
        {
            _accumulator += Time.deltaTime;
            int ticks = 0;

            while (_accumulator >= SimulationTime.TICK_DELTA)
            {
                if (ticks == MAX_CATCHUP_TICKS)
                {
                    // Догнать не успеваем — отставание списывается, а не копится дальше.
                    _accumulator = 0f;

                    return;
                }

                _accumulator -= SimulationTime.TICK_DELTA;
                _runner.Tick();
                ticks++;
            }
        }
    }
}
