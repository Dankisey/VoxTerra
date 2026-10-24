using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Stats.Systems
{
    public sealed class ResolveCombatStatsSystem : IteratingSystem
    {
        public ResolveCombatStatsSystem(Contexts contexts)
            : base(
                contexts.game,
                GameMatcher.AllOf(
                    GameMatcher.CombatStats,
                    GameMatcher.CombatStatModifiers,
                    GameMatcher.CombatStatsDirty
                )
            )
        {
        }

        protected override void Execute(GameEntity entity)
        {
            CombatStatBuffer stats = entity.combatStats.Value;
            stats.Resolve(entity.combatStatModifiers.Value);
            float moveSpeed = stats.ValueOf(CombatStatKind.MoveSpeed);
            float swimSpeedShare = stats.MultiplierOf(CombatStatKind.SwimSpeedShare);

            entity.ReplaceCombatStats(stats);
            entity.ReplaceMoveSpeed(moveSpeed);
            entity.ReplaceSwimSpeedShare(swimSpeedShare);
            entity.isCombatStatsDirty = false;
        }
    }
}
