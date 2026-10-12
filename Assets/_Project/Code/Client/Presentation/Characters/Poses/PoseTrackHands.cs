using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Что держат кисти в этом кадре: по ним роли кистей дорожки становятся сторонами, а оружие — поворотом.</summary>
    /// <remarks>Знает это только оружие персонажа, поэтому кисти даёт тот, кто играет дорожку, а не сама дорожка.</remarks>
    public readonly struct PoseTrackHands
    {
        private PoseTrackHands(CreatureBone weaponHand, PoseTrackGrip grip, Quaternion weaponPlacement)
        {
            WeaponHand = weaponHand;
            Grip = grip;
            WeaponPlacement = weaponPlacement;
        }

        /// <summary>Пустые кисти: ведущая — правая, поворот кистей — от тела.</summary>
        public static PoseTrackHands Empty => new PoseTrackHands(CreatureBone.RightHand, PoseTrackGrip.EmptyHands, Quaternion.identity);

        public CreatureBone WeaponHand { get; }

        public PoseTrackGrip Grip { get; }

        /// <summary>Постоянный доворот оружия на кости: без него заданное направление оружия не получить.</summary>
        public Quaternion WeaponPlacement { get; }

        public static PoseTrackHands HoldingBlade(CreatureBone weaponHand, Quaternion weaponPlacement)
        {
            return new PoseTrackHands(weaponHand, PoseTrackGrip.Blade, weaponPlacement);
        }

        public static PoseTrackHands HoldingBow(CreatureBone bowHand, Quaternion bowPlacement)
        {
            return new PoseTrackHands(bowHand, PoseTrackGrip.Bow, bowPlacement);
        }

        /// <summary>Ведущая кисть названа, но пуста: телесное действие или оружие в ножнах.</summary>
        public static PoseTrackHands EmptyLeading(CreatureBone weaponHand)
        {
            return new PoseTrackHands(weaponHand, PoseTrackGrip.EmptyHands, Quaternion.identity);
        }

        /// <summary>Оружия, которое должны держать кисти, нет: кисти дорожки остаются позам ниже.</summary>
        public static PoseTrackHands WithoutWeapon(CreatureBone weaponHand)
        {
            return new PoseTrackHands(weaponHand, PoseTrackGrip.NoHands, Quaternion.identity);
        }
    }
}
