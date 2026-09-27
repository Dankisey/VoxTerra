using _Project.Code.Shared.Combat;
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

    [Game]
    public sealed class AbilityUsageRequestComponent : IComponent
    {
        public uint SourceNetworkId;
        public ushort AbilityId;
        public ushort RequestId;
        public uint Tick;
        public float Yaw;
        public float Pitch;
        public byte CombatZoom;

        /// <summary>Камера в тик нажатия: из неё выходит луч прицела.</summary>
        public Unity.Mathematics.float3 CameraPosition;

        /// <summary>Кого исполнитель назвал целью на старте; ноль — способности цель не нужна.</summary>
        public uint TargetNetworkId;

        /// <summary>Курс взгляда в тик применения: по нему сервер проверяет точку под перекрестием.</summary>
        public float AimYaw;

        /// <summary>Точка под перекрестием из команды этого тика.</summary>
        public Unity.Mathematics.float3 AimPoint;
    }

    [Game]
    public sealed class AbilityUsageValidatedComponent : IComponent
    {
    }

    [Game]
    public sealed class AbilityTargetsComponent : IComponent
    {
        public AbilityTargetBuffer Value;
    }
}
