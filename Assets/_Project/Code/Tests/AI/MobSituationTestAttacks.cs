using _Project.Code.Shared.AI;
using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Tests.AI
{
    internal sealed class MobSituationTestAttacks
    {
        public MobSituation WithReadyAttack(MobSituation situation, float reach)
        {
            situation.Attacks = new[] {
                new MobAttackOption(null, reach) };
            situation.ReadyAttacks = 1u;
            situation.AttackReach = reach;

            return situation;
        }
    }
}
