using System;
using UnityEngine.Profiling;

namespace _Project.Code.Tests.Infrastructure
{
    public static class AllocationCounter
    {
        public static int Count(Action action, int times)
        {
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.FilterToCurrentThread();
            recorder.enabled = false;
            recorder.enabled = true;

            for (int index = 0; index < times; index++)
                action();

            recorder.enabled = false;
            recorder.CollectFromAllThreads();

            return recorder.sampleBlockCount;
        }
    }
}
