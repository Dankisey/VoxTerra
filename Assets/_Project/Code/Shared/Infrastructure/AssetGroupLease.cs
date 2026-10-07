using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Infrastructure
{
    /// <summary>Удерживает прогретую группу до освобождения владельцем.</summary>
    public sealed class AssetGroupLease : IDisposable
    {
        private readonly AssetLease<UnityEngine.Object>[] _leases;
        private readonly IReadOnlyList<UnityEngine.Object> _assets;
        private readonly Func<bool> _isCurrent;
        private readonly MainThreadAccess _thread = new();
        private bool _isDisposed;

        internal AssetGroupLease(AssetLease<UnityEngine.Object>[] leases, Func<bool> isCurrent)
        {
            _leases = leases;
            _isCurrent = isCurrent;
            UnityEngine.Object[] assets = new UnityEngine.Object[leases.Length];

            for (int index = 0; index < leases.Length; index++)
                assets[index] = leases[index].Asset;

            _assets = Array.AsReadOnly(assets);
        }

        public IReadOnlyList<UnityEngine.Object> Assets
        {
            get
            {
                if (IsValid == false)
                    throw new ObjectDisposedException(nameof(AssetGroupLease));

                return _assets;
            }
        }

        public bool IsValid
        {
            get
            {
                bool isCurrent = _isDisposed == false && _isCurrent();

                if (isCurrent == false)
                    return false;

                foreach (AssetLease<UnityEngine.Object> lease in _leases)
                {
                    if (lease.IsValid == false)
                        return false;
                }

                return true;
            }
        }

        public void Dispose()
        {
            _thread.Check();

            if (_isDisposed)
                return;

            _isDisposed = true;

            foreach (AssetLease<UnityEngine.Object> lease in _leases)
                lease.Dispose();
        }
    }
}
