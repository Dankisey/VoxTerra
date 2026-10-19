using System.Collections.Generic;
using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Combat.Weapons
{
    /// <summary>Проверяет каталог оружия и собирает все ошибки разом.</summary>
    /// <remarks>
    /// Ловит тихие ошибки ручного набора — те, что на экране выглядят как «оружия почему-то нет»:
    /// кусок без модели, повтор номера, кусок, невидимый в обоих состояниях.
    /// </remarks>
    public static class WeaponVisualCatalogValidator
    {
        private const ushort NO_WEAPON_ID = 0;
        private const int MAX_BOW_STRING_FOLLOWERS = 1;

        public static bool IsValid(WeaponVisualCatalog catalog, List<string> errors)
        {
            if (catalog == null)
            {
                errors.Add("Каталог оружия не задан");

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
            string title = "Оружие " + name;

            if (weapon.WeaponId == NO_WEAPON_ID)
                errors.Add(title + ": номер ноль зарезервирован под «оружия нет»");
            else if (ids.Add(weapon.WeaponId) == false)
                errors.Add(title + ": номер повторяется");

            if (weapon.Pieces.Count == 0)
                errors.Add(title + ": нет ни одного куска");

            int bowStringFollowers = 0;

            foreach (WeaponVisualPiece piece in weapon.Pieces)
            {
                ValidatePiece(piece, name, errors);

                if (piece.IsOnBowString)
                    bowStringFollowers++;
            }

            if (bowStringFollowers > MAX_BOW_STRING_FOLLOWERS)
                errors.Add(title + ": за тетивой следует больше одного куска");
        }

        private static void ValidatePiece(WeaponVisualPiece piece, string weaponName, List<string> errors)
        {
            bool hasName = string.IsNullOrEmpty(piece.Name) == false;
            string pieceName = hasName ? piece.Name : "без имени";
            string title = "Кусок " + weaponName + "/" + pieceName;
            bool isNeverVisible = piece.Held.IsVisible == false && piece.Holstered.IsVisible == false;
            bool followsStringUnseen = piece.IsOnBowString && piece.Held.IsVisible == false;
            bool isPutAwayInHand = piece.Holstered.Bone == CreatureBone.LeftHand || piece.Holstered.Bone == CreatureBone.RightHand;
            bool holdsCalmlyOffHand = piece.HasCalmHand && isPutAwayInHand == false;

            if (hasName == false)
                errors.Add(title + ": пустое имя");

            if (piece.Mesh == null)
                errors.Add(title + ": нет модели");

            if (isNeverVisible)
                errors.Add(title + ": невидим и в руке, и убранным");

            if (followsStringUnseen)
                errors.Add(title + ": следует за тетивой, но не виден в руке");

            if (holdsCalmlyOffHand)
                errors.Add(title + ": точка спокойной кисти задана, но убранным кусок не в кисти");
        }
    }
}
