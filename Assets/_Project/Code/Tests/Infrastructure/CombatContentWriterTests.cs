using System.Collections.Generic;
using System.Text.RegularExpressions;
using _Project.Code.Editor.Combat;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace _Project.Code.Tests.Infrastructure
{
    /// <summary>Пересборка боевого контента удаляет и пересоздаёт только свои ассеты.</summary>
    /// <remarks>
    /// Писатель работает во временной папке с парой определений: настоящий каталог и его 43 ассета
    /// тест не трогает. Ассет «руками» создаётся прямо через AssetDatabase, без метки генератора.
    /// </remarks>
    [TestFixture]
    public sealed class CombatContentWriterTests
    {
        private const string ROOT = "Assets/_Project/CombatContentWriterTestTemp";
        private const string CATALOG_PATH = ROOT + "/CombatCatalog.asset";
        private const string DAMAGE_TYPES = ROOT + "/DamageTypes";
        private const string STATS = ROOT + "/Stats";
        private const string FIRE = "Fire";
        private const string FROST = "Frost";
        private const ushort FIRE_ID = 1;
        private const ushort FROST_ID = 2;
        private const ushort HAND_MADE_ID = 9;
        private const float HAND_MADE_BASE = 3f;

        private CombatContentWriter _writer;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(ROOT);
            AssetDatabase.CreateFolder("Assets/_Project", "CombatContentWriterTestTemp");
            _writer = new CombatContentWriter(ROOT, CATALOG_PATH);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(ROOT);
        }

        [Test]
        public void WrittenDefinitions_CarryTheGeneratorLabel()
        {
            Assert.That(_writer.TryWrite(DamageTypes(FIRE, FROST)), Is.True);

            Assert.That(GeneratedAssetLabel.IsOn(PathOf(DAMAGE_TYPES, FIRE)), Is.True);
            Assert.That(GeneratedAssetLabel.IsOn(PathOf(DAMAGE_TYPES, FROST)), Is.True);
        }

        [Test]
        public void Rewrite_KeepsTheGuid()
        {
            _writer.TryWrite(DamageTypes(FIRE));
            string guidBefore = AssetDatabase.AssetPathToGUID(PathOf(DAMAGE_TYPES, FIRE));

            new CombatContentWriter(ROOT, CATALOG_PATH).TryWrite(DamageTypes(FIRE));

            Assert.That(AssetDatabase.AssetPathToGUID(PathOf(DAMAGE_TYPES, FIRE)), Is.EqualTo(guidBefore));
        }

        [Test]
        public void GeneratedDefinitionGoneFromDefaults_IsRemoved()
        {
            _writer.TryWrite(DamageTypes(FIRE, FROST));

            new CombatContentWriter(ROOT, CATALOG_PATH).TryWrite(DamageTypes(FIRE));

            Assert.That(Exists(PathOf(DAMAGE_TYPES, FIRE)), Is.True);
            Assert.That(Exists(PathOf(DAMAGE_TYPES, FROST)), Is.False);
        }

        [Test]
        public void HandMadeDefinition_IsKeptWithAWarning()
        {
            string handMade = CreateHandMadeStat("Luck");
            LogAssert.Expect(LogType.Warning, new Regex("Kept hand-made combat definitions"));

            _writer.TryWrite(DamageTypes(FIRE));

            Assert.That(Exists(handMade), Is.True, "ручной ассет удалён");
        }

        /// <remarks>Ручной ассет другого вида на месте нового определения: ничего не пишется, даже соседние определения.</remarks>
        [Test]
        public void HandMadeAssetOfAnotherKindInTheWay_StopsBeforeAnyChange()
        {
            string handMade = CreateHandMadeStatAt(PathOf(DAMAGE_TYPES, FIRE));
            LogAssert.Expect(LogType.Error, new Regex("Combat content was not rebuilt"));

            bool isWritten = _writer.TryWrite(DamageTypes(FIRE, FROST));

            Assert.That(isWritten, Is.False);
            Assert.That(AssetDatabase.LoadMainAssetAtPath(handMade), Is.InstanceOf<StatDefinition>(), "ручной ассет заменён");
            Assert.That(Exists(PathOf(DAMAGE_TYPES, FROST)), Is.False, "соседнее определение записано");
            Assert.That(Exists(CATALOG_PATH), Is.False, "каталог записан");
        }

        [Test]
        public void GeneratedAssetChangingKind_IsRecreatedWithAWarning()
        {
            string generated = CreateHandMadeStatAt(PathOf(DAMAGE_TYPES, FIRE));
            GeneratedAssetLabel.PutOn(AssetDatabase.LoadMainAssetAtPath(generated));
            LogAssert.Expect(LogType.Warning, new Regex("changes kind from StatDefinition to DamageTypeDefinition"));

            bool isWritten = _writer.TryWrite(DamageTypes(FIRE));

            Assert.That(isWritten, Is.True);
            Assert.That(AssetDatabase.LoadMainAssetAtPath(generated), Is.InstanceOf<DamageTypeDefinition>());
        }

        private static CombatCatalogData DamageTypes(params string[] names)
        {
            List<DamageTypeDefinition> damageTypes = new List<DamageTypeDefinition>();

            for (int index = 0; index < names.Length; index++)
            {
                ushort id = names[index] == FIRE ? FIRE_ID : FROST_ID;
                DamageTypeDefinition damageType = DamageTypeDefinition.Create(id);
                damageType.name = names[index];
                damageTypes.Add(damageType);
            }

            return new CombatCatalogData(null, null, null, damageTypes, null, null);
        }

        private static string CreateHandMadeStat(string name)
        {
            if (AssetDatabase.IsValidFolder(STATS) == false)
                AssetDatabase.CreateFolder(ROOT, "Stats");

            return CreateHandMadeStatAt(PathOf(STATS, name));
        }

        private static string CreateHandMadeStatAt(string path)
        {
            string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');

            if (AssetDatabase.IsValidFolder(folder) == false)
                AssetDatabase.CreateFolder(ROOT, System.IO.Path.GetFileName(folder));

            StatDefinition stat = StatDefinition.Create(HAND_MADE_ID, CombatStatKind.None, HAND_MADE_BASE);
            AssetDatabase.CreateAsset(stat, path);

            return path;
        }

        private static string PathOf(string folder, string name)
        {
            return folder + "/" + name + ".asset";
        }

        private static bool Exists(string path)
        {
            return AssetDatabase.LoadMainAssetAtPath(path) != null;
        }
    }
}
