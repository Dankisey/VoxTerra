using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick
{
    /// <summary>
    /// Ось времени симуляции. Регистрируется в раннере первой — до ввода и до движения.
    /// </summary>
    public sealed class SimulationTickFeature : Feature
    {
        public SimulationTickFeature(SystemsFactory systems) : base(nameof(SimulationTickFeature))
        {
            Add(systems.Get<AdvanceSimulationTickSystem>());
        }
    }
}
