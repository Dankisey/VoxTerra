using System;
using UnityEngine;

namespace _Project.Code.Tests.RuntimeSupport
{
    public sealed class PoolLifecycleCallbacks : ScriptableObject
    {
        public Action<GameObject> Enabled;
        public Action<GameObject> Disabled;
    }
}
