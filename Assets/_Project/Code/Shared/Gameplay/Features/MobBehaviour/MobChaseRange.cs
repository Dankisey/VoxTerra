using _Project.Code.Shared.AI;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    public static class MobChaseRange
    {
        public static bool IsWithinDistance(GameEntity mob, GameEntity target, MobBehaviourDefinition behaviour)
        {
            bool hasPositions = mob != null && mob.hasPosition && target != null && target.hasPosition;

            if (hasPositions == false || behaviour == null)
                return false;

            float distanceSquared = math.distancesq(mob.position.Value.xz, target.position.Value.xz);
            float limit = behaviour.ChaseDistance;

            return distanceSquared <= limit * limit;
        }
    }
}
