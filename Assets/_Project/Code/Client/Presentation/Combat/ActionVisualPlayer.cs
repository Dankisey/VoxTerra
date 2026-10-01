using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Показывает визуалы действий на теле персонажа и убирает их, когда кончился срок.</summary>
    /// <remarks>
    /// Визуал встаёт в точку кости в момент срабатывания и за костью дальше не следует: это вспышка
    /// или след момента, а не часть тела. Время здесь — секунды кадра: на состояние игры оно не влияет.
    /// </remarks>
    public sealed class ActionVisualPlayer
    {
        private readonly Material _burstMaterial;
        private readonly List<SparkBurst> _bursts = new List<SparkBurst>();
        private readonly List<ShownPrefab> _prefabs = new List<ShownPrefab>();
        private readonly Dictionary<float, Mesh> _burstCubes = new Dictionary<float, Mesh>();

        public ActionVisualPlayer(Material burstMaterial)
        {
            _burstMaterial = burstMaterial;
        }

        public void Show(ActionVisualData visual, CharacterView character, uint seed)
        {
            switch (visual)
            {
                case PrefabActionVisualData prefab:
                    ShowPrefab(prefab, character);
                    break;

                case VoxelBurstActionVisualData burst:
                    ShowBurst(burst, character, seed);
                    break;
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
                Object.Destroy(prefab.Instance);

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

            GameObject instance = Object.Instantiate(visual.Prefab, position, rotation);
            _prefabs.Add(new ShownPrefab(instance, visual.LifetimeSeconds));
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
                bool hasBurnedOut = _bursts[index].Advance(deltaTime);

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

                if (prefab.RemainingSeconds > 0f)
                {
                    _prefabs[index] = prefab;

                    continue;
                }

                Object.Destroy(prefab.Instance);
                _prefabs.RemoveAt(index);
            }
        }

        private struct ShownPrefab
        {
            public readonly GameObject Instance;
            public float RemainingSeconds;

            public ShownPrefab(GameObject instance, float remainingSeconds)
            {
                Instance = instance;
                RemainingSeconds = remainingSeconds;
            }
        }
    }
}
