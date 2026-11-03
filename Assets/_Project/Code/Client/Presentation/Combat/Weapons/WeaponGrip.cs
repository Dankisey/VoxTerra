using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    public readonly struct WeaponGrip
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly WeaponHold OffHandHold;

        public WeaponGrip(Vector3 position, Quaternion rotation, WeaponHold offHandHold)
        {
            Position = position;
            Rotation = rotation;
            OffHandHold = offHandHold;
        }

        public CreatureBone OffHandBone => OffHandHold.Bone;
    }
}
