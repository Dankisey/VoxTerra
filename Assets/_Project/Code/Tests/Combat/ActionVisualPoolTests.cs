using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionVisualPoolTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const float LIFETIME_SECONDS = 1f;
        private const uint SEED = 1u;

        private GameObject _root;
        private GameObject _prefab;
        private GameObjectPool _pool;
        private ActionVisualPlayer _player;
        private CharacterView _character;
        private PrefabActionVisualData _visual;

        [SetUp]
        public void SetUp()
        {
            _pool = new GameObjectPool(new PreloadedAssetsLoader());
            _player = new ActionVisualPlayer(null, null, _pool, null);
            _prefab = new GameObject("Action visual prefab");
            _root = new GameObject("Action visual character");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            Assert.That(model, Is.Not.Null);
            Assert.That(definition, Is.Not.Null);
            Object.Instantiate(model, _root.transform, false);
            CreatureRigView rig = _root.AddComponent<CreatureRigView>();
            rig.Bind(definition);
            PlayerNetworkBridge bridge = _root.AddComponent<PlayerNetworkBridge>();
            _character = new CharacterView(rig, new PlayerPresentationReader(null, null), bridge, null, null, null, null, null, null);
            ActionVisualPoint point = new ActionVisualPoint(CreatureBone.RightHand, Vector3.forward);
            _visual = new PrefabActionVisualData(point, _prefab, LIFETIME_SECONDS);
        }

        [TearDown]
        public void TearDown()
        {
            _player.Clear();
            _pool.Dispose();
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_prefab);
        }

        [Test]
        public void ExpiredPrefab_ReturnsToThePoolAndTheNextVisualReusesIt()
        {
            GameObjectLease initial = _pool.Rent(_prefab);
            GameObject instance = initial.Instance;
            initial.Dispose();
            _player.Show(_visual, _character, SEED);
            Assert.That(instance.activeSelf, Is.True);
            Assert.That(_character.TryGetPointNearBone(_visual.Point.Bone, _visual.Point.Offset, out Vector3 position, out Quaternion rotation), Is.True);
            Assert.That(instance.transform.position, Is.EqualTo(position));
            Assert.That(instance.transform.rotation, Is.EqualTo(rotation));
            _player.Advance(LIFETIME_SECONDS);

            Assert.That(instance != null, Is.True);
            Assert.That(instance.activeSelf, Is.False);
            _player.Show(_visual, _character, SEED);
            Assert.That(instance.activeSelf, Is.True);
            _player.Clear();
            Assert.That(instance.activeSelf, Is.False);
        }

        [Test]
        public void Clear_ReturnsActivePrefabsWithoutDuplicatingThemOnRepeatedCleanup()
        {
            GameObjectLease initial = _pool.Rent(_prefab);
            GameObject instance = initial.Instance;
            initial.Dispose();
            _player.Show(_visual, _character, SEED);
            _player.Clear();
            _player.Clear();
            GameObjectLease reused = _pool.Rent(_prefab);
            GameObjectLease other = _pool.Rent(_prefab);

            Assert.That(reused.Instance, Is.SameAs(instance));
            Assert.That(other.Instance, Is.Not.SameAs(instance));
            reused.Dispose();
            other.Dispose();
        }
    }
}
