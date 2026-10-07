using System;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Одна ссылка на ассет. Освобождение другой ссылки не отзывает эту.</summary>
    public sealed class AssetLease<TAsset> : IDisposable where TAsset : UnityEngine.Object
    {
        private readonly TAsset _asset;
        private IAssetReference _reference;

        internal AssetLease(TAsset asset, IAssetReference reference)
        {
            _asset = asset;
            _reference = reference;
        }

        public TAsset Asset
        {
            get
            {
                if (IsValid == false)
                    throw new ObjectDisposedException(nameof(AssetLease<TAsset>));

                return _asset;
            }
        }

        public bool IsValid => _reference != null && _reference.IsValid && _asset != null;

        public void Dispose()
        {
            IAssetReference reference = _reference;
            reference?.Release();
            _reference = null;
        }
    }
}
