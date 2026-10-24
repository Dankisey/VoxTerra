using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    public sealed class MobStrikeLeadFinder
    {
        public float3 LeadOf(GameEntity mob, MobSpeciesDefinition species, GameEntity target, uint tick)
        {
            bool isWindingUp = mob.hasCombatActionState && mob.combatActionState.Value.PhaseIndex == (byte)CombatActionPhase.Windup;
            bool canLead = isWindingUp && species != null && target != null && target.hasVelocity;

            if (canLead == false)
                return float3.zero;

            CombatActionState action = mob.combatActionState.Value;

            if (species.TryGetAttackOf(action.DefinitionId, out MobAttackOption attack) == false)
                return float3.zero;

            int ticksToStrike = action.PhaseEndsAtTick > tick ? (int)(action.PhaseEndsAtTick - tick) : 0;
            int leadTicks = math.min(ticksToStrike, attack.MaxLeadTicks);
            float leadSeconds = leadTicks * SimulationTime.TICK_DELTA * attack.LeadShare;
            float3 velocity = target.velocity.Value;
            float3 groundVelocity = new float3(velocity.x, 0f, velocity.z);

            return groundVelocity * leadSeconds;
        }
    }
}
