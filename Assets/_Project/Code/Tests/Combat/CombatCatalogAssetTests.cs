using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Validation;
using NUnit.Framework;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatCatalogAssetTests
    {
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";

        [Test]
        public void Catalog_ExistsAndPassesValidation()
        {
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, CATALOG_PATH);

            List<string> errors = new List<string>();

            Assert.That(CombatCatalogValidator.TryValidate(catalog.Definitions, catalog.Aim, errors), Is.True, string.Join("; ", errors));
        }

        [Test]
        public void Catalog_HashIsStable()
        {
            CombatCatalog catalog = AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH);

            Assert.That(catalog, Is.Not.Null, CATALOG_PATH);
            Assert.That(CombatContentHash.Compute(catalog.Definitions, catalog.Aim), Is.Not.EqualTo(0UL));
        }
    }
}
