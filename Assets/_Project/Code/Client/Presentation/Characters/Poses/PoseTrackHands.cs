using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Что держат кисти в этом кадре: по ним роли кистей дорожки становятся сторонами, а оружие — поворотом.</summary>
    /// <remarks>Знает это только оружие персонажа, поэтому кисти даёт тот, кто играет дорожку, а не сама дорожка.</remarks>
    public readonly struct PoseTrackHands
    {
        private PoseTrackHands(CreatureBone weaponHand, bool holdsWeapon, Quaternion weaponPlacement)
        {
            WeaponHand = weaponHand;
            HoldsWeapon = holdsWeapon;
            WeaponPlacement = weaponPlacement;
        }

        /// <summary>Пустые кисти: ведущая — правая, поворот кистей — от тела.</summary>
        public static PoseTrackHands Empty => new PoseTrackHands(CreatureBone.RightHand, false, Quaternion.identity);

        public CreatureBone WeaponHand { get; }

        /// <summary>Поворачивать ли ведущую кисть по оружию, а не по телу.</summary>
        public bool HoldsWeapon { get; }

        /// <summary>Постоянный доворот оружия на кости: без него заданное направление оружия не получить.</summary>
        public Quaternion WeaponPlacement { get; }

        public static PoseTrackHands Holding(CreatureBone weaponHand, Quaternion weaponPlacement)
        {
            return new PoseTrackHands(weaponHand, true, weaponPlacement);
        }

        /// <summary>Ведущая кисть названа, но пуста: телесное действие или оружие в ножнах.</summary>
        public static PoseTrackHands EmptyLeading(CreatureBone weaponHand)
        {
            return new PoseTrackHands(weaponHand, false, Quaternion.identity);
        }
    }
}
