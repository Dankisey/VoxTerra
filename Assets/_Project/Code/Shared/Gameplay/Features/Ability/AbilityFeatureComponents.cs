using Entitas;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    [Game, Replicated]
    public sealed class AbilityLoadoutComponent : IComponent
    {
        public ushort AbilityOneId;
        public ushort AbilityTwoId;
        public ushort AbilityThreeId;
    }

    [Game]
    public sealed class AbilityCooldownsComponent : IComponent
    {
        public uint AbilityOneReadyAtTick;
        public uint AbilityTwoReadyAtTick;
        public uint AbilityThreeReadyAtTick;
    }

    [Game]
    public sealed class AbilityChargesComponent : IComponent
    {
        public byte AbilityOne;
        public byte AbilityTwo;
        public byte AbilityThree;
    }
}
