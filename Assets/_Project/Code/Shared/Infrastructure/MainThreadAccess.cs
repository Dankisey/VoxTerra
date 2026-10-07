using System;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Shared.Infrastructure
{
    internal sealed class MainThreadAccess
    {
        public void Check()
        {
            if (PlayerLoopHelper.IsMainThread == false)
                throw new InvalidOperationException("Content owners must be released on the Unity main thread.");
        }
    }
}
