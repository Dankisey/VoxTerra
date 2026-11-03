using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseTrackHands
    {
        public PoseTrackHands(PoseTrackGrip grip, WeaponHold weaponHold)
        {
            Grip = grip;
            WeaponHold = weaponHold;
        }

        public PoseTrackGrip Grip { get; }

        public WeaponHold WeaponHold { get; }

        public CreatureBone WeaponHand => WeaponHold.Bone;
    }
}
