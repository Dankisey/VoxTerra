using System.Collections.Generic;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    public static class WeaponVisualCatalogValidator
    {
        private const ushort NO_WEAPON_ID = 0;
        private const int MAX_BOW_STRING_FOLLOWERS = 1;

        public static bool IsValid(WeaponVisualCatalog catalog, List<string> errors)
        {
            if (catalog == null)
            {
                errors.Add("Weapon catalog is missing");

                return false;
            }

            HashSet<ushort> ids = new HashSet<ushort>();

            foreach (WeaponVisual weapon in catalog.Weapons)
                ValidateWeapon(weapon, ids, errors);

            return errors.Count == 0;
        }

        private static void ValidateWeapon(WeaponVisual weapon, HashSet<ushort> ids, List<string> errors)
        {
            string name = string.IsNullOrEmpty(weapon.Name) ? weapon.WeaponId.ToString() : weapon.Name;
            string title = "Weapon " + name;

            if (weapon.WeaponId == NO_WEAPON_ID)
                errors.Add(title + ": ID zero is reserved for no weapon");
            else if (ids.Add(weapon.WeaponId) == false)
                errors.Add(title + ": duplicate ID");

            if (weapon.Pieces.Count == 0)
                errors.Add(title + ": no pieces");

            int bowStringFollowers = 0;

            foreach (WeaponVisualPiece piece in weapon.Pieces)
            {
                ValidatePiece(piece, name, errors);

                if (piece.IsOnBowString)
                    bowStringFollowers++;
            }

            if (bowStringFollowers > MAX_BOW_STRING_FOLLOWERS)
                errors.Add(title + ": more than one piece follows the bowstring");
        }

        private static void ValidatePiece(WeaponVisualPiece piece, string weaponName, List<string> errors)
        {
            bool hasName = string.IsNullOrEmpty(piece.Name) == false;
            string pieceName = hasName ? piece.Name : "unnamed";
            string title = "Piece " + weaponName + "/" + pieceName;
            bool isNeverVisible = piece.Held.IsVisible == false && piece.Holstered.IsVisible == false;
            bool followsStringUnseen = piece.IsOnBowString && piece.Held.IsVisible == false;
            bool isPutAwayInHand = piece.Holstered.Bone == CreatureBone.LeftHand || piece.Holstered.Bone == CreatureBone.RightHand;
            bool holdsCalmlyOffHand = piece.HasCalmHand && isPutAwayInHand == false;

            if (hasName == false)
                errors.Add(title + ": empty name");

            if (piece.Mesh == null)
                errors.Add(title + ": model is missing");

            if (isNeverVisible)
                errors.Add(title + ": invisible both held and stowed");

            if (followsStringUnseen)
                errors.Add(title + ": follows the bowstring but is invisible when held");

            if (holdsCalmlyOffHand)
                errors.Add(title + ": relaxed hand point is set, but stowed piece is not attached to the hand");
        }
    }
}
