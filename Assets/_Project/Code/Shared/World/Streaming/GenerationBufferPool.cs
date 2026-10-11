using System;
using System.Collections.Generic;
using Unity.Collections;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>Буферы, в которые задания генерации пишут распакованные блоки чанка.</summary>
    public sealed class GenerationBufferPool : IDisposable
    {
        private readonly NativeArray<byte>[] _buffers;
        private readonly Stack<int> _freeBuffers = new Stack<int>();

        public GenerationBufferPool(int bufferCount)
        {
            _buffers = new NativeArray<byte>[bufferCount];

            for (int i = 0; i < _buffers.Length; i++)
            {
                _buffers[i] = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);
                _freeBuffers.Push(i);
            }
        }

        public NativeArray<byte> BlocksOf(int buffer)
        {
            return _buffers[buffer];
        }

        public bool TryTake(out int buffer)
        {
            if (_freeBuffers.Count == 0)
            {
                buffer = default;

                return false;
            }

            buffer = _freeBuffers.Pop();

            return true;
        }

        public void Return(int buffer)
        {
            _freeBuffers.Push(buffer);
        }

        public void Dispose()
        {
            for (int i = 0; i < _buffers.Length; i++)
            {
                if (_buffers[i].IsCreated)
                    _buffers[i].Dispose();
            }
        }
    }
}
