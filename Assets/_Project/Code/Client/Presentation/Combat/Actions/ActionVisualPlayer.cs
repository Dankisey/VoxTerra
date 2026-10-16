using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Infrastructure;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Показывает визуалы действий на теле персонажа и убирает их, когда кончился срок.</summary>
    /// <remarks>
    /// Визуал встаёт в точку кости в момент срабатывания и за костью дальше не следует: это вспышка
    /// или след момента, а не часть тела.
    /// </remarks>
    public sealed class ActionVisualPlayer
    {
        private readonly Material _burstMaterial;
        private readonly GameObjectPool _prefabPool;
        private readonly List<SparkBurst> _bursts = new List<SparkBurst>();
        private readonly List<ShownPrefab> _prefabs = new List<ShownPrefab>();
        private readonly Dictionary<float, Mesh> _burstCubes = new Dictionary<float, Mesh>();

        public ActionVisualPlayer(Material burstMaterial, GameObjectPool prefabPool)
        {
            _burstMaterial = burstMaterial;
            _prefabPool = prefabPool ?? throw new ArgumentNullException(nameof(prefabPool));
        }

        public void Show(ActionVisualData visual, CharacterView character, uint seed)
        {
            switch (visual)
            {
                case null:
                    return;

                case PrefabActionVisualData prefab:
                    ShowPrefab(prefab, character);
                    break;

                case VoxelBurstActionVisualData burst:
                    ShowBurst(burst, character, seed);
                    break;

                default:
                    string typeName = visual.GetType().Name;
                    string message = $"Unsupported action visual: {typeName}";
                    Debug.LogError(message);

                    return;
            }
        }

        public void Advance(float deltaTime)
        {
            AdvanceBursts(deltaTime);
            AdvancePrefabs(deltaTime);
        }

        public void Clear()
        {
            foreach (SparkBurst burst in _bursts)
                burst.Destroy();

            foreach (ShownPrefab prefab in _prefabs)
                _prefabPool.Return(prefab.Lease);

            foreach (Mesh cube in _burstCubes.Values)
                Object.Destroy(cube);

            _bursts.Clear();
            _prefabs.Clear();
            _burstCubes.Clear();
        }

        private void ShowPrefab(PrefabActionVisualData visual, CharacterView character)
        {
            bool hasPrefab = visual.Prefab != null && visual.Point != null;

            if (hasPrefab == false)
                return;

            if (character.TryGetPointNearBone(visual.Point.Bone, visual.Point.Offset, out Vector3 position, out Quaternion rotation) == false)
                return;

            GameObjectLease lease = _prefabPool.Rent(visual.Prefab);
            lease.Instance.transform.SetPositionAndRotation(position, rotation);
            _prefabs.Add(new ShownPrefab(lease, visual.LifetimeSeconds));
        }

        private void ShowBurst(VoxelBurstActionVisualData visual, CharacterView character, uint seed)
        {
            SparkVisual burst = visual.Burst;
            bool hasCubes = burst != null && burst.Count > 0 && visual.Point != null;

            if (hasCubes == false)
                return;

            if (character.TryGetPointNearBone(visual.Point.Bone, visual.Point.Offset, out Vector3 position, out Quaternion _) == false)
                return;

            _bursts.Add(new SparkBurst(position, seed, burst, CubeOf(burst.CubeSize), _burstMaterial));
        }

        /// <remarks>Меш один на размер кубика: возят его трансформы искр, а сам он не меняется.</remarks>
        private Mesh CubeOf(float size)
        {
            if (_burstCubes.TryGetValue(size, out Mesh cube))
                return cube;

            cube = SparkMesh.Cube(size);
            _burstCubes.Add(size, cube);

            return cube;
        }

        private void AdvanceBursts(float deltaTime)
        {
            for (int index = _bursts.Count - 1; index >= 0; index--)
            {
                _bursts[index].Advance(deltaTime);
                bool hasBurnedOut = _bursts[index].IsFinished;

                if (hasBurnedOut == false)
                    continue;

                _bursts[index].Destroy();
                _bursts.RemoveAt(index);
            }
        }

        private void AdvancePrefabs(float deltaTime)
        {
            for (int index = _prefabs.Count - 1; index >= 0; index--)
            {
                ShownPrefab prefab = _prefabs[index];
                prefab.RemainingSeconds -= deltaTime;

                bool isAlive = prefab.Lease.IsValid && prefab.RemainingSeconds > 0f;

                if (isAlive)
                {
                    _prefabs[index] = prefab;

                    continue;
                }

                _prefabPool.Return(prefab.Lease);
                _prefabs.RemoveAt(index);
            }
        }

        private struct ShownPrefab
        {
            public readonly GameObjectLease Lease;
            public float RemainingSeconds;

            public ShownPrefab(GameObjectLease lease, float remainingSeconds)
            {
                Lease = lease;
                RemainingSeconds = remainingSeconds;
            }
        }
    }
}
