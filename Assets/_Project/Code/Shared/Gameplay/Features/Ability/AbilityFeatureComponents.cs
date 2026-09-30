using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    [Game]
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

    /// <remarks>Число, а не флаг: откат возвращает по одному заряду. Ресурса у способностей нет.</remarks>
    [Game]
    public sealed class AbilityChargesComponent : IComponent
    {
        public byte AbilityOne;
        public byte AbilityTwo;
        public byte AbilityThree;
    }
}
