using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseTrackHands
    {
        private PoseTrackHands(CreatureBone weaponHand, PoseTrackGrip grip, Quaternion weaponPlacement)
        {
            WeaponHand = weaponHand;
            Grip = grip;
            WeaponPlacement = weaponPlacement;
        }

        public static PoseTrackHands Empty => new PoseTrackHands(CreatureBone.RightHand, PoseTrackGrip.EmptyHands, Quaternion.identity);

        public CreatureBone WeaponHand { get; }

        public PoseTrackGrip Grip { get; }

        public Quaternion WeaponPlacement { get; }

        public static PoseTrackHands HoldingBlade(CreatureBone weaponHand, Quaternion weaponPlacement)
        {
            return new PoseTrackHands(weaponHand, PoseTrackGrip.Blade, weaponPlacement);
        }

        public static PoseTrackHands HoldingBow(CreatureBone bowHand, Quaternion bowPlacement)
        {
            return new PoseTrackHands(bowHand, PoseTrackGrip.Bow, bowPlacement);
        }

        public static PoseTrackHands EmptyLeading(CreatureBone weaponHand)
        {
            return new PoseTrackHands(weaponHand, PoseTrackGrip.EmptyHands, Quaternion.identity);
        }

        public static PoseTrackHands WithoutHandRoleTargets(CreatureBone weaponHand)
        {
            return new PoseTrackHands(weaponHand, PoseTrackGrip.IgnoreHandRoleTargets, Quaternion.identity);
        }
    }
}
