using UnityEngine;

namespace _Project.Code.Editor.Poses.Preview
{
    public interface IPoseFrameWatcher
    {
        void CaptureIfDue(int frame, Transform root);
    }
}
