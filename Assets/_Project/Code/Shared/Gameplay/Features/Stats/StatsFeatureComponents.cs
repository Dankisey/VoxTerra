using _Project.Code.Shared.Combat;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Stats
{
    [Game]
    public sealed class CombatStatsComponent : IComponent
    {
        public CombatStatBuffer Value;
    }

    [Game]
    public sealed class CombatStatModifiersComponent : IComponent
    {
        public CombatStatModifierBuffer Value;
    }

    [Game]
    public sealed class CombatStatsDirtyComponent : IComponent
    {
    }

    /// <summary>Пересчитанная скорость бега.</summary>
    /// <remarks>
    /// Владелец числа — статы: сюда его кладёт только резолвер, а у предсказывающего
    /// владельца — приехавший снимок. Отдельный компонент нужен потому, что движение читает
    /// скорость каждый тик, а полный набор статов у клиента не живёт: клиент систем не тикает.
    /// </remarks>
    [Game]
    public sealed class MoveSpeedComponent : IComponent
    {
        public float Value;
    }

    [Game]
    public sealed class StatModifierRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public ushort DefinitionId;
        public ushort EffectId;
        public ushort StatId;
        public float Add;
        public float Multiply;
        public int DurationTicks;
        public bool RemoveOnDeath;
        public uint OriginalTick;
    }
}
