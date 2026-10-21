using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Breath
{
    [Game, Replicated]
    public sealed class BreathComponent : IComponent
    {
        public int TicksLeft;

        public uint NextDrowningTick;
    }
}
