using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems
{
    /// <summary>
    /// Двигает ось времени симуляции на один тик вперёд. Выполняется первой во всём проекте:
    /// всё, что происходит дальше, происходит «в тике N».
    /// </summary>
    public sealed class AdvanceSimulationTickSystem : IInitializeSystem, IExecuteSystem
    {
        private const int FIRST_TICK = 1;

        private readonly GameContext _game;

        public AdvanceSimulationTickSystem(Contexts contexts)
        {
            _game = contexts.game;
        }

        public void Initialize()
        {
            _game.ReplaceSimulationTick(FIRST_TICK - 1);
        }

        public void Execute()
        {
            _game.ReplaceSimulationTick(_game.simulationTick.Value + 1);
        }
    }
}
