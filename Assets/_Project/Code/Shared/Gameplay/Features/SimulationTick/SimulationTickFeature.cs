using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.SimulationTick.Systems;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick
{
    /// <summary>
    /// Ось времени симуляции. Регистрируется в раннере первой — до ввода и до движения.
    /// </summary>
    /// <remarks>
    /// Ничего не потребляет и производит одно: номер тика, который для всех остальных фич
    /// означает «сейчас». Поэтому она и первая — фича, посчитавшая что-нибудь до неё,
    /// считала бы это по прошлому тику.
    /// </remarks>
    public sealed class SimulationTickFeature : Feature
    {
        public SimulationTickFeature(SystemsFactory systems) : base(nameof(SimulationTickFeature))
        {
            Add(systems.Get<AdvanceSimulationTickSystem>());
        }
    }
}
