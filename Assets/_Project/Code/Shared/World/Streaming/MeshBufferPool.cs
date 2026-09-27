using System;
using System.Collections.Generic;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>Буферы геометрии, в которые задания меширования пишут вершины и индексы.</summary>
    /// <remarks>
    /// Буферы живут дольше одного кадра, поэтому только <c>Allocator.Persistent</c>.
    /// <c>Allocator.TempJob</c> рассчитан на четыре кадра и начнёт писать предупреждения,
    /// как только бюджет заставит задание подождать своей очереди.
    /// </remarks>
    public sealed class MeshBufferPool : IDisposable
    {
        /// <summary>Начальная ёмкость буферов геометрии: примерный размер меша чанка со сложным рельефом.</summary>
        private const int VERTEX_BUFFER_CAPACITY = 16384;

        private readonly NativeList<ChunkVertex>[] _vertexBuffers;
        private readonly NativeList<int>[] _indexBuffers;
        private readonly NativeList<int>[] _waterIndexBuffers;
        private readonly Stack<int> _freeBuffers = new Stack<int>();

        public MeshBufferPool(int bufferCount)
        {
            _vertexBuffers = new NativeList<ChunkVertex>[bufferCount];
            _indexBuffers = new NativeList<int>[bufferCount];
            _waterIndexBuffers = new NativeList<int>[bufferCount];

            for (int i = 0; i < bufferCount; i++)
            {
                _vertexBuffers[i] = new NativeList<ChunkVertex>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);
                _indexBuffers[i] = new NativeList<int>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);
                _waterIndexBuffers[i] = new NativeList<int>(VERTEX_BUFFER_CAPACITY, Allocator.Persistent);
                _freeBuffers.Push(i);
            }
        }

        public NativeList<ChunkVertex> VerticesOf(int buffer)
        {
            return _vertexBuffers[buffer];
        }

        public NativeList<int> IndicesOf(int buffer)
        {
            return _indexBuffers[buffer];
        }

        public NativeList<int> WaterIndicesOf(int buffer)
        {
            return _waterIndexBuffers[buffer];
        }

        /// <summary>Выдаёт свободный буфер уже очищенным.</summary>
        public bool TryTake(out int buffer)
        {
            if (_freeBuffers.Count == 0)
            {
                buffer = default;

                return false;
            }

            buffer = _freeBuffers.Pop();

            _vertexBuffers[buffer].Clear();
            _indexBuffers[buffer].Clear();
            _waterIndexBuffers[buffer].Clear();

            return true;
        }

        public void Return(int buffer)
        {
            _freeBuffers.Push(buffer);
        }

        public void Dispose()
        {
            for (int i = 0; i < _vertexBuffers.Length; i++)
            {
                if (_vertexBuffers[i].IsCreated)
                    _vertexBuffers[i].Dispose();

                if (_indexBuffers[i].IsCreated)
                    _indexBuffers[i].Dispose();

                if (_waterIndexBuffers[i].IsCreated)
                    _waterIndexBuffers[i].Dispose();
            }
        }
    }
}
