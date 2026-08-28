using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <summary>
    /// Каталог моделей оружия: правила заполнения и настоящий ассет, который читает клиент.
    /// </summary>
    /// <remarks>
    /// Настоящий ассет проверяется здесь по той же причине, что и каталог частей тела:
    /// ошибки в нём тихие. Оружие без записи в каталоге просто не появится на персонаже,
    /// и на экране это выглядит как «модель почему-то не прикрутили», а не как ошибка.
    /// </remarks>
    [TestFixture]
    public sealed class WeaponVisualCatalogTests
    {
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/Weapons/WeaponVisualCatalog.asset";
        private const string COMBAT_CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string WEAPON_ART_DIRECTORY = "Assets/_Project/Art/Weapons/";

        [Test]
        public void Catalog_ExistsAndPassesValidation()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            List<string> errors = new List<string>();

            Assert.That(WeaponVisualCatalogValidation.IsValid(catalog, errors), Is.True, string.Join("; ", errors));
        }

        /// <remarks>
        /// Номера — единственная связь между симуляцией и отображением оружия. Разошлись —
        /// и персонаж бегает с пустыми руками, хотя сервер считает, что оружие надето.
        /// </remarks>
        [Test]
        public void Catalog_CoversEveryWeaponOfCombatCatalog()
        {
            WeaponVisualCatalog catalog = LoadCatalog();
            CombatCatalog combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_CATALOG_PATH);

            Assert.That(combat, Is.Not.Null, COMBAT_CATALOG_PATH);
            Assert.That(combat.Definitions.Weapons, Is.Not.Empty);

            for (int index = 0; index < combat.Definitions.Weapons.Count; index++)
            {
                ushort id = combat.Definitions.Weapons[index].Id;

                Assert.That(catalog.TryGetWeapon(id, out WeaponVisual _), Is.True, "Нет моделей оружия " + id);
            }
        }

        [Test]
        public void Catalog_UsesOnlyWeaponArt()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            for (int weaponIndex = 0; weaponIndex < catalog.Weapons.Count; weaponIndex++)
            {
                WeaponVisual weapon = catalog.Weapons[weaponIndex];

                for (int pieceIndex = 0; pieceIndex < weapon.Pieces.Count; pieceIndex++)
                {
                    string path = AssetDatabase.GetAssetPath(weapon.Pieces[pieceIndex].Mesh);

                    Assert.That(path, Does.StartWith(WEAPON_ART_DIRECTORY), weapon.Name + "/" + weapon.Pieces[pieceIndex].Name);
                }
            }
        }

        /// <remarks>
        /// Клинок обязан переезжать между рукой и бедром — в этом весь смысл двух состояний.
        /// Ножны при этом остаются на месте: их положение одинаково в обоих.
        /// </remarks>
        [Test]
        public void Katana_MovesBladeBetweenHandAndHip()
        {
            WeaponVisualCatalog catalog = LoadCatalog();

            Assert.That(catalog.TryGetWeapon((ushort)CombatActionId.Katana, out WeaponVisual katana), Is.True);

            WeaponVisualPiece blade = katana.Pieces[0];

            Assert.That(blade.Held.Bone, Is.EqualTo(HumanBodyBones.RightHand));
            Assert.That(blade.Holstered.Bone, Is.EqualTo(HumanBodyBones.Hips));
            Assert.That(blade.PlacementOf(true), Is.SameAs(blade.Held));
            Assert.That(blade.PlacementOf(false), Is.SameAs(blade.Holstered));
        }

        [Test]
        public void Validation_RejectsRepeatedIdEmptyWeaponAndBrokenPiece()
        {
            WeaponVisualCatalog catalog = ScriptableObject.CreateInstance<WeaponVisualCatalog>();
            List<string> errors = new List<string>();

            Assert.That(WeaponVisualCatalogValidation.IsValid(catalog, errors), Is.True);

            errors.Clear();
            SetWeapons(catalog,
                new WeaponVisual(1, "Katana", VisiblePiece("Blade")),
                new WeaponVisual(1, "Bow", VisiblePiece("Bow")),
                new WeaponVisual(0, "Broken"),
                new WeaponVisual(2, "Hidden", HiddenPiece("Ghost")));

            Assert.That(WeaponVisualCatalogValidation.IsValid(catalog, errors), Is.False);
            Assert.That(errors.Count, Is.EqualTo(4), string.Join("; ", errors));

            Object.DestroyImmediate(catalog);
        }

        private static WeaponVisualPiece VisiblePiece(string name)
        {
            return new WeaponVisualPiece(
                name,
                Resources.GetBuiltinResource<Mesh>("Cube.fbx"),
                new WeaponVisualPlacement(true, HumanBodyBones.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(true, HumanBodyBones.Hips, Vector3.zero, Vector3.zero));
        }

        private static WeaponVisualPiece HiddenPiece(string name)
        {
            return new WeaponVisualPiece(
                name,
                Resources.GetBuiltinResource<Mesh>("Cube.fbx"),
                new WeaponVisualPlacement(false, HumanBodyBones.RightHand, Vector3.zero, Vector3.zero),
                new WeaponVisualPlacement(false, HumanBodyBones.Hips, Vector3.zero, Vector3.zero));
        }

        /// <remarks>
        /// Список закрыт от записи снаружи — его набирают в инспекторе. Тесту он нужен
        /// заполненным заведомо неверно, и рефлексия здесь дешевле, чем публичный сеттер,
        /// который в игре не нужен никому.
        /// </remarks>
        private static void SetWeapons(WeaponVisualCatalog catalog, params WeaponVisual[] weapons)
        {
            FieldInfo field = typeof(WeaponVisualCatalog)
                .GetField("_weapons", BindingFlags.Instance | BindingFlags.NonPublic);
            List<WeaponVisual> target = (List<WeaponVisual>)field.GetValue(catalog);

            target.Clear();
            target.AddRange(weapons);
        }

        private static WeaponVisualCatalog LoadCatalog()
        {
            WeaponVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<WeaponVisualCatalog>(CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, CATALOG_PATH);

            return catalog;
        }
    }
}
