using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Pack
{
    /// <summary>Серверная сущность стаи; номер берётся из общего серверного счётчика.</summary>
    [Game]
    public sealed class PackIdComponent : IComponent
    {
        [PrimaryEntityIndex] public uint Value;
    }

    /// <summary>Группа лагеря: состав задаёт спавн, соседи по месту её не меняют.</summary>
    /// <remarks><c>AttackBudget</c> — сколько мест очереди группа делит между участниками по их цене.</remarks>
    [Game]
    public sealed class FixedPackComponent : IComponent
    {
        public int AttackBudget;
    }

    /// <summary>Вожак группы: берёт место в очереди раньше остальных и забирает ещё не начатые.</summary>
    [Game]
    public sealed class PackLeaderComponent : IComponent
    {
    }

    /// <summary>Последнее настоящее наблюдение врага участником стаи.</summary>
    /// <remarks><c>IsProvoked</c> — враг не по фракции: он ударил участника, и стая мстит ему вся.</remarks>
    [Game]
    public sealed class PackTargetComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
        public uint SeenAtTick;
        public bool IsProvoked;
    }

    /// <summary>Исходная стая моба при изменении состава этого тика; её память ещё доступна до Cleanup.</summary>
    /// <remarks>Value — прежний PackId.</remarks>
    [Game]
    public sealed class MobPackChangedEventComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Общая очередь стаи; следующий круг начинается после Value, последнего NetworkId.</summary>
    [Game]
    public sealed class PackAttackCursorComponent : IComponent
    {
        public uint Value;
        public uint PackId;
    }

    /// <summary>Место моба в очереди: подход и всё действие удерживают одно разрешение.</summary>
    [Game]
    public sealed class PackAttackPermissionComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint GrantedAtTick;
        public bool HasStarted;
    }
}
