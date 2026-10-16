using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    /// <summary>Куда свободной руке лечь на рукояти и какая рука свободна.</summary>
    public readonly struct WeaponGrip
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly CreatureBone OffHandBone;

        public WeaponGrip(Vector3 position, Quaternion rotation, CreatureBone offHandBone)
        {
            Position = position;
            Rotation = rotation;
            OffHandBone = offHandBone;
        }
    }
}
