using System;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using FishNet.Managing;
using FishNet.Object;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class NetworkObjectSpawnerTests
    {
        private const uint NETWORK_ID = 41u;

        private GameObject _networkRoot;
        private GameObject _prefabRoot;
        private NetworkObject _prefab;
        private NetworkObjectRegistry _objects;
        private NetworkObjectSpawner _spawner;
        private GameEntity _entity;

        [SetUp]
        public void SetUp()
        {
            _networkRoot = new GameObject("Spawner test network");
            _networkRoot.SetActive(false);
            NetworkManager network = _networkRoot.AddComponent<NetworkManager>();

            _prefabRoot = new GameObject("Spawner test prefab");
            _prefabRoot.SetActive(false);
            _prefab = _prefabRoot.AddComponent<NetworkObject>();
            _prefabRoot.AddComponent<EntityReplicator>();

            _objects = new NetworkObjectRegistry();
            Contexts contexts = new Contexts();
            _spawner = new NetworkObjectSpawner(network, _objects, new AuthoringComposition().Container, contexts);

            _entity = contexts.game.CreateEntity();
            _entity.AddNetworkId(NETWORK_ID);
            _entity.AddPosition(float3.zero);
            _entity.AddRotation(quaternion.identity);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_prefabRoot);
            Object.DestroyImmediate(_networkRoot);
        }

        [Test]
        public void ServerStop_ForgetsRegisteredObjectsAndDestroysTheirEntities()
        {
            GameObject removedObject = new GameObject("Spawner test removed object");
            _objects.Register(NETWORK_ID, removedObject.transform, null);

            try
            {
                _spawner.ForgetObjectsRemovedByServerStop();

                Assert.That(_objects.TryGet(NETWORK_ID, out Transform _), Is.False);
                Assert.That(_entity.isEnabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(removedObject);
            }
        }

        [Test]
        public void Spawn_WhenBridgePreparationFails_RemovesInstanceRecordAndEntity()
        {
            _prefabRoot.AddComponent<MobNetworkBridge>();
            int networkObjectsBefore = CountNetworkObjects();

            Assert.Throws<InvalidOperationException>(
                () => _spawner.Spawn<MobNetworkBridge>(_entity, _prefab, owner: null, prepareBridge: FailPreparation)
            );

            AssertNothingLeft(networkObjectsBefore);
        }

        [Test]
        public void Spawn_WhenPrefabHasNoBridge_RemovesInstanceRecordAndEntity()
        {
            int networkObjectsBefore = CountNetworkObjects();

            Assert.Throws<InvalidOperationException>(
                () => _spawner.Spawn<MobNetworkBridge>(_entity, _prefab, owner: null, prepareBridge: bridge => { })
            );

            AssertNothingLeft(networkObjectsBefore);
        }

        private void AssertNothingLeft(int networkObjectsBefore)
        {
            bool isRegistered = _objects.TryGet(NETWORK_ID, out Transform _);
            bool hasBridge = _objects.TryGetBridge(NETWORK_ID, out MobNetworkBridge _);

            Assert.That(CountNetworkObjects(), Is.EqualTo(networkObjectsBefore), "The instance must be destroyed.");
            Assert.That(isRegistered, Is.False);
            Assert.That(hasBridge, Is.False);
            Assert.That(_entity.isEnabled, Is.False, "The entity must be destroyed with its object.");
        }

        private int CountNetworkObjects()
        {
            return Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

        private void FailPreparation(MobNetworkBridge bridge)
        {
            throw new InvalidOperationException("Preparation failed.");
        }
    }
}
