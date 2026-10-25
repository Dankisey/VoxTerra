using System;
using _Project.Code.Editor.Content;
using _Project.Code.EntryPoint.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Infrastructure
{
    [TestFixture]
    public sealed class GameplayAssetsAssignmentTests
    {
        private readonly TestContentFinder _contentFinder = new TestContentFinder();

        private Object _root;
        private SerializedObject _serialized;
        private GameplayAssetsAssigner _assigner;

        [SetUp]
        public void SetUp()
        {
            Object source = AssetDatabase.LoadMainAssetAtPath(AddressablesContentMenu.ROOT_PATH);
            Assert.That(source, Is.Not.Null);
            _root = Object.Instantiate(source);
            _serialized = new SerializedObject(_root);
            _serialized.FindProperty(GameplayAssets.CAMERA_SETTINGS_FIELD).objectReferenceValue = null;
            _serialized.FindProperty(GameplayAssets.COMBAT_CATALOG_FIELD).objectReferenceValue = null;
            _serialized.ApplyModifiedPropertiesWithoutUndo();
            _assigner = new GameplayAssetsAssigner(_serialized);
        }

        [TearDown]
        public void TearDown()
        {
            _assigner?.Dispose();
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void Assign_UsesContentRootWithoutSceneInstaller_AndCanRepeat()
        {
            Object camera = _contentFinder.LoadGameplayAssets().CameraSettings;
            Object catalog = _contentFinder.LoadGameplayAssets().CombatCatalog;
            _assigner.Assign((GameplayAssets.CAMERA_SETTINGS_FIELD, camera), (GameplayAssets.COMBAT_CATALOG_FIELD, catalog));
            string snapshot = EditorJsonUtility.ToJson(_root);
            _assigner.Assign((GameplayAssets.CAMERA_SETTINGS_FIELD, camera), (GameplayAssets.COMBAT_CATALOG_FIELD, catalog));

            Assert.That(_serialized.FindProperty(GameplayAssets.CAMERA_SETTINGS_FIELD).objectReferenceValue, Is.SameAs(camera));
            Assert.That(_serialized.FindProperty(GameplayAssets.COMBAT_CATALOG_FIELD).objectReferenceValue, Is.SameAs(catalog));
            Assert.That(EditorJsonUtility.ToJson(_root), Is.EqualTo(snapshot));
        }

        [Test]
        public void Assign_MissingSecondField_DoesNotWriteFirstReference()
        {
            Object camera = _contentFinder.LoadGameplayAssets().CameraSettings;
            string snapshot = EditorJsonUtility.ToJson(_root);

            Assert.Throws<InvalidOperationException>(() => _assigner.Assign((GameplayAssets.CAMERA_SETTINGS_FIELD, camera), ("_removedField", camera)));
            Assert.That(_serialized.FindProperty(GameplayAssets.CAMERA_SETTINGS_FIELD).objectReferenceValue, Is.Null);
            Assert.That(EditorJsonUtility.ToJson(_root), Is.EqualTo(snapshot));
        }

        [Test]
        public void Assign_WrongAssetType_DoesNotWriteAnyReference()
        {
            Object camera = _contentFinder.LoadGameplayAssets().CameraSettings;
            string snapshot = EditorJsonUtility.ToJson(_root);

            Assert.Throws<InvalidOperationException>(() => _assigner.Assign((GameplayAssets.CAMERA_SETTINGS_FIELD, camera), (GameplayAssets.COMBAT_CATALOG_FIELD, camera)));
            Assert.That(EditorJsonUtility.ToJson(_root), Is.EqualTo(snapshot));
        }
    }
}
