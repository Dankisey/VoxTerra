using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    // Rotation and grip point are in the rest axes of the holding hand, so the weapon origin sits at the grip point.
    public readonly struct WeaponHold
    {
        public readonly CreatureBone Bone;
        public readonly Quaternion Rotation;
        public readonly Vector3 GripPoint;

        public WeaponHold(CreatureBone bone)
        {
            Bone = bone;
            Rotation = Quaternion.identity;
            GripPoint = Vector3.zero;
        }

        public WeaponHold(CreatureBone bone, Quaternion rotation, Vector3 gripPoint)
        {
            Bone = bone;
            Rotation = rotation;
            GripPoint = gripPoint;
        }

        public WeaponHold MirroredTo(CreatureBone otherHand)
        {
            Quaternion mirroredRotation = new Quaternion(Rotation.x, -Rotation.y, -Rotation.z, Rotation.w);
            Vector3 mirroredGripPoint = new Vector3(-GripPoint.x, GripPoint.y, GripPoint.z);

            return new WeaponHold(otherHand, mirroredRotation, mirroredGripPoint);
        }

        public Quaternion HandAxesFor(Quaternion weaponRotation)
        {
            return weaponRotation * Quaternion.Inverse(Rotation);
        }

        public Vector3 WristFor(Vector3 weaponOrigin, Quaternion handAxes, float handScale)
        {
            return weaponOrigin - handAxes * (GripPoint * handScale);
        }
    }
}
