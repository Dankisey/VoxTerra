using Entitas;
using Entitas.CodeGeneration.Attributes;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatMode
{
    [Game, Replicated]
    public sealed class CombatModeUntilTickComponent : IComponent
    {
        public uint Value;
    }
}
