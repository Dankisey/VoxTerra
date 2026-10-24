using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public readonly struct PoseTrackHands
    {
        public PoseTrackHands(CreatureBone weaponHand, PoseTrackGrip grip, Quaternion weaponPlacement)
        {
            WeaponHand = weaponHand;
            Grip = grip;
            WeaponPlacement = weaponPlacement;
        }

        public CreatureBone WeaponHand { get; }

        public PoseTrackGrip Grip { get; }

        public Quaternion WeaponPlacement { get; }
    }
    }
