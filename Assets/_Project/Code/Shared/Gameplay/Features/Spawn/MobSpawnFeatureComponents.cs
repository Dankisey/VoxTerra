using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Устойчивое место моба в населении мира, отдельно от номера динамической стаи.</summary>
    [Game]
    public sealed class MobSpawnKeyComponent : IComponent
    {
        [PrimaryEntityIndex] public MobSpawnKey Value;
    }

    /// <summary>Память о выбитом месте: другой индекс позволяет трупу сохранять свой ключ.</summary>
    [Game]
    public sealed class DefeatedMobSpawnKeyComponent : IComponent
    {
        [PrimaryEntityIndex] public MobSpawnKey Value;
    }

    /// <summary>Одна память восстановления на весь лагерь; нулевой slot обозначает группу.</summary>
    [Game]
    public sealed class MobSpawnGroupKeyComponent : IComponent
    {
        [PrimaryEntityIndex] public MobSpawnKey Value;
    }

    /// <summary>Неизменная область чанков лагеря, общая для всех его мест.</summary>
    [Game]
    public sealed class MobSpawnBoundsComponent : IComponent
    {
        public MobSpawnBounds Value;
    }

    /// <summary>Общий остаток срока; рядом с игроками время приостановлено.</summary>
    [Game]
    public sealed class MobRespawnCountdownComponent : IComponent
    {
        public int RemainingTicks;
        public uint UpdatedAtTick;
        public bool IsPaused;
    }

    /// <summary>Смерть уже записана; чтение оставшегося трупа не продлевает срок и не создаёт запись заново.</summary>
    [Game]
    public sealed class MobSpawnDeathRecordedComponent : IComponent
    {
    }
}
