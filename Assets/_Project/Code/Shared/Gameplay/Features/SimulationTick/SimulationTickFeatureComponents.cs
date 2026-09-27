using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick
{
    /// <summary>Номер текущего тика — общая ось времени проекта, синхронная с <c>TimeManager.Tick</c> FishNet.</summary>
    /// <remarks>
    /// Лежит в состоянии, а не в часах, потому что на нём стоит сама симуляция: кулдауны,
    /// окно лаг-компенсации, метка каждой команды ввода.
    /// </remarks>
    [Game, Unique]
    public sealed class SimulationTickComponent : IComponent
    {
        public int Value;
    }
}
