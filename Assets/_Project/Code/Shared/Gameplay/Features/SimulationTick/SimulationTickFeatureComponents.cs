using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick
{
    [Game, Unique]
    public sealed class SimulationTickComponent : IComponent
    {
        public int Value;
    }
}
