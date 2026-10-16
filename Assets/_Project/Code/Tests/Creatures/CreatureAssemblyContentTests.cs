using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Creatures
{
    [TestFixture]
    public sealed class CreatureAssemblyContentTests
    {
        private const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";

        private GameObjectFactory _objects;
        private CreatureBody _body;

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
            Assert.That(species, Is.Not.Null);
            _body = new CreatureAssembler(null, _objects).Assemble(species, Vector3.zero, Quaternion.identity);
        }

        [TearDown]
        public void TearDown()
        {
            _body?.Destroy();
            _objects.Dispose();
        }

        [Test]
        public void BodyDestroy_RemovesItsFactoryModelAndProceduralRoot()
        {
            GameObject root = _body.Root;
            GameObject model = root.transform.GetChild(0).gameObject;
            _body.Destroy();

            Assert.That(root == null, Is.True);
            Assert.That(model == null, Is.True);
            Assert.DoesNotThrow(_body.Destroy);
        }

        [Test]
        public void ExternalRootDestroy_ThenBodyAndFactoryCleanupIsSafe()
        {
            Object.DestroyImmediate(_body.Root);

            Assert.DoesNotThrow(_body.Destroy);
            Assert.DoesNotThrow(_objects.Dispose);
        }
    }
}
