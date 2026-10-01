using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Ведёт существ на экране: собирает тело на каждый заспавненный объект существа и убирает вместе с ним.</summary>
    /// <remarks>
    /// Как и реестр персонажей, работает и на хосте: тело нужно везде, где есть экран. Кубик полоски
    /// здоровья один на всех и живёт, пока живёт реестр.
    /// </remarks>
    public sealed class MobViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        private const float BAR_CUBE_SIZE = 1f;
        private const int BAR_CUBE_COUNT = 1;

        private readonly NetworkManager _network;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly IWorld _world;
        private readonly Material _barMaterial;
        private readonly Dictionary<int, MobView> _views = new Dictionary<int, MobView>();

        private Mesh _barCube;

        public MobViewRegistry(
            NetworkManager network,
            MobVisualCatalog catalog,
            CreatureAssembler assembler,
            IWorld world,
            Material barMaterial
        )
        {
            _network = network;
            _catalog = catalog;
            _assembler = assembler;
            _world = world;
            _barMaterial = barMaterial;
        }

        public Dictionary<int, MobView>.ValueCollection Views => _views.Values;

        public bool TryGetByNetworkId(uint networkId, out MobView view)
        {
            foreach (KeyValuePair<int, MobView> pair in _views)
            {
                if (pair.Value.NetworkId != networkId)
                    continue;

                view = pair.Value;

                return true;
            }

            view = null;

            return false;
        }

        public void Initialize()
        {
            CubeMeshBuilder cube = new CubeMeshBuilder(BAR_CUBE_COUNT);
            cube.AddCube(Vector3.zero, BAR_CUBE_SIZE, Color.white);
            _barCube = cube.Build("MobHealthBarCube");

            _network.ClientManager.Objects.OnSpawnedAdd += OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove += OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear += OnSpawnedClear;
        }

        public void Dispose()
        {
            _network.ClientManager.Objects.OnSpawnedAdd -= OnSpawnedAdd;
            _network.ClientManager.Objects.OnSpawnedRemove -= OnSpawnedRemove;
            _network.ClientManager.Objects.OnSpawnedClear -= OnSpawnedClear;

            DestroyAll();

            if (_barCube != null)
                Object.Destroy(_barCube);
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;
            float deltaTime = Time.deltaTime;
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            Transform cameraTransform = camera == null ? null : camera.transform;

            foreach (KeyValuePair<int, MobView> pair in _views)
                pair.Value.Update(tick, deltaTime, cameraTransform);
        }

        private void OnSpawnedAdd(int objectId, NetworkObject networkObject)
        {
            if (networkObject == null || _views.ContainsKey(objectId))
                return;

            if (networkObject.TryGetComponent(out MobNetworkBridge bridge) == false)
                return;

            _views.Add(objectId, new MobView(bridge, _catalog, _assembler, _world, _barCube, _barMaterial));
        }

        private void OnSpawnedRemove(int objectId, NetworkObject networkObject)
        {
            if (_views.TryGetValue(objectId, out MobView view) == false)
                return;

            view.Destroy();
            _views.Remove(objectId);
        }

        private void OnSpawnedClear()
        {
            DestroyAll();
        }

        private void DestroyAll()
        {
            foreach (KeyValuePair<int, MobView> pair in _views)
                pair.Value.Destroy();

            _views.Clear();
        }
    }
}
