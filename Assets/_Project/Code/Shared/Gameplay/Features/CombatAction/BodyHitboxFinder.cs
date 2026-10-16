using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatAction
{
    public static class BodyHitboxFinder
    {
        public static BodyHitbox Of(GameEntity entity)
        {
            if (entity.hasBodyHitbox)
                return entity.bodyHitbox.Value;

            return entity.hasCapsuleShape
                ? BodyHitbox.Standing(entity.capsuleShape.Radius, entity.capsuleShape.Height)
                : default;
        }

        public static quaternion RotationOf(GameEntity entity)
        {
            return entity.hasRotation ? entity.rotation.Value : quaternion.identity;
        }
    }
}
