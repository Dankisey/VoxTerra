using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using UnityEditor;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Проверяет настоящий catalog, который загружает сервер перед сетевой сессией.</summary>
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

            Assert.That(CombatCatalogValidation.TryValidate(catalog.Definitions, catalog.Aim, errors), Is.True, string.Join("; ", errors));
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
