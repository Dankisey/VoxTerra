using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.SimulationTick
{
    /// <summary>
    /// Номер текущего тика симуляции — общая ось времени для всего проекта.
    /// </summary>
    /// <remarks>
    /// Лежит в состоянии, а не в поле часов, потому что им пользуется симуляция:
    /// на нём строятся кулдауны (<c>ReadyAtTick</c>), окно лаг-компенсации и метка
    /// у каждой команды ввода. В вехе M2 значение начнёт приходить от TimeManager
    /// из FishNet, но читатели останутся теми же.
    /// </remarks>
    [Game, Unique]
    public sealed class SimulationTickComponent : IComponent
    {
        public int Value;
    }
}
