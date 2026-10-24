using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace _Project.Code.Shared.World
{

    public sealed class BlockPropertyTables : IDisposable
    {
        private NativeArray<bool> _isSolid;
        private NativeArray<bool> _isOpaque;
        private NativeArray<Color32> _colors;

        public BlockPropertyTables(BlockProperties properties)
        {
            _isSolid = ToNative(properties.IsSolid);
            _isOpaque = ToNative(properties.IsOpaque);
            _colors = ToNative(properties.Colors);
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

        private NativeArray<T> ToNative<T>(IReadOnlyList<T> values) where T : struct
        {
            NativeArray<T> native = new NativeArray<T>(values.Count, Allocator.Persistent);

            for (int i = 0; i < values.Count; i++)
                native[i] = values[i];

            return native;
        }
    }
}
