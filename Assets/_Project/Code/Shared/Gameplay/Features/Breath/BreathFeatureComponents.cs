using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    /// <summary>Запас дыхания под водой и срок следующего урона от утопления. Ведёт только сервер.</summary>
    /// <remarks>Владельцу — ради пузырей в HUD; на движение дыхание не влияет, поэтому не предсказывается.</remarks>
    [Game, Replicated]
    public sealed class BreathComponent : IComponent
    {
        /// <summary>Сколько тиков ещё можно пробыть под водой.</summary>
        public int TicksLeft;

        /// <summary>Тик следующей порции урона, пока запас пуст.</summary>
        public uint NextDrowningTick;
    }
}
