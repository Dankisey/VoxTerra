using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    /// <summary>Пересчитывает статы только у тех, чей набор модификаторов изменился.</summary>
    /// <remarks>
    /// Формула одна на весь проект: <c>(Base + сумма Add) * произведение Multiply</c>. Порядок
    /// слагаемых не влияет на сумму, но на произведение float влияет, поэтому модификаторы
    /// перебираются в стабильном порядке ключа — иначе повторный расчёт дал бы другое число.
    /// </remarks>
    public sealed class ResolveCombatStatsSystem : IteratingSystem
    {
        public ResolveCombatStatsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(
                GameMatcher.CombatStats,
                GameMatcher.CombatStatModifiers,
                GameMatcher.CombatStatsDirty))
        {
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatBuffer stats = entity.combatStats.Value;
            stats.Resolve(entity.combatStatModifiers.Value);

            entity.ReplaceCombatStats(stats);
            entity.ReplaceMoveSpeed(stats.ValueOf(CombatStatKind.MoveSpeed));
            entity.isCombatStatsDirty = false;
        }
    }
}
