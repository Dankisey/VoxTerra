using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    /// <remarks>Владельцу — ради пузырей в HUD; на движение дыхание не влияет, поэтому не предсказывается.</remarks>
    [Game, Replicated]
    public sealed class BreathComponent : IComponent
    {
        public int TicksLeft;

        public uint NextDrowningTick;
    }
}
