using _Project.Code.Shared.EntitasCore;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems
{
    /// <summary>
    /// Ставит ось времени симуляции в номер текущего сетевого тика. Выполняется первой
    /// во всём проекте: всё, что происходит дальше, происходит «в тике N».
    /// </summary>
    /// <remarks>
    /// <b>Номер берётся у часов, а не прибавляется к своему счётчику.</b> Собственный
    /// счётчик шагов раннера был третьей осью времени в проекте, и сравнения с ним
    /// молча указывали не на тот момент: заявленный клиентом тик приходит в синхронной
    /// оси сети, а история поз писалась в оси раннера. Снаружи это выглядело как «удары
    /// клиента по хосту не проходят» и «выстрел клиента не виден никому». Разбор и решение
    /// — в <c>.claude/decisions.md</c>.
    ///
    /// Часы отдают синхронизированный тик, поэтому пропуск или сдвиг шага раннера
    /// подтягивается сам собой: система не накапливает своё состояние вовсе.
    ///
    /// Часы необязательны ради edit-mode тестов: сети там нет, а прибавление единицы даёт
    /// ту же непрерывную ось. Пропускать зависимость в рантайме нельзя — контейнер
    /// подставит её сам.
    /// </remarks>
    public sealed class AdvanceSimulationTickSystem : IInitializeSystem, IExecuteSystem
    {
        private const int FIRST_TICK = 1;

        private readonly GameContext _game;
        private readonly ISimulationClock _clock;

        public AdvanceSimulationTickSystem(Contexts contexts, ISimulationClock clock = null)
        {
            _game = contexts.game;
            _clock = clock;
        }

        public void Initialize()
        {
            _game.ReplaceSimulationTick(FIRST_TICK - 1);
        }

        public void Execute()
        {
            _game.ReplaceSimulationTick(_clock == null
                ? _game.simulationTick.Value + 1
                : (int)_clock.Tick);
        }
    }
}
