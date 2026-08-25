using System;
using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.World
{
    /// <summary>
    /// Пул объектов чанков: выдаёт готовую пару «MeshFilter плюс MeshRenderer» и принимает её обратно.
    /// </summary>
    /// <remarks>
    /// Объекты создаются лениво и <b>никогда не уничтожаются</b>, только возвращаются в пул,
    /// вместе со своим <see cref="Mesh"/>. Уничтожение объекта на каждый выгруженный чанк
    /// даёт всплески сборщика мусора ровно в тот момент, когда игрок движется, — то есть
    /// именно тогда, когда фризы заметнее всего.
    ///
    /// Материалов два и они одни на все чанки: непрозрачный и вода. Один материал плюс
    /// SRP Batcher — это то, что делает сотни чанков дешёвыми; отдельный материал на чанк
    /// убивает пакетирование.
    /// </remarks>
    public sealed class ChunkViewPool : IChunkMeshSink, IDisposable
    {
        private const string ROOT_NAME = "Chunks";
        private const string VIEW_NAME_PREFIX = "Chunk";

        private const int INDEX_BYTES = sizeof(int);

        private readonly Material[] _materials;
        private readonly Transform _root;
        private readonly Stack<MeshFilter> _freeViews = new Stack<MeshFilter>();
        private readonly Dictionary<int3, MeshFilter> _shownViews = new Dictionary<int3, MeshFilter>();
        private readonly Dictionary<int3, long> _meshBytes = new Dictionary<int3, long>();

        private int _createdCount;
        private long _meshMemoryBytes;
        private bool _isShadowCastingEnabled = true;

        public ChunkViewPool(WorldSettings settings)
        {
            _materials = new[] { settings.ChunkMaterial, settings.WaterMaterial };
            _root = new GameObject(ROOT_NAME).transform;
        }

        /// <summary>Сколько чанков сейчас нарисовано. Ключевое число для решения о greedy meshing.</summary>
        public int ShownCount => _shownViews.Count;

        /// <summary>Сколько объектов чанков создано за сессию. Обязано выходить на плато.</summary>
        public int CreatedCount => _createdCount;

        /// <summary>
        /// Сколько байт занимает геометрия нарисованных чанков: вершины плюс индексы.
        /// Ключевое число для решения о greedy meshing.
        /// </summary>
        /// <remarks>
        /// Считается по отданным мешеру данным, а не запросом к Unity: <c>Profiler.GetRuntimeMemorySizeLong</c>
        /// пришлось бы звать на каждый меш, а их тут тысячи. Меши в пуле, но скрытые, в сумму
        /// не входят — их буферы очищены.
        /// </remarks>
        public long MeshMemoryBytes => _meshMemoryBytes;

        /// <summary>Отбрасывают ли чанки тени. Отладочный тумблер, см. <see cref="SetShadowCasting"/>.</summary>
        public bool IsShadowCastingEnabled => _isShadowCastingEnabled;

        /// <summary>
        /// Включает и выключает отбрасывание теней всеми чанками разом.
        /// </summary>
        /// <remarks>
        /// Нужно для диагностики: тонкая тёмная линия на стыке чанков может быть и швом
        /// геометрии, и артефактом карты теней, а глазами они выглядят одинаково.
        /// Выключенные тени разводят эти два случая за один запуск.
        /// </remarks>
        public void SetShadowCasting(bool isEnabled)
        {
            _isShadowCastingEnabled = isEnabled;

            foreach (MeshFilter view in _shownViews.Values)
                ApplyShadowCasting(view);

            foreach (MeshFilter view in _freeViews)
                ApplyShadowCasting(view);
        }

        public void Submit(
            int3 chunkCoordinate,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices)
        {
            if (vertices.Length == 0)
            {
                Hide(chunkCoordinate);

                return;
            }

            if (_shownViews.TryGetValue(chunkCoordinate, out MeshFilter view) == false)
            {
                view = Rent(chunkCoordinate);
                _shownViews.Add(chunkCoordinate, view);
            }

            ChunkMeshBuilder.Apply(view.sharedMesh, vertices, indices, waterIndices);
            TrackMeshBytes(chunkCoordinate, vertices.Length, indices.Length + waterIndices.Length);
        }

        public void Hide(int3 chunkCoordinate)
        {
            if (_shownViews.TryGetValue(chunkCoordinate, out MeshFilter view) == false)
                return;

            _shownViews.Remove(chunkCoordinate);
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
            _meshMemoryBytes = 0;

            if (_root != null)
                UnityEngine.Object.Destroy(_root.gameObject);
        }

        private MeshFilter Rent(int3 chunkCoordinate)
        {
            MeshFilter view = _freeViews.Count > 0 ? _freeViews.Pop() : Create();

            view.gameObject.name = $"{VIEW_NAME_PREFIX} {chunkCoordinate}";
            view.transform.position = (float3)ChunkCoordinates.ToWorldOrigin(chunkCoordinate);
            view.gameObject.SetActive(true);

            return view;
        }

        private MeshFilter Create()
        {
            GameObject instance = new GameObject($"{VIEW_NAME_PREFIX} {_createdCount}");
            _createdCount++;

            instance.transform.SetParent(_root, false);

            MeshFilter filter = instance.AddComponent<MeshFilter>();
            filter.sharedMesh = new Mesh { name = instance.name };

            MeshRenderer renderer = instance.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = _materials;
            renderer.shadowCastingMode = ShadowCastingModeOf(_isShadowCastingEnabled);

            return filter;
        }

        private static UnityEngine.Rendering.ShadowCastingMode ShadowCastingModeOf(bool isEnabled)
        {
            return isEnabled
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void ApplyShadowCasting(MeshFilter view)
        {
            if (view == null)
                return;

            view.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingModeOf(_isShadowCastingEnabled);
        }

        private void TrackMeshBytes(int3 chunkCoordinate, int vertexCount, int indexCount)
        {
            long bytes = (long)vertexCount * UnsafeUtility.SizeOf<ChunkVertex>() + (long)indexCount * INDEX_BYTES;

            ForgetMeshBytes(chunkCoordinate);

            _meshBytes[chunkCoordinate] = bytes;
            _meshMemoryBytes += bytes;
        }

        private void ForgetMeshBytes(int3 chunkCoordinate)
        {
            if (_meshBytes.TryGetValue(chunkCoordinate, out long bytes) == false)
                return;

            _meshMemoryBytes -= bytes;
            _meshBytes.Remove(chunkCoordinate);
        }

        private static void DestroyMeshOf(MeshFilter view)
        {
            if (view == null || view.sharedMesh == null)
                return;

            UnityEngine.Object.Destroy(view.sharedMesh);
        }
    }
}
