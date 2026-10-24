using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public sealed class BodyHitboxFinder
    {
        public BodyHitbox Of(GameEntity entity)
        {
            if (entity.hasBodyHitbox)
                return entity.bodyHitbox.Value;

            return entity.hasCapsuleShape
                ? new BodyHitbox(entity.capsuleShape.Radius, entity.capsuleShape.Height)
                : default;
        }

        public quaternion RotationOf(GameEntity entity)
        {
            return entity.hasRotation ? entity.rotation.Value : quaternion.identity;
        }
    }
}
