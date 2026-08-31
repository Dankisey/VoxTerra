using System.Collections.Generic;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Проверка каталога оружия: собирает все ошибки разом, а не падает на первой.</summary>
    /// <remarks>
    /// Каталог набирают руками в инспекторе, и ошибки в нём тихие: кусок без модели просто
    /// не появится, две записи с одним номером молча перекроют друг друга, а кусок,
    /// невидимый в обоих состояниях, вообще никогда не покажется. Проверка ловит именно
    /// такие случаи — те, которые на экране выглядят как «оружия почему-то нет».
    /// </remarks>
    public static class WeaponVisualCatalogValidation
    {
        public static bool IsValid(WeaponVisualCatalog catalog, List<string> errors)
        {
            if (catalog == null)
            {
                errors.Add("Каталог оружия не задан");

                return false;
            }

            HashSet<ushort> ids = new HashSet<ushort>();

            for (int index = 0; index < catalog.Weapons.Count; index++)
                ValidateWeapon(catalog.Weapons[index], ids, errors);

            return errors.Count == 0;
        }

        private static void ValidateWeapon(WeaponVisual weapon, HashSet<ushort> ids, List<string> errors)
        {
            string name = string.IsNullOrEmpty(weapon.Name) ? weapon.WeaponId.ToString() : weapon.Name;
            int bowStringFollowers = 0;

            if (weapon.WeaponId == 0)
                errors.Add("Оружие " + name + ": номер ноль зарезервирован под «оружия нет»");
            else if (ids.Add(weapon.WeaponId) == false)
                errors.Add("Оружие " + name + ": номер повторяется");

            if (weapon.Pieces.Count == 0)
                errors.Add("Оружие " + name + ": нет ни одного куска");

            for (int index = 0; index < weapon.Pieces.Count; index++)
            {
                ValidatePiece(weapon.Pieces[index], name, errors);

                if (weapon.Pieces[index].FollowsBowString)
                    bowStringFollowers++;
            }

            if (bowStringFollowers > 1)
                errors.Add("Оружие " + name + ": за тетивой следует больше одного куска");
        }

        private static void ValidatePiece(WeaponVisualPiece piece, string weaponName, List<string> errors)
        {
            string name = weaponName + "/" + (string.IsNullOrEmpty(piece.Name) ? "без имени" : piece.Name);

            if (string.IsNullOrEmpty(piece.Name))
                errors.Add("Кусок " + name + ": пустое имя");

            if (piece.Mesh == null)
                errors.Add("Кусок " + name + ": нет модели");

            if (piece.Held.IsVisible == false && piece.Holstered.IsVisible == false)
                errors.Add("Кусок " + name + ": невидим и в руке, и убранным");

            if (piece.FollowsBowString && piece.Held.IsVisible == false)
                errors.Add("Кусок " + name + ": следует за тетивой, но не виден в руке");
        }
    }
}
