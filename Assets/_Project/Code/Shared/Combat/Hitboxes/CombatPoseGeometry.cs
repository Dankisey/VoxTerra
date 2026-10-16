using System.Collections.Generic;
using _Project.Code.Shared.Combat.Targeting;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Hitboxes
{
    /// <summary>Общие преобразования боевого тела для попадания и крепления снаряда.</summary>
    /// <remarks>Буфер зон принадлежит вызывающему; чистые преобразования общие для сервера и косметики владельца.</remarks>
    public static class CombatPoseGeometry
    {
        private const byte WHOLE_BODY_ZONE = 0;
        private const float FULL_DAMAGE = 1f;

        public static HitboxPose ToHitboxPose(uint networkId, in CombatHistoryPose pose, List<CombatHitShape> zones)
        {
            zones.Clear();
            pose.Hitbox.AddZonesTo(zones, pose.Position, pose.Rotation, WHOLE_BODY_ZONE, FULL_DAMAGE);

            return new HitboxPose(networkId, zones);
        }

        /// <remarks>Незаписанный поворот допустим для геометрии, но якорь стрелы требует единичного кватерниона.</remarks>
        public static RigidTransform ToRigidTransform(in CombatHistoryPose pose)
        {
            bool hasRotation = math.lengthsq(pose.Rotation.value) > 0f;
            quaternion rotation = hasRotation ? pose.Rotation : quaternion.identity;

            return new RigidTransform(rotation, pose.Position);
        }
    }
}
