using _Project.Code.Shared.EntitasCore;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems
{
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
            int tickBeforeFirst = FIRST_TICK - 1;

            _game.ReplaceSimulationTick(tickBeforeFirst);
        }

        public void Execute()
        {
            int currentTick = _clock == null ? NextOwnTick() : (int)_clock.Tick;

            _game.ReplaceSimulationTick(currentTick);
        }

        private int NextOwnTick()
        {
            return _game.simulationTick.Value + 1;
        }
    }
}
