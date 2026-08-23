using System;
using Unity.Collections;
using UnityEngine;

namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Нативные копии таблиц <see cref="BlockProperties"/> для передачи в job'ы.
    /// </summary>
    /// <remarks>
    /// Managed-массив в job не передать, а строить нативную копию на каждый чанк — это
    /// аллокация на горячем пути. Поэтому копии делаются один раз и живут столько же,
    /// сколько сессия.
    ///
    /// Сервис держит нативную память, поэтому реализует <see cref="IDisposable"/> и
    /// обязан биндиться через <c>BindInterfacesAndSelfTo</c>: при обычном <c>Bind</c>
    /// Zenject не увидит <see cref="IDisposable"/> и при выходе из play mode Unity напишет
    /// «A Native Collection has not been disposed».
    /// </remarks>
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
