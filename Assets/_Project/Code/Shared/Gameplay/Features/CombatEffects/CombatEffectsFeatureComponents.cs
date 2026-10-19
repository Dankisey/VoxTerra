using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <remarks>В состоянии, чтобы номер совпадал при переигрывании.</remarks>
    [Game, Unique]
    public sealed class NextEffectBatchIdComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Какую долю толчка получает тело; нет компонента — весь толчок.</summary>
    /// <remarks>Тяжёлому виду задаётся видом при появлении: пинок не отбрасывает огра, как гоблина.</remarks>
    [Game]
    public sealed class KnockbackShareComponent : IComponent
    {
        public float Value;
    }

    /// <summary>Чужое оглушение достаёт только в окне прерывания действия — и тогда держит <c>StaggerTicks</c>.</summary>
    /// <remarks>Вне окна пинок, ответ парирования и оглушающий эффект ничего не прерывают. Своё оглушение действует всегда.</remarks>
    [Game]
    public sealed class StaggeredOnlyInWindowsComponent : IComponent
    {
        public int StaggerTicks;
    }

    [Game]
    public sealed class KnockbackRequestComponent : IComponent
    {
        public uint TargetNetworkId;

        /// <summary>Кто толкает; совпадает с целью у своего толчка — прыжка действия, который доля толчка не режет.</summary>
        public uint SourceNetworkId;

        public float3 Direction;
        public float Force;
    }

    /// <summary>Сам урон действие не прерывает — только этот запрос.</summary>
    [Game]
    public sealed class StaggerRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public int DurationTicks;
    }

    [Game]
    public sealed class PendingImpulseComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class CleanseRequestComponent : IComponent
    {
        public uint TargetNetworkId;
    }

    [Game]
    public sealed class ProjectileSpawnRequestComponent : IComponent
    {
        public ushort DefinitionId;
        public uint SourceNetworkId;
        public float3 Origin;
        public float3 Direction;
        public float DamageMultiplier;
        public uint Tick;
    }
}
