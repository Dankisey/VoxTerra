using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Tests.AI
{
    /// <summary>Таблица атак из одной готовой строки для снимков, собранных вручную.</summary>
    internal static class MobSituationTestAttacks
    {
        public static MobSituation WithReadyAttack(this MobSituation situation, float reach)
        {
            situation.Attacks = new[] { MobAttackOption.Create(null, reach) };
            situation.ReadyAttacks = 1u;
            situation.AttackReach = reach;

            return situation;
        }
    }
}
