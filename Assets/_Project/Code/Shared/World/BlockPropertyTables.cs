using System;
using Unity.Collections;
using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>Нативные копии таблиц <see cref="BlockProperties"/> для заданий.</summary>
    /// <remarks>Копии делаются один раз на сессию: копия на каждый чанк — аллокация на горячем пути.</remarks>
    public sealed class BlockPropertyTables : IDisposable
    {
        private NativeArray<bool> _isSolid;
        private NativeArray<bool> _isOpaque;
        private NativeArray<Color32> _colors;

        public BlockPropertyTables()
        {
            _isSolid = ToNative(BlockProperties.IsSolid);
            _isOpaque = ToNative(BlockProperties.IsOpaque);
            _colors = ToNative(BlockProperties.Colors);
        }

        public NativeArray<bool> IsSolid => _isSolid;

        public NativeArray<bool> IsOpaque => _isOpaque;

        public NativeArray<Color32> Colors => _colors;

        public void Dispose()
        {
            if (_isSolid.IsCreated)
                _isSolid.Dispose();

            if (_isOpaque.IsCreated)
                _isOpaque.Dispose();

            if (_colors.IsCreated)
                _colors.Dispose();
        }

        private static NativeArray<T> ToNative<T>(T[] values) where T : struct
        {
            NativeArray<T> native = new NativeArray<T>(values.Length, Allocator.Persistent);

            for (int i = 0; i < values.Length; i++)
                native[i] = values[i];

            return native;
        }
    }
}
