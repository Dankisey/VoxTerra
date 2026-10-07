using UnityEngine;

namespace _Project.Code.Tests.RuntimeSupport
{
    [ExecuteAlways]
    public sealed class PoolLifecycleProbe : MonoBehaviour
    {
        [SerializeField] private PoolLifecycleCallbacks _callbacks;

        public void SetCallbacks(PoolLifecycleCallbacks callbacks)
        {
            _callbacks = callbacks;
        }

        private void OnEnable()
        {
            _callbacks?.Enabled?.Invoke(gameObject);
        }

        private void OnDisable()
        {
            _callbacks?.Disabled?.Invoke(gameObject);
        }
    }
}
