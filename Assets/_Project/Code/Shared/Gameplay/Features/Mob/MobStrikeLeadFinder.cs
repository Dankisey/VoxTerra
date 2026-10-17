using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    /// <summary>Упреждение замаха: на сколько сдвинуть взгляд от врага туда, где он будет к удару.</summary>
    /// <remarks>
    /// Нынешняя скорость врага по земле × время до удара × доля строки атаки, не дальше её предела тиков.
    /// По высоте не упреждает: удару важен только курс, а прыжок врага увёл бы взгляд вверх.
    /// </remarks>
    public sealed class MobStrikeLeadFinder
    {
        /// <param name="target">Живой враг; без него скорости не узнать, и упреждения нет.</param>
        public float3 LeadOf(GameEntity mob, MobSpeciesDefinition species, GameEntity target, uint tick)
        {
            bool isWindingUp = mob.hasCombatActionState && mob.combatActionState.Value.PhaseIndex == (byte)CombatActionPhase.Windup;
            bool canLead = isWindingUp && species != null && target != null && target.hasVelocity;

            if (canLead == false)
                return float3.zero;

            CombatActionState action = mob.combatActionState.Value;

            if (species.TryGetAttackOf(action.DefinitionId, out MobAttackOption attack) == false)
                return float3.zero;

            // Замах кончается началом активной фазы: в тот тик удар и бьёт.
            int ticksToStrike = action.PhaseEndsAtTick > tick ? (int)(action.PhaseEndsAtTick - tick) : 0;
            int leadTicks = math.min(ticksToStrike, attack.MaxLeadTicks);
            float leadSeconds = leadTicks * SimulationTime.TICK_DELTA * attack.LeadShare;
            float3 velocity = target.velocity.Value;
            float3 groundVelocity = new float3(velocity.x, 0f, velocity.z);

            return groundVelocity * leadSeconds;
        }
    }
}
