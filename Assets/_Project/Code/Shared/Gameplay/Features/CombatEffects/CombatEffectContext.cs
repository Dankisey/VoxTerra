using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Всё, что нужно знать об одной эмиссии эффектов, кроме самих целей.</summary>
    /// <remarks>
    /// Контекст не содержит поведения и ссылок на сущности: он одинаково собирается
    /// способностью, ударом оружия, попаданием снаряда и периодическим тиком статуса.
    /// <c>DefinitionId</c> вместе с индексом эффекта даёт стабильный ключ модификатора,
    /// а <c>BatchId</c> связывает урон одной эмиссии с её же вампиризмом.
    /// </remarks>
    public readonly struct CombatEffectContext
    {
        public readonly uint SourceNetworkId;

        /// <summary>Вид источника: без него номера действий, снарядов и статусов неразличимы.</summary>
        public readonly CombatSourceKind SourceKind;

        public readonly ushort DefinitionId;
        public readonly uint BatchId;
        public readonly uint Tick;
        public readonly float Potency;
        public readonly float3 Origin;
        public readonly float3 Direction;

        /// <summary>Историческая проверка уже пройдена: урон минует фильтр неуязвимости текущего тика.</summary>
        public readonly bool IsHistoricallyValidated;

        public CombatEffectContext(
            uint sourceNetworkId,
            CombatSourceKind sourceKind,
            ushort definitionId,
            uint batchId,
            uint tick,
            float potency,
            float3 origin,
            float3 direction,
            bool isHistoricallyValidated = false)
        {
            SourceNetworkId = sourceNetworkId;
            SourceKind = sourceKind;
            DefinitionId = definitionId;
            BatchId = batchId;
            Tick = tick;
            Potency = potency;
            Origin = origin;
            Direction = direction;
            IsHistoricallyValidated = isHistoricallyValidated;
        }
    }
}
