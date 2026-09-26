using System;
using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.World
{
    /// <remarks>
    /// Объекты чанков никогда не уничтожаются, только возвращаются в пул: иначе сборщик мусора
    /// срабатывает ровно тогда, когда игрок движется. Материалов два на все чанки — ради SRP Batcher.
    /// </remarks>
    public sealed class ChunkViewPool : IChunkMeshSink, IDisposable
    {
        private const string ROOT_NAME = "Chunks";
        private const string VIEW_NAME_PREFIX = "Chunk";
        private const int INDEX_BYTES = sizeof(int);

        private readonly Stack<MeshFilter> _freeViews = new();
        private readonly Dictionary<int3, MeshFilter> _shownViews = new();
        private readonly Dictionary<int3, long> _meshBytes = new();
        private readonly Material[] _materials;
        private readonly Transform _root;

        public ChunkViewPool(WorldSettings settings)
        {
            _materials = new[] { settings.ChunkMaterial, settings.WaterMaterial };
            _root = new GameObject(ROOT_NAME).transform;
        }

        public int ShownCount => _shownViews.Count;

        /// <summary>Обязано выходить на плато — иначе пул течёт.</summary>
        public int CreatedCount { get; private set; }

        /// <summary>Вершины плюс индексы нарисованных чанков; скрытые в пуле не считаются.</summary>
        public long MeshMemoryBytes { get; private set; }

        /// <summary>Отладка: разводит шов геометрии и артефакт карты теней.</summary>
        public bool IsShadowCastingEnabled { get; private set; } = true;

        public void SetShadowCasting(bool isEnabled)
        {
            IsShadowCastingEnabled = isEnabled;

            foreach (MeshFilter view in _shownViews.Values)
                ApplyShadowCasting(view);

            foreach (MeshFilter view in _freeViews)
                ApplyShadowCasting(view);
        }

        public void Submit(
            int3 chunkCoordinate,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices
        )
        {
            bool isEmpty = vertices.Length == 0;

            if (isEmpty)
            {
                Hide(chunkCoordinate);

                return;
            }

            MeshFilter view = GetOrRentView(chunkCoordinate);
            int indexCount = indices.Length + waterIndices.Length;

            ChunkMeshBuilder.Apply(view.sharedMesh, vertices, indices, waterIndices);
            TrackMeshBytes(chunkCoordinate, vertices.Length, indexCount);
        }

        public void Hide(int3 chunkCoordinate)
        {
            if (_shownViews.Remove(chunkCoordinate, out MeshFilter view) == false)
                return;

            ForgetMeshBytes(chunkCoordinate);
            view.sharedMesh.Clear(false);
            view.gameObject.SetActive(false);
            _freeViews.Push(view);
        }

        public void Dispose()
        {
            foreach (MeshFilter view in _shownViews.Values)
                DestroyMeshOf(view);

            foreach (MeshFilter view in _freeViews)
                DestroyMeshOf(view);

            _shownViews.Clear();
            _freeViews.Clear();
            _meshBytes.Clear();
            MeshMemoryBytes = 0;

            if (_root != null)
                Object.Destroy(_root.gameObject);
        }

        private MeshFilter GetOrRentView(int3 chunkCoordinate)
        {
            if (_shownViews.TryGetValue(chunkCoordinate, out MeshFilter view))
                return view;

            view = Rent(chunkCoordinate);
            _shownViews.Add(chunkCoordinate, view);

            return view;
        }

        private MeshFilter Rent(int3 chunkCoordinate)
        {
            MeshFilter view = _freeViews.Count > 0 ? _freeViews.Pop() : Create();
            float3 worldOrigin = ChunkCoordinates.ToWorldOrigin(chunkCoordinate);

            view.gameObject.name = $"{VIEW_NAME_PREFIX} {chunkCoordinate}";
            view.transform.position = worldOrigin;
            view.gameObject.SetActive(true);

            return view;
        }

        private MeshFilter Create()
        {
            GameObject instance = new($"{VIEW_NAME_PREFIX} {CreatedCount}");
            CreatedCount++;
            instance.transform.SetParent(_root, false);

            MeshFilter filter = instance.AddComponent<MeshFilter>();
            filter.sharedMesh = new Mesh { name = instance.name };

            MeshRenderer renderer = instance.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials;
            renderer.shadowCastingMode = CurrentShadowCastingMode();

            return filter;
        }

        private ShadowCastingMode CurrentShadowCastingMode()
        {
            return IsShadowCastingEnabled ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private void ApplyShadowCasting(MeshFilter view)
        {
            if (view != null)
                view.GetComponent<MeshRenderer>().shadowCastingMode = CurrentShadowCastingMode();
        }

        private void TrackMeshBytes(int3 chunkCoordinate, int vertexCount, int indexCount)
        {
            long vertexBytes = (long)vertexCount * UnsafeUtility.SizeOf<ChunkVertex>();
            long indexBytes = (long)indexCount * INDEX_BYTES;
            long bytes = vertexBytes + indexBytes;

            ForgetMeshBytes(chunkCoordinate);
            _meshBytes[chunkCoordinate] = bytes;
            MeshMemoryBytes += bytes;
        }

        private void ForgetMeshBytes(int3 chunkCoordinate)
        {
            if (_meshBytes.Remove(chunkCoordinate, out long bytes))
                MeshMemoryBytes -= bytes;
        }

        private static void DestroyMeshOf(MeshFilter view)
        {
            if (view != null && view.sharedMesh != null)
                Object.Destroy(view.sharedMesh);
        }
    }
}
