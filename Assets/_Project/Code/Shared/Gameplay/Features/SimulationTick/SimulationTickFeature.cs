using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick
{
    /// <summary>Ось времени симуляции; в раннере первая, до ввода и движения.</summary>
    /// <remarks>Номер тика для всех остальных означает «сейчас»: посчитанное до неё считалось бы по прошлому тику.</remarks>
    public sealed class SimulationTickFeature : Feature
    {
        public SimulationTickFeature(SystemsFactory systems) : base(nameof(SimulationTickFeature))
        {
            Add(systems.Get<AdvanceSimulationTickSystem>());
        }
    }
}
