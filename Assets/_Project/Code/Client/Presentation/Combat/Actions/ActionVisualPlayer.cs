using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World;
using Unity.Mathematics;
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
        private readonly Material _scatterMaterial;
        private readonly GameObjectPool _prefabPool;
        private readonly IBlockReader _blocks;
        private readonly GroundScatterer _groundScatterer = new GroundScatterer();
        private readonly List<SparkBurst> _bursts = new List<SparkBurst>();
        private readonly List<VoxelScatter> _scatters = new List<VoxelScatter>();
        private readonly List<ActionShockwave> _waves = new List<ActionShockwave>();
        private readonly List<ScatterCube> _cubes = new List<ScatterCube>();
        private readonly List<ShownPrefab> _prefabs = new List<ShownPrefab>();
        private readonly Dictionary<float, Mesh> _burstCubes = new Dictionary<float, Mesh>();

        /// <param name="scatterMaterial">Материал с цветом вершин: им рисуется разлёт вокселей.</param>
        /// <param name="blocks">По ним разлёт из земли находит блок под точкой и берёт его цвет, а кубики падают на блоки.</param>
        public ActionVisualPlayer(Material burstMaterial, Material scatterMaterial, GameObjectPool prefabPool, IBlockReader blocks)
        {
            _burstMaterial = burstMaterial;
            _scatterMaterial = scatterMaterial;
            _prefabPool = prefabPool ?? throw new ArgumentNullException(nameof(prefabPool));
            _blocks = blocks;
        }

        public void Show(ActionVisualData visual, ICombatantView character, uint seed)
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

                case GroundScatterActionVisualData ground:
                    ShowGroundScatter(ground, character, seed);
                    break;

                case ShockwaveActionVisualData wave:
                    ShowWave(wave, character);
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
            AdvanceScatters(deltaTime);
            AdvanceWaves(deltaTime);
            AdvancePrefabs(deltaTime);
        }

        public void Clear()
        {
            foreach (SparkBurst burst in _bursts)
                burst.Destroy();

            foreach (VoxelScatter scatter in _scatters)
                scatter.Destroy();

            foreach (ActionShockwave wave in _waves)
                wave.Destroy();

            foreach (ShownPrefab prefab in _prefabs)
                _prefabPool.Return(prefab.Lease);

            foreach (Mesh cube in _burstCubes.Values)
                Object.Destroy(cube);

            _bursts.Clear();
            _scatters.Clear();
            _waves.Clear();
            _prefabs.Clear();
            _burstCubes.Clear();
        }

        private void ShowWave(ShockwaveActionVisualData visual, ICombatantView character)
        {
            bool canShow = visual.Radius > 0f && visual.DurationSeconds > 0f && visual.CubeSize > 0f
                && character != null && _burstMaterial != null;

            if (canShow)
                _waves.Add(new ActionShockwave(character.VisibleFeetPosition, visual, _burstMaterial));
        }

        private void ShowPrefab(PrefabActionVisualData visual, ICombatantView character)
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

        private void ShowBurst(VoxelBurstActionVisualData visual, ICombatantView character, uint seed)
        {
            SparkVisual burst = visual.Burst;
            bool hasCubes = burst != null && burst.Count > 0 && visual.Point != null;

            if (hasCubes == false)
                return;

            if (character.TryGetPointNearBone(visual.Point.Bone, visual.Point.Offset, out Vector3 position, out Quaternion _) == false)
                return;

            _bursts.Add(new SparkBurst(position, seed, burst, burst.Color, CubeOf(burst.CubeSize), _burstMaterial));
        }

        /// <remarks>
        /// Разлёт встаёт на первый непустой блок под точкой: на твёрдом — кубики цвета блока, на воде — брызги
        /// на её поверхности. Под точкой пусто в пределах поиска — удар пришёлся над обрывом, разлёта нет.
        /// </remarks>
        private void ShowGroundScatter(GroundScatterActionVisualData visual, ICombatantView character, uint seed)
        {
            bool canScatter = visual.Point != null && visual.Motion != null && _blocks != null;

            if (canScatter == false)
                return;

            if (character.TryGetPointNearBone(visual.Point.Bone, visual.Point.Offset, out Vector3 point, out Quaternion _) == false)
                return;

            if (TryFindSurface(point, visual.SearchBlocks, out Vector3 surface, out BlockType block) == false)
                return;

            Color color = BlockProperties.Colors[(int)block];
            bool isWater = block == BlockType.Water;
            _groundScatterer.Scatter(visual, surface, color, isWater, seed, _cubes);
            ScatterCubeMover mover = new ScatterCubeMover(_blocks, visual.Motion);
            _scatters.Add(new VoxelScatter(_cubes, mover, visual.Motion, _scatterMaterial));
        }

        private bool TryFindSurface(Vector3 point, int searchBlocks, out Vector3 surface, out BlockType block)
        {
            int3 cell = (int3)math.floor((float3)point);

            for (int step = 0; step <= searchBlocks; step++)
            {
                block = _blocks.GetBlock(cell);
                bool isWater = block == BlockType.Water;

                if (isWater || _blocks.IsSolid(cell))
                {
                    int top = isWater ? WaterTopOf(cell) : cell.y;
                    surface = new Vector3(point.x, top + 1f, point.z);

                    return true;
                }

                cell.y--;
            }

            surface = point;
            block = BlockType.Air;

            return false;
        }

        /// <remarks>Конец дубины может уйти под воду: брызги встают на верх водяного столба, а не на дно.</remarks>
        private int WaterTopOf(int3 cell)
        {
            int3 above = cell + new int3(0, 1, 0);

            while (_blocks.GetBlock(above) == BlockType.Water)
            {
                cell = above;
                above.y++;
            }

            return cell.y;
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

        private void AdvanceScatters(float deltaTime)
        {
            for (int index = _scatters.Count - 1; index >= 0; index--)
            {
                _scatters[index].Advance(deltaTime);

                if (_scatters[index].IsFinished == false)
                    continue;

                _scatters[index].Destroy();
                _scatters.RemoveAt(index);
            }
        }

        private void AdvanceWaves(float deltaTime)
        {
            for (int index = _waves.Count - 1; index >= 0; index--)
            {
                ActionShockwave wave = _waves[index];
                wave.Advance(deltaTime);

                if (wave.IsFinished == false)
                    continue;

                wave.Destroy();
                _waves.RemoveAt(index);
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
